using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;
using OmTouk.World;

namespace OmTouk.Gameplay
{
    public enum RaceState
    {
        PreRace,
        Countdown,
        Racing,
        Paused,
        Finished
    }

    public partial class RaceManager : MonoBehaviour
    {
        [Header("Scene Links")]
        public Player_controller playerBoat;
        public BoatFollowCamera followCamera;
        public FinishLine finishLine;
        public CoinManager coinManager;
        public RaceCountdownFinishUI raceUi;
        public RiverEnvironment riverEnvironment;

        [Header("AI Opponents")]
        [SerializeField] AiBoatController opponentPrefab;
        [SerializeField] SplineContainer[] opponentRoutes;

        const float StartingLaneSpacing = 6f;

        readonly AiPersonality[] _personalities =
            { AiPersonality.Aggressive, AiPersonality.Balanced, AiPersonality.Technical };
        readonly AiBoatController[] _opponents = new AiBoatController[3];
        readonly SplineContainer[] _routePool = new SplineContainer[5];

        [Header("Race Settings")]
        [Min(1f)] public float countdownDuration = 3f;
        [Min(0.1f)] public float goDisplayDuration = 0.85f;
        public bool autoStartOnPlay = false;
        public bool autoStartPracticeOnPlay = false;

        [Header("Practice")]
        [SerializeField, Min(100f)] float practiceRouteLengthMeters = 520f;
        [SerializeField, Range(0.2f, 0.8f)] float practiceObstacleRouteFraction = 0.55f;

        float _countdownTimer;
        int _lastStep = -1;
        float _goBannerTimer;
        float _finishedRealtime = -10f;
        bool _isResettingBoat;
        int _lastResetFrame = -1;
        CompetitiveProgressService _progressService;
        string _currentRunId = string.Empty;
        bool _resultCommittedForCurrentRace;
        bool _hasOfficialFinishPose;
        Vector3 _officialFinishPosition;
        Quaternion _officialFinishRotation;
        GameObject _practiceObstacle;
        PracticeTutorialController _practiceTutorial;
        float _practiceObstacleDistanceMeters;
        bool _practiceSteeredNearObstacle;

        bool _hasSplineMetrics;
        float _splineLength;
        float _startStationMeters;
        float _finishStationMeters;
        float _courseDistanceMeters = 4085f;

        public RaceState CurrentState { get; private set; } = RaceState.PreRace;
        public RaceMode CurrentMode { get; private set; } = RaceMode.Competitive;
        public float CountdownRemaining => _countdownTimer;
        public int CurrentCountdownStep => CurrentState == RaceState.Countdown
            ? Mathf.Clamp(Mathf.CeilToInt(_countdownTimer), 1, Mathf.CeilToInt(countdownDuration))
            : 0;
        public bool IsShowingGoBanner => CurrentState == RaceState.Racing && _goBannerTimer > 0f;
        public float ElapsedTime { get; private set; }
        public float CompletionTime { get; private set; }
        public float BestTime { get; private set; }
        public int AttemptNumber { get; private set; } = 1;
        public CompetitiveProgressSnapshot SavedProgress => EnsureProgressService().Snapshot;
        public bool IsPracticeMode => CurrentMode == RaceMode.Practice;
        public PracticeTutorialController PracticeTutorial => _practiceTutorial;
        public float PracticeObstacleDistanceMeters => _practiceObstacleDistanceMeters;
        public bool HasPassedPracticeObstacle { get; private set; }
        public bool SteeredNearPracticeObstacle => _practiceSteeredNearObstacle;

        public float CourseLengthMeters => _courseDistanceMeters;
        public float DistanceCoveredMeters { get; private set; }
        public float RemainingDistanceMeters => Mathf.Max(0f, _courseDistanceMeters - DistanceCoveredMeters);
        public float RaceProgress { get; private set; }

        public event Action<RaceState> OnStateChanged;
        public event Action<int, bool> OnCountdownChanged;
        public event Action<float> OnTimerUpdated;
        public event Action<float, float, float> OnProgressUpdated;
        public event Action<float, float, bool> OnRaceFinished;
        public event Action OnRaceReset;
        public event Action<AiBoatController> OnOpponentFinished;

