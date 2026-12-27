using System;
using UnityEngine;

namespace OmTouk.Gameplay
{
    /// <summary>
    /// Animates three seated crew rowers and their alternating paddles in tight lockstep
    /// with player rowing input, AI speed/burst state, and collision impacts.
    /// Runs after Player_controller.LateUpdate so paddle strokes layer cleanly on top of hull tilt.
    /// Visual-only: never modifies Rigidbodies, Colliders, or boat dimensions.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(25)]
    public sealed class OmToukBoatCrewRig : MonoBehaviour
    {
        [Serializable]
        public sealed class CrewSeatBinding
        {
            public string label;
            public Transform seatAnchor;
            public Transform crewRoot;
            public Transform paddle;
            [Tooltip("+1 = Starboard (+X), -1 = Port (-X)")]
            public int side = 1;

            [HideInInspector] public Vector3 seatRestPos;
            [HideInInspector] public Quaternion seatRestRot;
            [HideInInspector] public Vector3 paddleRestPos;
            [HideInInspector] public Quaternion paddleRestRot;

            [HideInInspector] public Transform hips;
            [HideInInspector] public Transform spine;
            [HideInInspector] public Transform spine1;
            [HideInInspector] public Transform spine2;
            [HideInInspector] public Transform head;
            [HideInInspector] public Transform leftUpLeg;
            [HideInInspector] public Transform rightUpLeg;
            [HideInInspector] public Transform leftLeg;
            [HideInInspector] public Transform rightLeg;
            [HideInInspector] public Transform leftArm;
            [HideInInspector] public Transform rightArm;
            [HideInInspector] public Transform leftForeArm;
            [HideInInspector] public Transform rightForeArm;

            [HideInInspector] public Quaternion hipsRest;
            [HideInInspector] public Quaternion spineRest;
            [HideInInspector] public Quaternion spine1Rest;
            [HideInInspector] public Quaternion spine2Rest;
            [HideInInspector] public Quaternion headRest;
            [HideInInspector] public Quaternion leftUpLegRest;
            [HideInInspector] public Quaternion rightUpLegRest;
            [HideInInspector] public Quaternion leftLegRest;
            [HideInInspector] public Quaternion rightLegRest;
            [HideInInspector] public Quaternion leftArmRest;
            [HideInInspector] public Quaternion rightArmRest;
            [HideInInspector] public Quaternion leftForeArmRest;
            [HideInInspector] public Quaternion rightForeArmRest;
        }

        [Header("Crew & Paddle Bindings (3 seats)")]
        [SerializeField] CrewSeatBinding[] seats = new CrewSeatBinding[0];

        [Header("Paddle Stroke Geometry (Anti-Clipping)")]
        [SerializeField, Range(0f, 35f)] float catchPitchDeg = 22f;
        [SerializeField, Range(40f, 82f)] float finishPitchDeg = 68f;
        [SerializeField, Range(16f, 36f)] float driveOutwardRollDeg = 24f;
        [SerializeField, Range(26f, 48f)] float recoveryOutwardRollDeg = 38f;
        [SerializeField, Min(0.2f)] float baseStrokeDuration = 0.56f;
        [SerializeField, Range(0f, 25f)] float torsoForwardLeanDeg = 18f;
        [SerializeField, Range(0f, 18f)] float torsoBackLeanDeg = 10f;
        [SerializeField, Range(0f, 18f)] float torsoTwistDeg = 12f;

        [Header("Boat Links (Optional)")]
        [SerializeField] Player_controller boat;
        [SerializeField] AiBoatController aiDriver;
        [SerializeField] RaceManager raceManager;

        // Shared synchronized stroke state across all 3 rowers.
        float _strokePhase; // [0..1): 0..0.48 = catch & power drive in water, 0.48..1 = recovery above water
        float _strokeSpeed = 1f;
        float _strokeStrength;
        bool _strokeActive;
        bool _dipFiredThisStroke;
        float _idleTime;
        float _aiAutoCyclePhase;

        // Visual collision brace reaction.
        float _impactTimer;
        float _impactStrength;
        Vector3 _impactLocalDir;

        bool _cached;

