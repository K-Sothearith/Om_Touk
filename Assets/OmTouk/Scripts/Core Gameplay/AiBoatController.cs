using UnityEngine;
using UnityEngine.Splines;

namespace OmTouk.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Player_controller))]
    public sealed class AiBoatController : MonoBehaviour
    {
        [SerializeField, Min(1f)] float cruiseSpeed = 7.8f;
        [SerializeField, Min(4f)] float lookAheadMeters = 14f;
        [SerializeField, Min(0.5f)] float stallSeconds = 2f;
        [SerializeField, Min(0.1f)] float probeRadius = 1.2f;
        [SerializeField, Min(2f)] float probeDistance = 12f;

        [Header("Assigned by Race Manager")]
        [SerializeField] SplineContainer assignedRoute;

        const float SampleSpacing = 3f;
        const float LaunchMergeDistance = 90f;
        readonly RaycastHit[] _hits = new RaycastHit[16];

        Player_controller _boat;
        RaceManager _race;
        Vector3[] _samples;
        Vector3 _launchStart;
        float _sampleStep;
        float _station;
        float _bestStation;
        float _stallTime;
        float _recoveryTime;
        float _backUpTime;
        float _separationTime;
        Vector3 _separationDirection;
        Vector3 _escapeHeading;
        Vector3 _contactNormal;
        Vector3 _overlapDirection;

        public int RacerId { get; private set; }
        public SplineContainer Route => assignedRoute;
        public bool HasFinished { get; private set; }
        public float FinishTime { get; private set; }

        internal void ResetForRace(RaceManager race, int racerId, SplineContainer route, Vector3 start, Quaternion rotation)
        {
            _boat = GetComponent<Player_controller>();
            _race = race;
            RacerId = racerId;
            HasFinished = false;
            FinishTime = 0f;
            _station = _bestStation = _stallTime = _recoveryTime = _backUpTime = _separationTime = 0f;
            _escapeHeading = _contactNormal = _overlapDirection = Vector3.zero;
            _boat.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (Route != route || _samples == null || _launchStart != start)
            {
                assignedRoute = route;
                _launchStart = start;
                Vector3 launchOffset = Flatten(start - (Vector3)route.EvaluatePosition(0f));
                float length = route.CalculateLength();
                int segments = Mathf.Max(1, Mathf.CeilToInt(length / SampleSpacing));
                _sampleStep = length / segments;
                _samples = new Vector3[segments + 1];
                for (int i = 0; i <= segments; i++)
                {
                    float merge = Mathf.SmoothStep(0f, 1f, i * _sampleStep / LaunchMergeDistance);
                    _samples[i] = (Vector3)route.EvaluatePosition(i / (float)segments) + launchOffset * (1f - merge);
                }
            }

            _boat.SetControlEnabled(false);
            _boat.SetStartPose(start, rotation);
            _boat.ResetToStart();
        }

        internal void Finish(float elapsedTime)
        {
            if (HasFinished) return;
            HasFinished = true;
            FinishTime = elapsedTime;
        }

        internal void GetDriveCommand(float dt, out float steer, out float speed, out Vector3 separationForce)
        {
            steer = speed = 0f;
            separationForce = Vector3.zero;
            if (!isActiveAndEnabled || _race == null || _race.CurrentState != RaceState.Racing || HasFinished) return;

            Rigidbody body = _boat.Body;
            Vector3 position = body.position;
            Vector3 forward = body.rotation * Vector3.forward;
            TrackStation(position);

            Vector3 overlapDirection = _overlapDirection;
            _overlapDirection = Vector3.zero;
            Vector3 contactNormal = _contactNormal.normalized;
            _contactNormal = Vector3.zero;

            if (overlapDirection != Vector3.zero)
            {
                // Brake and align downstream while the hulls separate sideways.
                // Driving while interlocked can drag both hulls into the bank.
                Vector3 downstream = Flatten(PointAt(_station + 6f) - PointAt(_station - 2f));
                steer = Mathf.Clamp(Vector3.SignedAngle(forward, downstream, Vector3.up) / 32f, -1f, 1f);
                float outwardSpeed = Vector3.Dot(body.linearVelocity, overlapDirection);
                separationForce = overlapDirection * (Mathf.Clamp(4f - outwardSpeed, 0f, 4f) * 10f);
                _recoveryTime = _backUpTime = _separationTime = 0f;
                return;
            }

            float remaining = (_samples.Length - 1) * _sampleStep - _station;
            if (remaining < 1f && Flatten(_samples[^1] - position).sqrMagnitude < 4f) return;

            if (_station > _bestStation + 1.5f)
            {
                _bestStation = _station;
                _stallTime = 0f;
            }
            else
            {
                _stallTime += dt;
            }

            float lookAhead = lookAheadMeters + body.linearVelocity.magnitude * 0.25f;
            Vector3 desired = Flatten(PointAt(_station + lookAhead) - position).normalized;
            Vector3 routeForward = Flatten(PointAt(_station + lookAhead + 8f) - PointAt(_station + lookAhead)).normalized;
            float bend = Vector3.Angle(desired, routeForward);

            _recoveryTime = Mathf.Max(0f, _recoveryTime - dt);
            _backUpTime = Mathf.Max(0f, _backUpTime - dt);
            _separationTime = Mathf.Max(0f, _separationTime - dt);
            float clearance = Clearance(position, desired, out Rigidbody blocker);
            bool boatAhead = blocker != null && blocker.TryGetComponent<Player_controller>(out _);

            bool stalled = _stallTime >= stallSeconds;
            if (_recoveryTime <= 0f && (stalled || (!boatAhead && clearance < probeDistance)))
            {
                Vector3 escape = desired;
                if (contactNormal != Vector3.zero)
                {
                    // Give the hull room to rotate away from a bank or another hull.
                    _separationDirection = contactNormal;
                    _separationTime = 0.85f;
                    escape = (desired + contactNormal * 1.5f).normalized;
                    if (Vector3.Dot(forward, contactNormal) < -0.25f
                        && Clearance(position, -forward, out _) > 6f)
                    {
                        _backUpTime = 0.85f;
                    }
                }
                else if (clearance < probeDistance)
                {
                    Vector3 left = Quaternion.Euler(0f, -48f, 0f) * desired;
                    Vector3 right = Quaternion.Euler(0f, 48f, 0f) * desired;
                    float leftClearance = Clearance(position, left, out _);
                    float rightClearance = Clearance(position, right, out _);
                    escape = leftClearance > rightClearance ? left : right;
                }

                _escapeHeading = escape;
                _recoveryTime = _backUpTime + 1.35f;
                _stallTime = 0f;
            }

            if (_separationTime > 0f)
            {
                float outwardSpeed = Vector3.Dot(body.linearVelocity, _separationDirection);
                separationForce = _separationDirection * (Mathf.Clamp(3f - outwardSpeed, 0f, 3f) * 7f);
            }

            if (_backUpTime > 0f && Clearance(position, -forward, out _) > 5.5f)
            {
                speed = -1.8f;
                return;
            }

            bool recovering = _recoveryTime > 0f;
            if (recovering) desired = _escapeHeading;

            float headingError = Vector3.SignedAngle(forward, desired, Vector3.up);
            steer = Mathf.Clamp(headingError / 32f, -1f, 1f);
            float turn = Mathf.Max(Mathf.Abs(headingError), bend);
            speed = cruiseSpeed * (1f - Mathf.InverseLerp(8f, 80f, turn));
            if (recovering)
            {
                speed = Mathf.Min(speed, cruiseSpeed * (_separationTime > 0f ? 0.2f : 0.5f));
            }
            else if (boatAhead)
            {
                // Yield before close contact. If traffic stops, the watchdog looks for a way around.
                speed *= Mathf.InverseLerp(5f, probeDistance, clearance);
            }
        }

        void OnCollisionStay(Collision collision)
        {
            if (_boat == null) return;

            Rigidbody otherBody = collision.rigidbody;
            Vector3 centerOffset = otherBody != null ? Flatten(_boat.Body.position - otherBody.position) : Vector3.zero;
            if (otherBody != null && otherBody.TryGetComponent(out Player_controller _) && centerOffset.sqrMagnitude < 6.25f)
            {
                Vector3 downstream = Flatten(PointAt(_station + 6f) - PointAt(_station - 2f));
                Vector3 right = Vector3.Cross(Vector3.up, downstream).normalized;
                float side = Vector3.Dot(centerOffset, right);
                if (otherBody.TryGetComponent(out AiBoatController other) && other._samples != null)
                {
                    side = Vector3.Dot(PointAt(_station) - other.PointAt(other._station), right);
                    if (Mathf.Abs(side) < 1.25f) side = RacerId < other.RacerId ? -1f : 1f;
                }
                if (Mathf.Abs(side) < 0.15f) side = 1f;
                _overlapDirection = right * Mathf.Sign(side);
                return;
            }

            Vector3 horizontal = Vector3.zero;
            for (int i = 0; i < collision.contactCount; i++)
            {
                Vector3 normal = collision.GetContact(i).normal;
                if (Mathf.Abs(normal.y) < 0.75f)
                    horizontal += Flatten(normal);
            }

            // A floating collider can report a mostly vertical contact. The hull's
            // Y constraint requires moving sideways to clear that contact.
            if (horizontal.sqrMagnitude < 0.1f)
                horizontal = Flatten(_boat.Body.position - collision.collider.bounds.center);
            _contactNormal += horizontal.normalized;
        }

        void TrackStation(Vector3 position)
        {
            int current = Mathf.FloorToInt(_station / _sampleStep);
            float nearest = float.PositiveInfinity;
            for (int i = Mathf.Max(0, current - 5); i < Mathf.Min(_samples.Length - 1, current + 8); i++)
            {
                Vector3 segment = Flatten(_samples[i + 1] - _samples[i]);
                Vector3 offset = Flatten(position - _samples[i]);
                float fraction = Mathf.Clamp01(Vector3.Dot(offset, segment) / Mathf.Max(segment.sqrMagnitude, 0.001f));
                float error = (offset - segment * fraction).sqrMagnitude;
                if (error >= nearest) continue;
                nearest = error;
                _station = (i + fraction) * _sampleStep;
            }
        }

        Vector3 PointAt(float station)
        {
            float sample = Mathf.Clamp(station / _sampleStep, 0f, _samples.Length - 1);
            int i = Mathf.Min((int)sample, _samples.Length - 2);
            return Vector3.Lerp(_samples[i], _samples[i + 1], sample - i);
        }

        float Clearance(Vector3 position, Vector3 direction, out Rigidbody blocker)
        {
            // A shallow sweep at the waterline avoids picking up the riverbed.
            Vector3 origin = position + Vector3.up * (probeRadius - 0.3f);
            int count = Physics.SphereCastNonAlloc(origin, probeRadius, direction, _hits, probeDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float clearance = probeDistance;
            blocker = null;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].rigidbody == _boat.Body || _hits[i].distance >= clearance) continue;
                clearance = _hits[i].distance;
                blocker = _hits[i].rigidbody;
            }
            return clearance;
        }

        static Vector3 Flatten(Vector3 vector) => new Vector3(vector.x, 0f, vector.z);
    }
}