        void Awake()
        {
            FindMissingLinks();
            CaptureOfficialFinishPose();
            CacheCourseSplineMetrics();
            SyncBestTimeFromStorage();

            if (playerBoat != null)
            {
                playerBoat.OnBoatReset -= OnExternalBoatReset;
                playerBoat.OnBoatReset += OnExternalBoatReset;
                playerBoat.OnPausePressed -= OnPauseInput;
                playerBoat.OnPausePressed += OnPauseInput;
            }
        }

        public void ConfigureProgressService(CompetitiveProgressService service)
        {
            _progressService = service;
            SyncBestTimeFromStorage();
            RefreshUi();
        }

        CompetitiveProgressService EnsureProgressService()
        {
            if (_progressService == null)
            {
                _progressService = Application.isPlaying
                    ? CompetitiveProgressService.Shared
                    : new CompetitiveProgressService(new InMemoryProgressStorage());
            }
            return _progressService;
        }

        void SyncBestTimeFromStorage()
        {
            CompetitiveProgressSnapshot snapshot = EnsureProgressService().Snapshot;
            BestTime = snapshot.HasBestTime ? snapshot.BestTimeSeconds : 0f;
        }

        void OnDestroy()
        {
            _practiceTutorial?.StopAndReset();
            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (playerBoat != null)
            {
                playerBoat.OnBoatReset -= OnExternalBoatReset;
                playerBoat.OnPausePressed -= OnPauseInput;
            }
        }

        void Start()
        {
            CacheCourseSplineMetrics();

            if (autoStartPracticeOnPlay)
            {
                StartPractice();
            }
            else if (autoStartOnPlay)
            {
                StartRace();
            }
            else
            {
                SetupReadyState();
            }
        }

        void Update()
        {
            if (playerBoat == null)
            {
                Keyboard kb = Keyboard.current;
                Gamepad pad = Gamepad.current;
                bool escPressed = kb != null && kb.escapeKey.wasPressedThisFrame;
                bool startPressed = pad != null && pad.startButton.wasPressedThisFrame;
                if (escPressed || startPressed)
                {
                    OnPauseInput();
                }
            }

            CheckRestartKeys();
            UpdateRaceStep(Time.deltaTime);
        }

        // Starts the 3-2-1 countdown, hides overlays, and locks boat controls so the player cannot move early.
        public void StartRace()
        {
            StartRace(RaceMode.Competitive);
        }

        public void StartRace(RaceMode mode)
        {
            if (mode == RaceMode.Practice)
            {
                StartPractice();
                return;
            }

            _practiceTutorial?.StopAndReset();
            DestroyPracticeObstacle();
            RestoreOfficialFinishPose();
            StartRaceSession(RaceMode.Competitive);
        }

        public void StartPractice()
        {
            RestoreOfficialFinishPose();
            CacheCourseSplineMetrics();

            if (!TryConfigurePracticeRoute() || !CreatePracticeObstacle())
            {
                DestroyPracticeObstacle();
                RestoreOfficialFinishPose();
                SetupReadyState();
                return;
            }

            StartRaceSession(RaceMode.Practice);
        }

        void StartRaceSession(RaceMode mode)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            CurrentMode = mode;
            _currentRunId = mode == RaceMode.Competitive ? Guid.NewGuid().ToString("N") : string.Empty;
            _resultCommittedForCurrentRace = false;

            FindMissingLinks();
            CacheCourseSplineMetrics();
            SyncBestTimeFromStorage();
            ResetBoatAndFinishGate();
            ResetOpponents();
            InitializeRacers();

            ElapsedTime = 0f;
            CompletionTime = 0f;
            DistanceCoveredMeters = 0f;
            RaceProgress = 0f;
            _goBannerTimer = 0f;
            _countdownTimer = countdownDuration;
            _lastStep = Mathf.Max(1, Mathf.CeilToInt(countdownDuration));