        /// <summary>
        /// Fired once per synchronized stroke at the exact moment blades dip into the water.
        /// Arguments: (strength 0..1, approximate blade world position for front rower).
        /// </summary>
        public event Action<float, int> OnSynchronizedStrokeDip;

        public bool HasValidCrew => seats != null && seats.Length == 3 && CountVisibleCrew() == 3;
        public float CurrentStrokePhase => _strokePhase;
        public float CurrentStrokeStrength => _strokeStrength;
        public bool IsStroking => _strokeActive;

        void Awake()
        {
            ResolveLinks();
            CacheRestPoses();
        }

        void OnEnable()
        {
            ResolveLinks();
            if (boat != null)
            {
                boat.OnPaddleEvaluated -= HandlePlayerPaddle;
                boat.OnPaddleEvaluated += HandlePlayerPaddle;
                boat.OnBoatReset -= HandleBoatReset;
                boat.OnBoatReset += HandleBoatReset;
            }
        }

        void OnDisable()
        {
            if (boat != null)
            {
                boat.OnPaddleEvaluated -= HandlePlayerPaddle;
                boat.OnBoatReset -= HandleBoatReset;
            }
        }

        void Start()
        {
            ApplySynchronizedPose(0f, 0f, 0f);
        }

        void LateUpdate()
        {
            if (!_cached) CacheRestPoses();
            if (seats == null || seats.Length == 0) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _idleTime += dt;
            if (_impactTimer > 0f)
                _impactTimer = Mathf.Max(0f, _impactTimer - dt);

            UpdateStrokeState(dt);
            ApplySynchronizedPose(_strokePhase, _strokeStrength, _idleTime);
        }

        public void ConfigureBindings(CrewSeatBinding[] newSeats)
        {
            seats = newSeats ?? new CrewSeatBinding[0];
            _cached = false;
            CacheRestPoses();
        }

        public void TriggerImpactJolt(Vector3 worldNormal, float strength01)
        {
            float clamped = Mathf.Clamp01(strength01);
            if (clamped < 0.08f) return;
            _impactLocalDir = transform.InverseTransformDirection(worldNormal);
            _impactLocalDir.y = 0f;
            if (_impactLocalDir.sqrMagnitude < 0.001f)
                _impactLocalDir = Vector3.back;
            _impactLocalDir.Normalize();
            _impactStrength = Mathf.Max(_impactStrength * 0.4f, clamped);
            _impactTimer = 0.28f;
        }

        public Vector3 GetBladeWorldPosition(int seatIndex)
        {
            if (seats == null || seats.Length == 0) return transform.position;
            int idx = Mathf.Clamp(seatIndex, 0, seats.Length - 1);
            CrewSeatBinding s = seats[idx];
            if (s != null && s.paddle != null)
            {
                // Paddle blade tip sits at local y = -0.70m along the paddle shaft.
                return s.paddle.TransformPoint(new Vector3(0f, -0.70f, 0f));
            }
            return transform.TransformPoint(new Vector3(0.21f * (idx % 2 == 0 ? 1f : -1f), 0f, 0.75f - idx * 0.75f));
        }

        public Vector3 GetBowSprayWorldPosition(int side)
        {
            return transform.TransformPoint(new Vector3(side * 0.26f, 0.02f, 0.92f));
        }

        public Vector3 GetSternWakeWorldPosition()
        {
            return transform.TransformPoint(new Vector3(0f, 0.01f, -1.28f));
        }

