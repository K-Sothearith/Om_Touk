using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmTouk.Gameplay
{
    public sealed class RacerProgress
    {
        public int RacerId { get; }
        public Player_controller Boat { get; }
        public AiBoatController Opponent { get; }
        public int LastCheckpointIndex { get; internal set; }
        public int NextCheckpointIndex => LastCheckpointIndex + 1;
        public float DistanceCoveredMeters { get; internal set; }
        public bool HasFinished { get; internal set; }
        public float FinishTime { get; internal set; }
        public int FinishPosition { get; internal set; }

        internal Vector3 MotionAnchor;
        internal float StationAnchor;
        internal float StuckSeconds;
        internal float NextRecoveryTime;

        internal RacerProgress(int racerId, Player_controller boat, AiBoatController opponent)
        {
            RacerId = racerId;
            Boat = boat;
            Opponent = opponent;
            MotionAnchor = boat.Body != null ? boat.Body.position : boat.transform.position;
        }
    }

    public partial class RaceManager
    {
        [Header("Course Checkpoints")]
        [SerializeField] RaceCheckpoint[] checkpoints;

        [Header("Stuck Boat Recovery")]
        [SerializeField, Min(0.5f)] float stuckDuration = 3f;
        [SerializeField, Min(0.1f)] float minimumMeaningfulDisplacement = 1.5f;
        [SerializeField, Min(0f)] float recoveryCooldown = 3f;
        [SerializeField] Vector3 recoveryHalfExtents = new Vector3(1.45f, 0.55f, 4.5f);

        const int CheckpointCount = 5;
        const float RecoveryTickInterval = 0.1f;
        static readonly float[] RecoverySetbacks = { 12f, 22f, 34f, 46f };
        static readonly float[] RecoveryLaneOffsets = { 0f, -5f, 5f, -10f, 10f, -15f, 15f };

        static readonly Comparison<RacerProgress> StandingsOrder = CompareStandings;

        readonly List<RacerProgress> _racers = new List<RacerProgress>(4);
        readonly List<RacerProgress> _standings = new List<RacerProgress>(4);
        readonly float[] _checkpointStations = new float[CheckpointCount];
        readonly Collider[] _recoveryHits = new Collider[32];

        bool _checkpointsReady;
        float _recoveryTick;
        int _finishCount;

        public IReadOnlyList<RacerProgress> Racers => _racers;
        public IReadOnlyList<RaceCheckpoint> Checkpoints => checkpoints;
        public event Action<RacerProgress> OnCheckpointReached;
        public event Action<RacerProgress> OnRacerRecovered;

        public IReadOnlyList<RacerProgress> GetStandings()
        {
            _standings.Clear();
            _standings.AddRange(_racers);
            _standings.Sort(StandingsOrder);
            return _standings;
        }

        static int CompareStandings(RacerProgress left, RacerProgress right)
        {
            if (left.HasFinished != right.HasFinished)
                return left.HasFinished ? -1 : 1;

            if (left.HasFinished)
            {
                return left.FinishPosition.CompareTo(right.FinishPosition);
            }
            else
            {
                int distanceOrder = right.DistanceCoveredMeters.CompareTo(left.DistanceCoveredMeters);
                if (distanceOrder != 0) return distanceOrder;
                int checkpointOrder = right.LastCheckpointIndex.CompareTo(left.LastCheckpointIndex);
                if (checkpointOrder != 0) return checkpointOrder;
            }

            return left.RacerId.CompareTo(right.RacerId);
        }

        void InitializeRacers()
        {
            _racers.Clear();
            _recoveryTick = 0f;
            _finishCount = 0;
            if (playerBoat != null)
                _racers.Add(new RacerProgress(0, playerBoat, null));
            foreach (AiBoatController opponent in _opponents)
            {
                if (opponent != null && opponent.TryGetComponent(out Player_controller boat))
                    _racers.Add(new RacerProgress(opponent.RacerId, boat, opponent));
            }

            _checkpointsReady = _hasSplineMetrics && checkpoints != null && checkpoints.Length == CheckpointCount;
            if (!_checkpointsReady)
            {
                if (checkpoints != null && checkpoints.Length > 0)
                    Debug.LogError("Checkpoint racing needs five gates and a shared river spline.", this);
                return;
            }
            for (int i = 0; i < checkpoints.Length; i++)
            {
                RaceCheckpoint checkpoint = checkpoints[i];
                if (checkpoint == null || checkpoint.Index != i)
                {
                    _checkpointsReady = false;
                    break;
                }
                _checkpointStations[i] = CourseStation(checkpoint.transform.position);
                if (i > 0 && _checkpointStations[i] <= _checkpointStations[i - 1])
                {
                    _checkpointsReady = false;
                    break;
                }
            }
            if (!_checkpointsReady)
                Debug.LogError("The five checkpoint references must be in course order.", this);
        }

        RacerProgress FindRacer(Rigidbody body)
        {
            if (body == null) return null;
            foreach (RacerProgress racer in _racers)
                if (racer.Boat != null && racer.Boat.Body == body) return racer;
            return null;
        }

        internal void TryReachCheckpoint(RaceCheckpoint checkpoint, Rigidbody body)
        {
            if (!_checkpointsReady || CurrentState != RaceState.Racing) return;
            RacerProgress racer = FindRacer(body);
            int index = checkpoint.Index;
            if (racer == null || racer.HasFinished || index <= 0 || index >= checkpoints.Length
                || checkpoints[index] != checkpoint || index != racer.NextCheckpointIndex) return;

            racer.LastCheckpointIndex = index;
            OnCheckpointReached?.Invoke(racer);
        }

        bool CanFinish(RacerProgress racer)
        {
            return CurrentState == RaceState.Racing && racer != null && !racer.HasFinished
                && (IsPracticeMode || checkpoints == null || checkpoints.Length == 0
                    || (_checkpointsReady && racer.LastCheckpointIndex == CheckpointCount - 1));
        }

        void MarkFinished(RacerProgress racer)
        {
            racer.HasFinished = true;
            racer.FinishTime = ElapsedTime;
            racer.FinishPosition = ++_finishCount;
            racer.DistanceCoveredMeters = CourseLengthMeters;
        }

        float CourseStation(Vector3 position)
        {
            var container = riverEnvironment.riverSpline;
            return ProjectWorldPointToSplineMeters(container, container.Spline, _splineLength, position);
        }

        float AuthorizedDistance(RacerProgress racer, float station)
        {
            // Projection after a missed gate cannot earn credit in a later section.
            float lastStation = _checkpointsReady && racer != null && racer.NextCheckpointIndex < checkpoints.Length
                ? _checkpointStations[racer.NextCheckpointIndex]
                : _finishStationMeters;
            return Mathf.Clamp(Mathf.Min(station, lastStation) - _startStationMeters, 0f, _courseDistanceMeters);
        }

        void FixedUpdate()
        {
            if (CurrentState != RaceState.Racing || !_hasSplineMetrics) return;
            _recoveryTick += Time.fixedDeltaTime;
            if (_recoveryTick < RecoveryTickInterval) return;
            float dt = _recoveryTick;
            _recoveryTick = 0f;

            foreach (RacerProgress racer in _racers)
            {
                if (racer.HasFinished || racer.Boat == null) continue;
                Rigidbody body = racer.Boat.Body;
                Vector3 position = body.position;
                float station = CourseStation(position);
                racer.DistanceCoveredMeters = AuthorizedDistance(racer, station);

                bool wantsToMove = racer.Boat.isActiveAndEnabled &&
                    (racer.Opponent != null ? racer.Opponent.isActiveAndEnabled : racer.Boat.HasRecentDriveInput);
                Vector3 movement = position - racer.MotionAnchor;
                movement.y = 0f;
                if (!wantsToMove || !IsWithinMotionThreshold(movement, station - racer.StationAnchor))
                {
                    ResetMotionWindow(racer, position, station);
                    continue;
                }

                if (!_checkpointsReady || Time.fixedTime < racer.NextRecoveryTime) continue;
                racer.StuckSeconds += dt;
                if (racer.StuckSeconds >= stuckDuration)
                    TryRecover(racer, station);
            }
        }

        bool IsWithinMotionThreshold(Vector3 movement, float stationDelta)
        {
            return movement.sqrMagnitude < minimumMeaningfulDisplacement * minimumMeaningfulDisplacement
                && Mathf.Abs(stationDelta) < minimumMeaningfulDisplacement;
        }

        static void ResetMotionWindow(RacerProgress racer, Vector3 position, float station)
        {
            racer.MotionAnchor = position;
            racer.StationAnchor = station;
            racer.StuckSeconds = 0f;
        }

        void TryRecover(RacerProgress racer, float actualStation)
        {
            // Keep the elapsed timer and the highest legitimately passed gate.
            // An earlier gate is only a fallback destination if the current gate is crowded.
            Physics.SyncTransforms();
            if (!TryFindRecoveryPose(racer, actualStation, out Vector3 position, out Quaternion rotation))
            {
                racer.NextRecoveryTime = Time.fixedTime + 0.5f;
                return;
            }

            racer.Boat.RecoverToPose(position, rotation);
            racer.Opponent?.ResynchronizeAfterRecovery(position);
            Physics.SyncTransforms();

            float station = CourseStation(position);
            ResetMotionWindow(racer, position, station);
            racer.NextRecoveryTime = Time.fixedTime + recoveryCooldown;
            racer.DistanceCoveredMeters = AuthorizedDistance(racer, station);
            if (racer.Boat == playerBoat)
            {
                UpdateRaceProgress();
                followCamera?.SnapToTarget();
            }
            OnRacerRecovered?.Invoke(racer);
        }

        bool TryFindRecoveryPose(RacerProgress racer, float actualStation, out Vector3 position, out Quaternion rotation)
        {
            var centerline = riverEnvironment.riverSpline;
            for (int index = racer.LastCheckpointIndex; index >= 0; index--)
            {
                foreach (float setback in RecoverySetbacks)
                {
                    float station = Mathf.Clamp(_checkpointStations[index] - setback, 0f, actualStation);
                    float t = station / _splineLength;
                    Vector3 center = (Vector3)centerline.EvaluatePosition(t);
                    Vector3 forward = (Vector3)centerline.EvaluateTangent(t);
                    forward.y = 0f;
                    if (forward.sqrMagnitude < 0.01f) continue;
                    rotation = Quaternion.LookRotation(forward);
                    Vector3 right = rotation * Vector3.right;
                    float preferred = racer.Opponent != null ? racer.Opponent.RecoveryLaneOffset(center, right) : 0f;
                    foreach (float offset in RecoveryLaneOffsets)
                    {
                        Vector3 candidate = center + right * Mathf.Clamp(preferred + offset, -16f, 16f);
                        candidate.y = racer.Boat.Body.position.y;
                        if (CourseStation(candidate) > actualStation
                            || !RecoveryPoseIsClear(racer, candidate, rotation)) continue;

                        position = candidate;
                        return true;
                    }
                }
            }

            position = default;
            rotation = default;
            return false;
        }

        bool RecoveryPoseIsClear(RacerProgress racer, Vector3 position, Quaternion rotation)
        {
            Vector3 extents = Vector3.Max(recoveryHalfExtents, new Vector3(1.05f, 0.51f, 4.15f));
            int hits = Physics.OverlapBoxNonAlloc(position + Vector3.up * 0.06f, extents, _recoveryHits,
                rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hits == _recoveryHits.Length) return false;
            for (int i = 0; i < hits; i++)
                if (_recoveryHits[i].attachedRigidbody != racer.Boat.Body) return false;
            return true;
        }
    }
}