            raceUi?.ResetPracticeGuide();
            _practiceTutorial?.StopAndReset();
            SetState(RaceState.Countdown);
            raceUi?.HideAllOverlays();
            raceUi?.SetGameplayHudVisible(true);
            RefreshUi();
            OnCountdownChanged?.Invoke(_lastStep, false);
            OnTimerUpdated?.Invoke(ElapsedTime);
            OnProgressUpdated?.Invoke(RaceProgress, DistanceCoveredMeters, _courseDistanceMeters);
        }

        // Advances countdown or active racing timer and spline progress. Does not advance when Paused.
        public void UpdateRaceStep(float dt)
        {
            if (dt <= 0f) return;

            if (CurrentState == RaceState.Countdown)
            {
                _countdownTimer = Mathf.Max(0f, _countdownTimer - dt);

                if (_countdownTimer <= 0f)
                {
                    StartRacing();
                    return;
                }

                int step = CurrentCountdownStep;
                if (step != _lastStep)
                {
                    _lastStep = step;
                    OnCountdownChanged?.Invoke(step, false);
                }

                RefreshUi();
            }
            else if (CurrentState == RaceState.Racing)
            {
                ElapsedTime += dt;

                if (_goBannerTimer > 0f)
                {
                    _goBannerTimer = Mathf.Max(0f, _goBannerTimer - dt);
                    if (_goBannerTimer <= 0f)
                    {
                        OnCountdownChanged?.Invoke(0, false);
                    }
                }

                UpdateRaceProgress();
                UpdatePracticeObstacleProgress();
                OnTimerUpdated?.Invoke(ElapsedTime);
                OnProgressUpdated?.Invoke(RaceProgress, DistanceCoveredMeters, _courseDistanceMeters);
                RefreshUi();
            }
        }

        public void PauseRace()
        {
            if (CurrentState != RaceState.Racing) return;

            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (playerBoat != null)
            {
                playerBoat.SetControlEnabled(false);
            }

            foreach (RacerProgress racer in _racers)
                racer.StuckSeconds = 0f;
            _recoveryTick = 0f;
            SetState(RaceState.Paused);
            raceUi?.ShowPausePanel(ElapsedTime, RaceProgress);
            RefreshUi();
        }

        public void ResumeRace()
        {
            if (CurrentState != RaceState.Paused) return;

            raceUi?.HidePausePanel();
            SetState(RaceState.Racing);

            if (IsPracticeMode && _practiceTutorial != null && _practiceTutorial.IsWaitingForInput)
            {
                _practiceTutorial.ApplyFreezeStateIfNeeded();
                RefreshUi();
                return;
            }

            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (playerBoat != null)
            {
                playerBoat.SetControlEnabled(true);
            }

            RefreshUi();
        }