        public int CountVisibleCrew()
        {
            if (seats == null) return 0;
            int count = 0;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i]?.crewRoot != null && seats[i].crewRoot.gameObject.activeInHierarchy)
                    count++;
            }
            return count;
        }

        void HandlePlayerPaddle(PaddleGrade grade, int combo)
        {
            if (aiDriver != null) return;

            float strength;
            float speed;
            switch (grade)
            {
                case PaddleGrade.Perfect:
                    strength = 1.0f;
                    speed = 1.38f;
                    break;
                case PaddleGrade.Good:
                    strength = 0.80f;
                    speed = 1.15f;
                    break;
                default:
                    strength = 0.48f;
                    speed = 0.92f;
                    break;
            }

            StartSynchronizedStroke(strength, speed);
        }

        void HandleBoatReset()
        {
            _strokePhase = 0f;
            _strokeStrength = 0f;
            _strokeActive = false;
            _dipFiredThisStroke = false;
            _aiAutoCyclePhase = 0f;
            _impactTimer = 0f;
            _impactStrength = 0f;
            ApplySynchronizedPose(0f, 0f, 0f);
        }

        void StartSynchronizedStroke(float strength, float speed)
        {
            _strokeActive = true;
            _strokePhase = 0f;
            _strokeStrength = Mathf.Clamp01(strength);
            _strokeSpeed = Mathf.Max(0.5f, speed);
            _dipFiredThisStroke = false;
        }

        void UpdateStrokeState(float dt)
        {
            bool racing = raceManager == null || raceManager.CurrentState == RaceState.Racing;
            float speed = boat != null ? Mathf.Max(0f, boat.ForwardSpeed) : 0f;

            if (aiDriver != null)
            {
                if (!racing || aiDriver.HasFinished || speed < 2.5f)
                {
                    _strokeActive = false;
                    _strokeStrength = Mathf.MoveTowards(_strokeStrength, 0f, dt * 3f);
                    return;
                }

                float pace = aiDriver.IsBursting ? 1.55f : Mathf.Lerp(0.85f, 1.30f, Mathf.InverseLerp(4f, 52f, speed));
                _aiAutoCyclePhase += dt * pace / Mathf.Max(0.25f, baseStrokeDuration);
                if (_aiAutoCyclePhase >= 1f)
                {
                    _aiAutoCyclePhase -= 1f;
                    _dipFiredThisStroke = false;
                }

                _strokeActive = true;
                _strokePhase = _aiAutoCyclePhase;
                _strokeStrength = aiDriver.IsBursting ? 1.0f : Mathf.Lerp(0.58f, 0.88f, Mathf.InverseLerp(4f, 48f, speed));

                if (!_dipFiredThisStroke && _strokePhase >= 0.14f)
                {
                    _dipFiredThisStroke = true;
                    OnSynchronizedStrokeDip?.Invoke(_strokeStrength, 0);
                }
                return;
            }

            // Player boat: strokes are driven directly by HandlePlayerPaddle input events.
            if (!_strokeActive)
            {
                _strokeStrength = Mathf.MoveTowards(_strokeStrength, 0f, dt * 3.5f);
                return;
            }

            _strokePhase += (dt * _strokeSpeed) / Mathf.Max(0.25f, baseStrokeDuration);
            if (!_dipFiredThisStroke && _strokePhase >= 0.12f)
            {
                _dipFiredThisStroke = true;
                OnSynchronizedStrokeDip?.Invoke(_strokeStrength, 0);
            }

            if (_strokePhase >= 1f)
            {
                _strokePhase = 0f;
                _strokeActive = false;
                _dipFiredThisStroke = false;
            }
        }

        void ApplySynchronizedPose(float phase, float strength, float idleTime)
        {
            if (seats == null) return;

            // Compute normalized drive [0..1] across the stroke cycle.
            // 0.00 -> 0.48: blade dips down & sweeps aft (power pull)
            // 0.48 -> 1.00: blade flares outward & returns forward clear of the hull
            float driveT;
            float outwardRoll;
            float torsoPitch;
            float power = Mathf.Clamp01(strength);

            if (power > 0.02f)
            {
                if (phase < 0.48f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, phase / 0.48f);
                    driveT = u;
                    outwardRoll = driveOutwardRollDeg;
                    torsoPitch = Mathf.Lerp(torsoForwardLeanDeg, -torsoBackLeanDeg, u) * power;
                }
                else
                {
                    float u = Mathf.SmoothStep(0f, 1f, (phase - 0.48f) / 0.52f);
                    driveT = 1f - u;
                    outwardRoll = Mathf.Lerp(driveOutwardRollDeg, recoveryOutwardRollDeg, Mathf.Sin(u * Mathf.PI));
                    torsoPitch = Mathf.Lerp(-torsoBackLeanDeg, torsoForwardLeanDeg, u) * power;
                }
            }
            else
            {
                // Calm ready pose between strokes / during countdown.
                float breathe = Mathf.Sin(idleTime * 2.2f);
                driveT = 0.5f + breathe * 0.04f;
                outwardRoll = driveOutwardRollDeg + 4f;
                torsoPitch = 6f + breathe * 2.0f;
            }

            float joltWeight = _impactTimer > 0f ? (_impactTimer / 0.28f) * _impactStrength : 0f;
            float joltPitch = joltWeight * -14f * Mathf.Clamp(_impactLocalDir.z, -1f, 1f);
            float joltRoll = joltWeight * 16f * Mathf.Clamp(_impactLocalDir.x, -1f, 1f);

            // Compute shared hull tilt delta applied by Player_controller.LateUpdate via the seat anchor.
            for (int i = 0; i < seats.Length; i++)
            {
                CrewSeatBinding s = seats[i];
                if (s == null) continue;

                int side = s.side >= 0 ? 1 : -1;

                // --- 1. Paddle orientation (layered cleanly on top of hull tilt) ---
                if (s.paddle != null)
                {
                    float pitchDeg = Mathf.Lerp(catchPitchDeg, finishPitchDeg, driveT);
                    // Blend from rest pitch (66 deg) when idle to full stroke sweep when rowing.
                    float blendedPitch = Mathf.Lerp(66f, pitchDeg, Mathf.Max(0.25f, power));
                    float rollDeg = side * Mathf.Lerp(18f, outwardRoll, Mathf.Max(0.35f, power));
                    float yawDeg = side * Mathf.Lerp(-6f, 8f, driveT) * power;

                    Quaternion strokeLocalRot = Quaternion.Euler(blendedPitch, yawDeg, rollDeg);

                    // Player_controller sets paddle.localRotation = visualTilt * paddleRestRot before us.
                    // Extract current visualTilt so the stroke stays locked to the banking/bobbing hull!
                    Quaternion visualTilt = s.paddle.localRotation * Quaternion.Inverse(s.paddleRestRot);
                    s.paddle.localRotation = visualTilt * strokeLocalRot;
                }

                // --- 2. Seated rower bone poses (100% synchronized across all 3 seats!) ---
                float twistDeg = Mathf.Lerp(torsoTwistDeg, -torsoTwistDeg, driveT) * side * power;

                if (s.spine != null)
                    s.spine.localRotation = s.spineRest * Quaternion.Euler(torsoPitch * 0.55f + joltPitch * 0.5f, twistDeg * 0.4f, joltRoll * 0.45f);
                if (s.spine1 != null)
                    s.spine1.localRotation = s.spine1Rest * Quaternion.Euler(torsoPitch * 0.45f + joltPitch * 0.5f, twistDeg * 0.6f, joltRoll * 0.55f);
                if (s.head != null)
                    s.head.localRotation = s.headRest * Quaternion.Euler(-torsoPitch * 0.45f, -twistDeg * 0.55f, 0f);

                // Seated leg pose (kept safely inside cockpit bounds).
                if (s.leftUpLeg != null)
                    s.leftUpLeg.localRotation = s.leftUpLegRest * Quaternion.Euler(78f, 0f, -6f);
                if (s.rightUpLeg != null)
                    s.rightUpLeg.localRotation = s.rightUpLegRest * Quaternion.Euler(78f, 0f, 6f);
                if (s.leftLeg != null)
                    s.leftLeg.localRotation = s.leftLegRest * Quaternion.Euler(-84f, 0f, 0f);
                if (s.rightLeg != null)
                    s.rightLeg.localRotation = s.rightLegRest * Quaternion.Euler(-84f, 0f, 0f);

                // Arms reach forward/outward to hold the paddle shaft cleanly on the active side.
                float armSweep = Mathf.Lerp(-36f, 22f, driveT) * Mathf.Max(0.2f, power);
                float armLift = (power > 0.02f && phase >= 0.48f)
                    ? Mathf.Sin(((phase - 0.48f) / 0.52f) * Mathf.PI) * 14f
                    : 0f;

                if (side > 0)
                {
                    // Starboard (+X) paddle: Right arm drives outer side, Left arm holds top T-grip across body.
                    if (s.rightArm != null)
                        s.rightArm.localRotation = s.rightArmRest * Quaternion.Euler(46f + armSweep, 14f, -26f - armLift);
                    if (s.rightForeArm != null)
                        s.rightForeArm.localRotation = s.rightForeArmRest * Quaternion.Euler(28f, 0f, 0f);
                    if (s.leftArm != null)
                        s.leftArm.localRotation = s.leftArmRest * Quaternion.Euler(52f + armSweep * 0.7f, 28f, 18f);
                    if (s.leftForeArm != null)
                        s.leftForeArm.localRotation = s.leftForeArmRest * Quaternion.Euler(34f, 0f, 0f);
                }
                else
                {
                    // Port (-X) paddle: Left arm drives outer side, Right arm holds top T-grip across body.
                    if (s.leftArm != null)
                        s.leftArm.localRotation = s.leftArmRest * Quaternion.Euler(46f + armSweep, -14f, 26f + armLift);
                    if (s.leftForeArm != null)
                        s.leftForeArm.localRotation = s.leftForeArmRest * Quaternion.Euler(28f, 0f, 0f);
                    if (s.rightArm != null)
                        s.rightArm.localRotation = s.rightArmRest * Quaternion.Euler(52f + armSweep * 0.7f, -28f, -18f);
                    if (s.rightForeArm != null)
                        s.rightForeArm.localRotation = s.rightForeArmRest * Quaternion.Euler(34f, 0f, 0f);
                }
            }
        }

        void ResolveLinks()
        {
            if (boat == null) boat = GetComponent<Player_controller>();
            if (aiDriver == null) aiDriver = GetComponent<AiBoatController>();
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
        }

        void CacheRestPoses()
        {
            if (seats == null || seats.Length == 0)
            {
                _cached = true;
                return;
            }

            for (int i = 0; i < seats.Length; i++)
            {
                CrewSeatBinding s = seats[i];
                if (s == null) continue;

                if (s.seatAnchor != null)
                {
                    s.seatRestPos = s.seatAnchor.localPosition;
                    s.seatRestRot = s.seatAnchor.localRotation;
                }
                if (s.paddle != null)
                {
                    s.paddleRestPos = s.paddle.localPosition;
                    s.paddleRestRot = s.paddle.localRotation;
                }

                if (s.crewRoot == null) continue;
                s.hips = FindBone(s.crewRoot, "Hips");
                s.spine = FindBone(s.crewRoot, "Spine");
                s.spine1 = FindBone(s.crewRoot, "Spine1");
                s.spine2 = FindBone(s.crewRoot, "Spine2");
                s.head = FindBone(s.crewRoot, "Head");
                s.leftUpLeg = FindBone(s.crewRoot, "LeftUpLeg");
                s.rightUpLeg = FindBone(s.crewRoot, "RightUpLeg");
                s.leftLeg = FindBone(s.crewRoot, "LeftLeg");
                s.rightLeg = FindBone(s.crewRoot, "RightLeg");
                s.leftArm = FindBone(s.crewRoot, "LeftArm");
                s.rightArm = FindBone(s.crewRoot, "RightArm");
                s.leftForeArm = FindBone(s.crewRoot, "LeftForeArm");
                s.rightForeArm = FindBone(s.crewRoot, "RightForeArm");

                if (s.hips != null) s.hipsRest = s.hips.localRotation;
                if (s.spine != null) s.spineRest = s.spine.localRotation;
                if (s.spine1 != null) s.spine1Rest = s.spine1.localRotation;
                if (s.spine2 != null) s.spine2Rest = s.spine2.localRotation;
                if (s.head != null) s.headRest = s.head.localRotation;
                if (s.leftUpLeg != null) s.leftUpLegRest = s.leftUpLeg.localRotation;
                if (s.rightUpLeg != null) s.rightUpLegRest = s.rightUpLeg.localRotation;
                if (s.leftLeg != null) s.leftLegRest = s.leftLeg.localRotation;
                if (s.rightLeg != null) s.rightLegRest = s.rightLeg.localRotation;
                if (s.leftArm != null) s.leftArmRest = s.leftArm.localRotation;
                if (s.rightArm != null) s.rightArmRest = s.rightArm.localRotation;
                if (s.leftForeArm != null) s.leftForeArmRest = s.leftForeArm.localRotation;
                if (s.rightForeArm != null) s.rightForeArmRest = s.rightForeArm.localRotation;
            }

            _cached = true;
        }

        static Transform FindBone(Transform root, string boneName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == boneName) return t;
            }
            return null;
        }
    }
}