        public void ReturnToMainMenu()
        {
            _lastResetFrame = Time.frameCount;
            AttemptNumber = 1;
            _practiceTutorial?.StopAndReset();
            DestroyPracticeObstacle();
            RestoreOfficialFinishPose();
            SetupReadyState();
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void TogglePause()
        {
            if (CurrentState == RaceState.Racing)
            {
                PauseRace();
            }
            else if (CurrentState == RaceState.Paused)
            {
                ResumeRace();
            }
        }

        // Stops the race timer when the boat crosses the finish line, saves the actual finish time, locks controls, and opens the Finish Panel.
        public void CompleteRace()
        {
            RacerProgress racer = playerBoat != null ? FindRacer(playerBoat.Body) : null;
            if (!CanFinish(racer)) return;
            MarkFinished(racer);
            finishLine?.MarkPlayerFinished();

            Time.timeScale = 1f;
            AudioListener.pause = false;
            CompletionTime = racer.FinishTime;
            DistanceCoveredMeters = _courseDistanceMeters;
            RaceProgress = 1f;
            _goBannerTimer = 0f;
            _finishedRealtime = Time.unscaledTime;

            bool isNewBest = false;
            bool isFirstRecord = false;
            bool countsAsCompetitive = CurrentMode == RaceMode.Competitive;
            bool wasSaved = false;

            if (countsAsCompetitive && !_resultCommittedForCurrentRace)
            {
                int raceCoins = coinManager != null ? Mathf.Max(0, coinManager.CoinsCollected) : 0;
                var submission = new RaceCompletionSubmission(
                    _currentRunId,
                    CurrentMode,
                    CompletionTime,
                    racer.FinishPosition,
                    _racers.Count,
                    raceCoins);

                RaceCompletionCommitResult commit = EnsureProgressService().TryCommitRaceResult(submission);
                _resultCommittedForCurrentRace = true;
                wasSaved = commit.WasSaved;
                isNewBest = commit.WasSaved && commit.IsNewBest;
                isFirstRecord = commit.WasSaved && commit.IsFirstRecord;
                BestTime = commit.Snapshot.HasBestTime ? commit.Snapshot.BestTimeSeconds : 0f;
            }
            else
            {
                SyncBestTimeFromStorage();
            }

            if (playerBoat != null)
            {
                playerBoat.SetControlEnabled(false);
            }

            if (IsPracticeMode)
            {
                _practiceTutorial?.MarkComplete();
            }

            SetState(RaceState.Finished);
            OnProgressUpdated?.Invoke(RaceProgress, DistanceCoveredMeters, _courseDistanceMeters);
            RefreshUi();
            raceUi?.HidePausePanel();
            raceUi?.ShowFinishPanel(CompletionTime, BestTime, isNewBest, AttemptNumber,
                isFirstRecord, wasSaved, IsPracticeMode);
            if (countsAsCompetitive)
            {
                OnRaceFinished?.Invoke(CompletionTime, BestTime, isNewBest);
            }
        }

        // Resets the whole race for a replay: restores timeScale, sends the boat back to start, resets timer/progress, re-arms finish trigger, and restarts countdown.
        public void RestartRace()
        {
            if (_lastResetFrame == Time.frameCount && CurrentState == RaceState.Countdown && ElapsedTime <= 0f)
            {
                return;
            }

            _lastResetFrame = Time.frameCount;
            Time.timeScale = 1f;
            if (!IsPracticeMode)
                AttemptNumber++;
            StartRace(CurrentMode);
            OnRaceReset?.Invoke();
        }

        public static string FormatRaceTime(float seconds) =>
            FormatRaceHundredths(RaceTimeHundredths(seconds));

        internal static int RaceTimeHundredths(float seconds) =>
            Mathf.FloorToInt(Mathf.Max(0f, seconds) * 100f + 0.0001f);

        internal static string FormatRaceHundredths(int totalHundredths)
        {
            int minutes = totalHundredths / 6000;
            int seconds = (totalHundredths / 100) % 60;
            int hundredths = totalHundredths % 100;
            if (totalHundredths < 0 || minutes >= 100)
                return $"{minutes:00}:{seconds:00}.{hundredths:00}";

            return string.Create(8, (minutes, seconds, hundredths), static (display, time) =>
            {
                WriteTwoDigits(display, 0, time.minutes);
                display[2] = ':';
                WriteTwoDigits(display, 3, time.seconds);
                display[5] = '.';
                WriteTwoDigits(display, 6, time.hundredths);
            });
        }

        static void WriteTwoDigits(Span<char> display, int offset, int number)
        {
            display[offset] = (char)('0' + number / 10);
            display[offset + 1] = (char)('0' + number % 10);
        }

        public void CacheCourseSplineMetrics()
        {
            _hasSplineMetrics = false;

            if (riverEnvironment == null)
            {
                riverEnvironment = FindFirstObjectByType<RiverEnvironment>();
            }

            if (riverEnvironment == null || riverEnvironment.riverSpline == null || riverEnvironment.riverSpline.Splines.Count == 0)
            {
                return;
            }

            SplineContainer container = riverEnvironment.riverSpline;
            Spline spline = container.Splines[0];
            _splineLength = Mathf.Max(1f, spline.GetLength());

            Vector3 startWorldPos = new Vector3(0f, 0f, 17f);
            GameObject startArea = GameObject.Find("Start Area");
            if (startArea != null)
            {
                startWorldPos = startArea.transform.position;
            }
            else if (playerBoat != null)
            {
                startWorldPos = playerBoat.transform.position;
            }

            Vector3 finishWorldPos = finishLine != null
                ? finishLine.transform.position
                : (Vector3)container.EvaluatePosition(1f);

            _startStationMeters = ProjectWorldPointToSplineMeters(container, spline, _splineLength, startWorldPos);
            _finishStationMeters = ProjectWorldPointToSplineMeters(container, spline, _splineLength, finishWorldPos);

            if (_finishStationMeters <= _startStationMeters + 1f)
            {
                _startStationMeters = 0f;
                _finishStationMeters = _splineLength;
            }

            _courseDistanceMeters = Mathf.Max(1f, _finishStationMeters - _startStationMeters);
            _hasSplineMetrics = true;
        }

        void CaptureOfficialFinishPose()
        {
            if (finishLine == null || _hasOfficialFinishPose) return;
            _officialFinishPosition = finishLine.transform.position;
            _officialFinishRotation = finishLine.transform.rotation;
            _hasOfficialFinishPose = true;
        }

        void RestoreOfficialFinishPose()
        {
            if (finishLine == null || !_hasOfficialFinishPose) return;
            finishLine.transform.SetPositionAndRotation(_officialFinishPosition, _officialFinishRotation);
        }

        bool TryConfigurePracticeRoute()
        {
            if (!_hasSplineMetrics || riverEnvironment == null || riverEnvironment.riverSpline == null
                || _splineLength <= 1f || finishLine == null)
            {
                Debug.LogError("Practice needs a configured river spline and finish gate.", this);
                return false;
            }

            float routeLength = Mathf.Min(practiceRouteLengthMeters, _courseDistanceMeters - 30f);
            if (routeLength < 100f)
            {
                Debug.LogError("The configured course is too short to create the practice route.", this);
                return false;
            }

            SplineContainer container = riverEnvironment.riverSpline;
            Spline spline = container.Spline;
            float finishStation = _startStationMeters + routeLength;
            float normalizedStation = spline.ConvertIndexUnit(finishStation, PathIndexUnit.Distance, PathIndexUnit.Normalized);
            Vector3 position = container.transform.TransformPoint((Vector3)spline.EvaluatePosition(normalizedStation));
            Vector3 forward = container.transform.TransformDirection((Vector3)spline.EvaluateTangent(normalizedStation));
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
            {
                Debug.LogError("Practice route has no valid finish direction.", this);
                return false;
            }

            position.y = riverEnvironment.waterLevel;
            finishLine.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
            finishLine.ResetTrigger();
            CacheCourseSplineMetrics();

            _practiceObstacleDistanceMeters = routeLength * practiceObstacleRouteFraction;
            HasPassedPracticeObstacle = false;
            _practiceSteeredNearObstacle = false;
            return true;
        }

        bool CreatePracticeObstacle()
        {
            if (_practiceObstacle == null)
            {
                GameObject obstaclesRoot = GameObject.Find("Obstacles");
                Collider source = obstaclesRoot != null
                    ? Array.Find(obstaclesRoot.GetComponentsInChildren<Collider>(true), collider =>
                        collider != null && !collider.isTrigger &&
                        collider.GetComponentInChildren<Renderer>(true) != null)
                    : null;

                if (source == null)
                {
                    Debug.LogError("Practice needs at least one visible obstacle under the Obstacles scene root.", this);
                    return false;
                }

                _practiceObstacle = Instantiate(source.gameObject, transform);
                _practiceObstacle.name = "Practice Obstacle";
            }

            SplineContainer container = riverEnvironment.riverSpline;
            Spline spline = container.Spline;
            float station = _startStationMeters + _practiceObstacleDistanceMeters;
            float normalizedStation = spline.ConvertIndexUnit(station, PathIndexUnit.Distance, PathIndexUnit.Normalized);
            Vector3 position = container.transform.TransformPoint((Vector3)spline.EvaluatePosition(normalizedStation));
            Vector3 forward = container.transform.TransformDirection((Vector3)spline.EvaluateTangent(normalizedStation));
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
            {
                Debug.LogError("Practice obstacle has no valid route direction.", this);
                return false;
            }

            Quaternion rotation = Quaternion.LookRotation(forward);
            Vector3 right = rotation * Vector3.right;
            float offset = Mathf.Clamp(riverEnvironment.riverWidth * 0.16f, 6f, 8f);
            position += right * offset;
            position.y = riverEnvironment.waterLevel;
            _practiceObstacle.transform.SetPositionAndRotation(position, rotation);
            return true;
        }

        void DestroyPracticeObstacle()
        {
            if (_practiceObstacle != null)
            {
                if (Application.isPlaying) Destroy(_practiceObstacle);
                else DestroyImmediate(_practiceObstacle);
                _practiceObstacle = null;
            }

            _practiceObstacleDistanceMeters = 0f;
            HasPassedPracticeObstacle = false;
            _practiceSteeredNearObstacle = false;
        }

        void UpdatePracticeObstacleProgress()
        {
            if (!IsPracticeMode || HasPassedPracticeObstacle || playerBoat == null) return;

            if (Mathf.Abs(DistanceCoveredMeters - _practiceObstacleDistanceMeters) <= 55f
                && Mathf.Abs(playerBoat.SteerInput) > 0.15f)
            {
                _practiceSteeredNearObstacle = true;
            }

            if (DistanceCoveredMeters >= _practiceObstacleDistanceMeters + 16f)
            {
                HasPassedPracticeObstacle = true;
            }
        }

        public void UpdateRaceProgress()
        {
            if (CurrentState == RaceState.Finished)
            {
                DistanceCoveredMeters = _courseDistanceMeters;
                RaceProgress = 1f;
                return;
            }

            if (playerBoat == null)
            {
                return;
            }

            if (_hasSplineMetrics && riverEnvironment != null && riverEnvironment.riverSpline != null && riverEnvironment.riverSpline.Splines.Count > 0)
            {
                SplineContainer container = riverEnvironment.riverSpline;
                Spline spline = container.Splines[0];
                float stationMeters = ProjectWorldPointToSplineMeters(container, spline, _splineLength, playerBoat.transform.position);
                float covered = AuthorizedDistance(FindRacer(playerBoat.Body), stationMeters);
                DistanceCoveredMeters = covered;
                RaceProgress = Mathf.Clamp01(covered / _courseDistanceMeters);
            }
            else if (finishLine != null)
            {
                float startZ = 17f;
                float endZ = finishLine.transform.position.z;
                float span = Mathf.Max(1f, endZ - startZ);
                float covered = Mathf.Clamp(playerBoat.transform.position.z - startZ, 0f, span);
                _courseDistanceMeters = span;
                DistanceCoveredMeters = covered;
                RaceProgress = Mathf.Clamp01(covered / span);
            }
        }

        static float ProjectWorldPointToSplineMeters(SplineContainer container, Spline spline, float splineLength, Vector3 worldPos)
        {
            Vector3 localPos = container.transform.InverseTransformPoint(worldPos);
            SplineUtility.GetNearestPoint(spline, (float3)localPos, out _, out float t, 12, 4);
            float dist = spline.ConvertIndexUnit(t, PathIndexUnit.Normalized, PathIndexUnit.Distance);
            return Mathf.Clamp(dist, 0f, splineLength);
        }

        void SetupReadyState()
        {
            _practiceTutorial?.StopAndReset();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            CurrentMode = RaceMode.Competitive;
            _currentRunId = string.Empty;
            _resultCommittedForCurrentRace = false;

            FindMissingLinks();
            CacheCourseSplineMetrics();
            SyncBestTimeFromStorage();
            ResetBoatAndFinishGate();
            ResetOpponents();
            InitializeRacers();

            ElapsedTime = 0f;
            CompletionTime = 0f;
            DistanceCoveredMeters = 0f;
            RaceProgress = 0f;
            _countdownTimer = countdownDuration;
            _lastStep = 0;
            _goBannerTimer = 0f;

            SetState(RaceState.PreRace);
            if (followCamera != null && playerBoat != null)
            {
                // Center the menu camera across all 4 starting lanes (player occupies slot 2 of 4).
                Vector3 laneRight = playerBoat.transform.rotation * Vector3.right;
                Vector3 menuCenter = playerBoat.transform.position + laneRight * (StartingLaneSpacing * 0.5f);
                followCamera.SetMenuFocus(menuCenter, playerBoat.transform.eulerAngles.y);
            }
            raceUi?.HideAllOverlays();
            raceUi?.SetGameplayHudVisible(false);
            raceUi?.ShowMainMenuPanel();
            RefreshUi();
        }

        PracticeTutorialController EnsurePracticeTutorial()
        {
            if (_practiceTutorial == null)
            {
                _practiceTutorial = GetComponent<PracticeTutorialController>();
                if (_practiceTutorial == null)
                {
                    _practiceTutorial = gameObject.AddComponent<PracticeTutorialController>();
                }
            }
            _practiceTutorial.Initialize(this, playerBoat);
            return _practiceTutorial;
        }

        void StartRacing()
        {
            _countdownTimer = 0f;
            _lastStep = 0;
            _goBannerTimer = goDisplayDuration;
            ElapsedTime = 0f;
            DistanceCoveredMeters = 0f;
            RaceProgress = 0f;

            SetState(RaceState.Racing);
            if (playerBoat != null)
            {
                playerBoat.SetControlEnabled(true);
            }

            if (IsPracticeMode)
            {
                EnsurePracticeTutorial().BeginTutorial();
            }

            OnCountdownChanged?.Invoke(0, true);
            RefreshUi();
        }

        void ResetOpponents()
        {
            if (IsPracticeMode)
            {
                for (int i = 0; i < _opponents.Length; i++)
                {
                    if (_opponents[i] != null)
                    {
                        _opponents[i].gameObject.SetActive(false);
                    }
                }
                return;
            }

            if (!Application.isPlaying || opponentPrefab == null || playerBoat == null) return;
            if (opponentRoutes == null || opponentRoutes.Length != _routePool.Length)
            {
                Debug.LogError("AI opponents need five configured racing routes.", this);
                return;
            }

            for (int i = 0; i < _routePool.Length; i++)
            {
                SplineContainer route = opponentRoutes[i];
                if (route == null || route.Splines.Count != 1 || route.Spline.Count < 2
                    || route.Spline.Closed || route.CalculateLength() < 1f
                    || Array.IndexOf(opponentRoutes, route) != i)
                {
                    Debug.LogError("AI opponent routes must be distinct, open splines with at least two knots.", this);
                    return;
                }
                _routePool[i] = route;
            }

            for (int i = 0; i < _opponents.Length; i++)
            {
                int selected = UnityEngine.Random.Range(i, _routePool.Length);
                (_routePool[i], _routePool[selected]) = (_routePool[selected], _routePool[i]);
            }

            // Draw personalities independently from the lane-sorted route draw.
            for (int i = _personalities.Length - 1; i > 0; i--)
            {
                int selected = UnityEngine.Random.Range(0, i + 1);
                (_personalities[i], _personalities[selected]) = (_personalities[selected], _personalities[i]);
            }

            Rigidbody playerBody = playerBoat.Body;
            Quaternion rotation = playerBody.rotation;
            Vector3 laneRight = rotation * Vector3.right;
            // Assign the drawn routes left to right so opponents do not cross at launch.
            Array.Sort(_routePool, 0, _opponents.Length, Comparer<SplineContainer>.Create((left, right) =>
                Vector3.Dot((Vector3)left.EvaluatePosition(0f), laneRight)
                    .CompareTo(Vector3.Dot((Vector3)right.EvaluatePosition(0f), laneRight))));

            for (int i = 0; i < _opponents.Length; i++)
            {
                if (_opponents[i] == null)
                {
                    _opponents[i] = Instantiate(opponentPrefab, transform);
                }
                else if (!_opponents[i].gameObject.activeSelf)
                {
                    _opponents[i].gameObject.SetActive(true);
                }

                // The player occupies the second slot from the port side.
                int laneOffset = i == 0 ? -1 : i;
                Vector3 start = playerBody.position + laneRight * (laneOffset * StartingLaneSpacing);
                _opponents[i].ResetForRace(this, i + 1, _routePool[i], start, rotation, _personalities[i]);
            }
        }

        internal void FinishOpponent(AiBoatController opponent)
        {
            if (opponent == null || !opponent.TryGetComponent(out Player_controller boat)) return;
            RacerProgress racer = FindRacer(boat.Body);
            if (!CanFinish(racer) || racer.Opponent != opponent) return;

            MarkFinished(racer);
            opponent.Finish(ElapsedTime);
            OnOpponentFinished?.Invoke(opponent);
        }

        void ResetBoatAndFinishGate()
        {
            finishLine?.ResetTrigger();
            coinManager?.ResetCoins();

            if (playerBoat != null)
            {
                _isResettingBoat = true;
                try
                {
                    playerBoat.SetControlEnabled(false);
                    playerBoat.ResetToStart();
                }
                finally
                {
                    _isResettingBoat = false;
                }
            }

            followCamera?.ClearMenuFocus();
            followCamera?.SnapToTarget();
        }

        void CheckRestartKeys()
        {
            if (CurrentState == RaceState.PreRace ||
                (CurrentState == RaceState.Racing && _practiceTutorial?.IsGuidingDrive == true)) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                if (_lastResetFrame != Time.frameCount)
                {
                    RestartRace();
                }
                return;
            }

            if (CurrentState == RaceState.Finished && Time.unscaledTime - _finishedRealtime >= 0.45f)
            {
                bool enterPressed = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
                Gamepad pad = Gamepad.current;
                bool padPressed = pad != null && pad.buttonSouth.wasPressedThisFrame;

                if ((enterPressed || padPressed) && (raceUi == null || !raceUi.HasFinishButtonSelection))
                {
                    RestartRace();
                }
            }
        }

        void OnPauseInput()
        {
            TogglePause();
        }

        void OnExternalBoatReset()
        {
            if (_isResettingBoat) return;
            if (CurrentState == RaceState.PreRace) return;
            RestartRace();
        }

        void SetState(RaceState next)
        {
            if (CurrentState == next) return;
            CurrentState = next;
            OnStateChanged?.Invoke(next);
        }

        void RefreshUi()
        {
            if (raceUi == null) return;

            raceUi.UpdateCountdownDisplay(CurrentState, CurrentCountdownStep, IsShowingGoBanner);
            raceUi.UpdateTimerDisplay(CurrentState, CurrentState == RaceState.Finished ? CompletionTime : ElapsedTime, BestTime);
            raceUi.UpdateProgressDisplay(RaceProgress, DistanceCoveredMeters, _courseDistanceMeters);
            raceUi.UpdateStandingsDisplay(CurrentState, GetStandings(), _courseDistanceMeters);
            if (CurrentState == RaceState.PreRace)
            {
                raceUi.UpdatePersonalRecords(SavedProgress);
            }
        }

        void FindMissingLinks()
        {
            if (playerBoat == null) playerBoat = Player_controller.FindPlayerBoat();
            if (followCamera == null) followCamera = FindFirstObjectByType<BoatFollowCamera>();
            if (finishLine == null) finishLine = FindFirstObjectByType<FinishLine>();
            if (coinManager == null) coinManager = FindFirstObjectByType<CoinManager>();
            if (raceUi == null) raceUi = FindFirstObjectByType<RaceCountdownFinishUI>();
            if (riverEnvironment == null) riverEnvironment = FindFirstObjectByType<RiverEnvironment>();
        }
    }
}
