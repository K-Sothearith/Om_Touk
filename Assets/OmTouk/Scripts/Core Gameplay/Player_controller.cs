using System;
using UnityEngine;
using UnityEngine.InputSystem;



namespace OmTouk.Gameplay
{
    public enum PaddleGrade
    {
        None,
        Perfect,
        Good,
        Miss
    }

    public struct BoatHudData
    {
        public float ForwardSpeed;
        public float TargetSpeed;
        public float MaxSpeed;
        public float NormalizedSpeed;
        public float BeatPhase;
        public int Combo;
        public PaddleGrade LastPaddleGrade;
        public bool ControlEnabled;
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class Player_controller : MonoBehaviour
    {
        struct VisualChildRestPose
        {
            public Transform Transform;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
        }

        [Header("Control State")]
        [SerializeField] bool controlEnabled = true;
        [SerializeField] bool allowResetHotkey = true;

        [Header("Auto Forward & Deceleration")]
        [Min(0f)] [SerializeField] float baseCruiseSpeed = 3.2f;
        [Min(1f)] [SerializeField] float maxSpeed = 10.5f;
        [Min(0.5f)] [SerializeField] float accelerationRate = 10.0f;
        [Min(0.5f)] [SerializeField] float decelerationRate = 3.5f;
        [Min(0.1f)] [SerializeField] float boostDecayRate = 1.65f;
        [Min(0f)] [SerializeField] float turnSpeedBleed = 0.75f;
        [SerializeField] bool adaptSpeedToHullScale = true;

        [Header("Steering")]
        [Min(1f)] [SerializeField] float turnRateDeg = 65.0f;
        [Range(0.2f, 1.5f)] [SerializeField] float lowSpeedTurnFactor = 0.78f;
        [Min(1f)] [SerializeField] float steerResponsiveness = 10.0f;
        [Min(1f)] [SerializeField] float yawAcceleration = 12.0f;
        [Min(1f)] [SerializeField] float yawReleaseDamping = 16.0f;

        [Header("Rigidbody & Colliders")]
        [Min(1f)] [SerializeField] float boatMass = 120.0f;
        [Min(0f)] [SerializeField] float linearDamping = 1.2f;
        [Min(0f)] [SerializeField] float angularDamping = 3.5f;
        [SerializeField] Vector3 centerOfMass = new Vector3(0f, -0.10f, 0f);
        [SerializeField] PhysicsMaterial hullPhysicsMaterial = null;

        [Header("Water Surface Stability")]
        [SerializeField] bool useStartHeightAsWaterline = true;
        [SerializeField] float waterLevelY = 0.0f;
        [Min(0f)] [SerializeField] float lateralKeelGrip = 7.5f;
        [Min(0f)] [SerializeField] float bobAmplitude = 0.015f;
        [Min(0f)] [SerializeField] float bobFrequency = 2.2f;
        [Range(0f, 15f)] [SerializeField] float maxBankAngleDeg = 5.0f;
        [Range(0f, 10f)] [SerializeField] float maxBoostPitchDeg = 2.5f;
        [Min(1f)] [SerializeField] float visualTiltSmooth = 7.0f;

        [Header("Rhythmic Paddling")]
        [Min(0.2f)] [SerializeField] float beatInterval = 0.65f;
        [Min(0.02f)] [SerializeField] float perfectTolerance = 0.11f;
        [Min(0.05f)] [SerializeField] float goodTolerance = 0.25f;
        [Min(0f)] [SerializeField] float perfectBoostImpulse = 4.2f;
        [Min(0f)] [SerializeField] float goodBoostImpulse = 2.6f;
        [Min(0f)] [SerializeField] float missBoostImpulse = 0.75f;
        [Min(0.05f)] [SerializeField] float minPaddleCooldown = 0.22f;

        [Header("HUD & Debug")]
        [SerializeField] bool showDebugHud = true;

        [Header("Optional Input System Actions")]
        [SerializeField] InputActionReference steerAction = null;
        [SerializeField] InputActionReference paddleAction = null;
        [SerializeField] InputActionReference resetAction = null;
        [SerializeField] InputActionReference pauseAction = null;

        const float RaceSpeedMultiplier = 1.5f;

        const float DriveInputGraceSeconds = 1.5f;

        float _lastDriveInputTime = float.NegativeInfinity;
        Rigidbody _rb;
        AiBoatController _aiDriver;
        Collider[] _colliders;
        VisualChildRestPose[] _visualChildren;

        Vector3 _startPosition;
        Quaternion _startRotation;
        float _activeWaterlineY;

        bool _paddlePressedQueued;
        bool _autoCruiseOnly;
        float _injectedSteer;
        float _injectedSteerTimer;
        float _beatElapsed;
        int _beatIndex;
        int _lastScoredBeatIndex = -1;
        float _paddleCooldownTimer;
        float _boostSpeed;
        float _smoothedSteer;
        float _visualTime;
        float _currentRollDeg;
        float _currentPitchDeg;

        float _lastGradeDisplayTimer;

        public bool ControlEnabled => controlEnabled;
        internal bool HasRecentDriveInput => controlEnabled && Time.fixedTime - _lastDriveInputTime <= DriveInputGraceSeconds;
        public float SteerInput { get; private set; }
        public float SmoothedSteer => _smoothedSteer;
        public float ForwardSpeed { get; private set; }
        public float TargetSpeed { get; private set; }
        public float CurrentYawRateDeg { get; private set; }
        public float MaxSpeed => (_aiDriver?.Profile.maximumSpeed ?? maxSpeed) * GetMotionScale() * RaceSpeedMultiplier;
        public float NormalizedSpeed => MaxSpeed > 0.01f ? Mathf.Clamp01(ForwardSpeed / MaxSpeed) : 0f;
        public float CurrentBoost => _boostSpeed * GetMotionScale() * RaceSpeedMultiplier;
        public float BeatPhase => beatInterval > 0f ? _beatElapsed / beatInterval : 0f;
        public int Combo { get; private set; }
        public PaddleGrade LastPaddleGrade { get; private set; }
        public bool PaddlePressedThisStep => _paddlePressedQueued;
        public Rigidbody Body => _rb;
        internal InputAction HudSteerAction => steerAction != null ? steerAction.action : null;
        internal InputAction HudPaddleAction => paddleAction != null ? paddleAction.action : null;
        internal InputAction HudPauseAction => pauseAction != null ? pauseAction.action : null;
        internal InputAction HudResetAction => resetAction != null ? resetAction.action : null;
        internal bool HudResetEnabled => allowResetHotkey;
        internal float HudPerfectWindow => beatInterval > 0f ? perfectTolerance / beatInterval : 0f;
        internal float HudGoodWindow => beatInterval > 0f ? goodTolerance / beatInterval : 0f;

        public BoatHudData HudData => BuildHudData();

        public event Action OnPausePressed;
        public event Action<PaddleGrade, int> OnPaddleEvaluated;
        public event Action<BoatHudData> OnHudUpdated;
        public event Action OnBoatReset;

        internal static Player_controller FindPlayerBoat()
        {
            foreach (Player_controller boat in FindObjectsByType<Player_controller>(FindObjectsSortMode.None))
            {
                if (!boat.TryGetComponent<AiBoatController>(out _)) return boat;
            }
            return null;
        }

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponents<Collider>();
            _activeWaterlineY = useStartHeightAsWaterline ? transform.position.y : waterLevelY;
            _startPosition = new Vector3(transform.position.x, _activeWaterlineY, transform.position.z);
            _startRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            ConfigurePhysicsBody();
            EnforceWaterlineStability();
            CacheVisualChildren();
        }

        void Reset()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponents<Collider>();
            _activeWaterlineY = useStartHeightAsWaterline ? transform.position.y : waterLevelY;
            ConfigurePhysicsBody();
        }

        void OnEnable()
        {
            if (TryGetComponent(out _aiDriver)) return;

            steerAction?.action?.Enable();
            paddleAction?.action?.Enable();
            resetAction?.action?.Enable();
            pauseAction?.action?.Enable();
        }

        void OnDisable()
        {
            ResetRuntimeInputs();
        }

        void Update()
        {
            if (_aiDriver != null) return;

            if (WasPauseTriggeredThisFrame())
            {
                OnPausePressed?.Invoke();
            }

            if (allowResetHotkey && controlEnabled && WasResetTriggeredThisFrame())
            {
                ResetToStart();
                return;
            }

            ReadPlayerInput();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (_lastGradeDisplayTimer > 0f)
            {
                _lastGradeDisplayTimer = Mathf.Max(0f, _lastGradeDisplayTimer - dt);
            }

            if (_injectedSteerTimer > 0f)
            {
                _injectedSteerTimer = Mathf.Max(0f, _injectedSteerTimer - dt);
                if (_injectedSteerTimer <= 0f)
                {
                    _injectedSteer = 0f;
                }
            }

            if (_aiDriver != null)
            {
                _aiDriver.GetDriveCommand(dt, out float steer, out float speed, out Vector3 separationForce);
                SteerInput = steer;
                UpdateSteeringAndMotion(dt, speed, _aiDriver.Profile, _aiDriver.ApplyPersonalityHandling);
                if (separationForce != Vector3.zero) _rb.AddForce(separationForce, ForceMode.Acceleration);
                return;
            }

            if (controlEnabled)
            {
                if (_paddlePressedQueued || Mathf.Abs(SteerInput) > 0.1f)
                    _lastDriveInputTime = Time.fixedTime;
                AdvanceBeatClock(dt);
                if (_paddlePressedQueued)
                {
                    EvaluatePaddleInput();
                }
            }
            else
            {
                ResetPaddlingCycle();
            }

            UpdateSteeringAndMotion(dt);
            EnforceWaterlineStability();
            _paddlePressedQueued = false;

            OnHudUpdated?.Invoke(BuildHudData());
        }

        void LateUpdate()
        {
            UpdateVisualWaterStability(Time.deltaTime);
        }

        void OnCollisionStay(Collision collision)
        {
            if (_aiDriver == null) EnforceWaterlineStability();
        }

        public void ConfigurePhysicsBody()
        {
            if (_rb != null)
            {
                _rb.mass = boatMass;
                _rb.linearDamping = linearDamping;
                _rb.angularDamping = angularDamping;
                _rb.automaticCenterOfMass = false;
                _rb.centerOfMass = centerOfMass;
                _rb.useGravity = false;
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
                _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                _rb.constraints = RigidbodyConstraints.FreezePositionY
                                | RigidbodyConstraints.FreezeRotationX
                                | RigidbodyConstraints.FreezeRotationZ;
            }

            if (_colliders == null || _colliders.Length == 0)
            {
                _colliders = GetComponents<Collider>();
            }

            if (hullPhysicsMaterial == null)
            {
                hullPhysicsMaterial = new PhysicsMaterial("OmTouk_Boat_RuntimePhysics")
                {
                    dynamicFriction = 0.05f,
                    staticFriction = 0.05f,
                    bounciness = 0.0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum,
                    bounceCombine = PhysicsMaterialCombine.Minimum
                };
            }

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null && !_colliders[i].isTrigger)
                {
                    _colliders[i].sharedMaterial = hullPhysicsMaterial;
                }
            }
        }

        public void SetControlEnabled(bool enabled)
        {
            controlEnabled = enabled;
            if (!enabled)
            {
                ResetRuntimeInputs();
            }
        }

        internal void SetAutoCruiseOnly(bool active)
        {
            _autoCruiseOnly = active;
            if (active)
            {
                SteerInput = 0f;
                _smoothedSteer = 0f;
                _paddlePressedQueued = false;
                _injectedSteer = 0f;
                _injectedSteerTimer = 0f;
            }
        }

        internal void InjectTutorialSteer(float steer, float durationSeconds)
        {
            _autoCruiseOnly = false;
            _injectedSteer = Mathf.Clamp(steer, -1f, 1f);
            _injectedSteerTimer = Mathf.Max(0.05f, durationSeconds);
            SteerInput = _injectedSteer;
            _lastDriveInputTime = Time.fixedTime;
        }

        internal void InjectTutorialPaddle()
        {
            _autoCruiseOnly = false;
            _paddlePressedQueued = true;
            _lastDriveInputTime = Time.fixedTime;
        }

        public void SetStartPose(Vector3 position, Quaternion rotation)
        {
            _activeWaterlineY = useStartHeightAsWaterline ? position.y : waterLevelY;
            _startPosition = new Vector3(position.x, _activeWaterlineY, position.z);
            _startRotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
        }

        public void ResetToStart()
        {
            ResetBoat(_startPosition, _startRotation);
        }

        public void ResetBoat(Vector3 position, Quaternion rotation)
        {
            _activeWaterlineY = useStartHeightAsWaterline ? position.y : waterLevelY;
            ApplyBoatPose(position, rotation);
            OnBoatReset?.Invoke();
        }

        internal void RecoverToPose(Vector3 position, Quaternion rotation) => ApplyBoatPose(position, rotation);

        void ApplyBoatPose(Vector3 position, Quaternion rotation)
        {
            Vector3 flatPos = new Vector3(position.x, _activeWaterlineY, position.z);
            Quaternion flatRot = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);

            transform.position = flatPos;
            transform.rotation = flatRot;

            if (_rb != null)
            {
                _rb.position = flatPos;
                _rb.rotation = flatRot;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }

            ResetRuntimeInputs();
            ForwardSpeed = 0f;
            TargetSpeed = 0f;
            CurrentYawRateDeg = 0f;

            _lastGradeDisplayTimer = 0f;

            _currentRollDeg = 0f;
            _currentPitchDeg = 0f;
            ResetVisualChildrenToRest();

            OnHudUpdated?.Invoke(BuildHudData());
        }

        float GetMotionScale()
        {
            if (!adaptSpeedToHullScale) return 1f;
            float scaleZ = Mathf.Abs(transform.lossyScale.z);
            return scaleZ <= 1.05f ? 1f : Mathf.Max(1f, scaleZ * 0.55f);
        }

        BoatHudData BuildHudData()
        {
            return new BoatHudData
            {
                ForwardSpeed = ForwardSpeed,
                TargetSpeed = TargetSpeed,
                MaxSpeed = MaxSpeed,
                NormalizedSpeed = NormalizedSpeed,
                BeatPhase = BeatPhase,
                Combo = Combo,
                LastPaddleGrade = LastPaddleGrade,
                ControlEnabled = controlEnabled
            };
        }

        void CacheVisualChildren()
        {
            int count = transform.childCount;
            _visualChildren = new VisualChildRestPose[count];
            for (int i = 0; i < count; i++)
            {
                Transform child = transform.GetChild(i);
                _visualChildren[i] = new VisualChildRestPose
                {
                    Transform = child,
                    LocalPosition = child.localPosition,
                    LocalRotation = child.localRotation
                };
            }
        }

        void ResetVisualChildrenToRest()
        {
            if (_visualChildren == null) return;
            for (int i = 0; i < _visualChildren.Length; i++)
            {
                Transform child = _visualChildren[i].Transform;
                if (child == null) continue;
                child.localPosition = _visualChildren[i].LocalPosition;
                child.localRotation = _visualChildren[i].LocalRotation;
            }
        }

        void ResetRuntimeInputs()
        {
            _lastDriveInputTime = float.NegativeInfinity;
            SteerInput = 0f;
            _smoothedSteer = 0f;
            _paddlePressedQueued = false;
            _autoCruiseOnly = false;
            _injectedSteer = 0f;
            _injectedSteerTimer = 0f;
            ResetPaddlingCycle();
        }

        void ResetPaddlingCycle()
        {
            _beatElapsed = 0f;
            _beatIndex = 0;
            _lastScoredBeatIndex = -1;
            _paddleCooldownTimer = 0f;
            _boostSpeed = 0f;
            Combo = 0;
            LastPaddleGrade = PaddleGrade.None;
        }

        void AdvanceBeatClock(float dt)
        {
            if (_paddleCooldownTimer > 0f)
            {
                _paddleCooldownTimer = Mathf.Max(0f, _paddleCooldownTimer - dt);
            }

            if (beatInterval <= 0f) return;

            _beatElapsed += dt;
            while (_beatElapsed >= beatInterval)
            {
                _beatElapsed -= beatInterval;
                _beatIndex++;
            }
        }

        void EvaluatePaddleInput()
        {
            if (_paddleCooldownTimer > 0f || beatInterval <= 0f)
            {
                return;
            }

            _paddleCooldownTimer = minPaddleCooldown;

            float distanceToBeat = Mathf.Min(_beatElapsed, beatInterval - _beatElapsed);
            int targetBeatIndex = _beatElapsed <= beatInterval * 0.5f ? _beatIndex : _beatIndex + 1;

            PaddleGrade grade;
            float impulse;

            if (targetBeatIndex == _lastScoredBeatIndex)
            {
                grade = PaddleGrade.Miss;
                impulse = 0f;
                Combo = 0;
            }
            else if (distanceToBeat <= perfectTolerance)
            {
                grade = PaddleGrade.Perfect;
                impulse = perfectBoostImpulse;
                _lastScoredBeatIndex = targetBeatIndex;
                Combo++;
            }
            else if (distanceToBeat <= goodTolerance)
            {
                grade = PaddleGrade.Good;
                impulse = goodBoostImpulse;
                _lastScoredBeatIndex = targetBeatIndex;
                Combo++;
            }
            else
            {
                grade = PaddleGrade.Miss;
                impulse = missBoostImpulse;
                Combo = 0;
            }

            if (impulse > 0f)
            {
                float maxBoost = grade == PaddleGrade.Miss
                    ? Mathf.Min(1.8f, Mathf.Max(0f, maxSpeed - baseCruiseSpeed))
                    : Mathf.Max(0f, maxSpeed - baseCruiseSpeed);
                _boostSpeed = Mathf.Clamp(_boostSpeed + impulse, 0f, maxBoost);
            }

            LastPaddleGrade = grade;
            _lastGradeDisplayTimer = 0.65f;
            OnPaddleEvaluated?.Invoke(grade, Combo);
        }

        void ReadPlayerInput()
        {
            if (!controlEnabled || _autoCruiseOnly)
            {
                SteerInput = 0f;
                _paddlePressedQueued = false;
                return;
            }

            float rawSteer = Mathf.Clamp(ReadSteerValue(), -1f, 1f);
            SteerInput = Mathf.Abs(rawSteer) > 0.01f
                ? rawSteer
                : (_injectedSteerTimer > 0f ? _injectedSteer : 0f);

            if (WasPaddleTriggeredThisFrame())
            {
                _paddlePressedQueued = true;
            }
        }

        float ReadSteerValue()
        {
            if (steerAction != null && steerAction.action != null)
            {
                return steerAction.action.ReadValue<float>();
            }

            float steer = 0f;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                float stickX = pad.leftStick.ReadValue().x;
                if (Mathf.Abs(stickX) > Mathf.Abs(steer)) steer = stickX;
            }

            return steer;
        }

        bool WasPaddleTriggeredThisFrame()
        {
            if (paddleAction != null && paddleAction.action != null)
            {
                return paddleAction.action.WasPressedThisFrame();
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                return true;
            }

            Gamepad pad = Gamepad.current;
            return pad != null && pad.buttonSouth.wasPressedThisFrame;
        }

        bool WasResetTriggeredThisFrame()
        {
            if (resetAction != null && resetAction.action != null)
            {
                return resetAction.action.WasPressedThisFrame();
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                return true;
            }

            Gamepad pad = Gamepad.current;
            return pad != null && pad.selectButton.wasPressedThisFrame;
        }

        bool WasPauseTriggeredThisFrame()
        {
            if (pauseAction != null && pauseAction.action != null)
            {
                return pauseAction.action.WasPressedThisFrame();
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                return true;
            }

            Gamepad pad = Gamepad.current;
            return pad != null && pad.startButton.wasPressedThisFrame;
        }

        void UpdateSteeringAndMotion(float dt, float? aiSpeed = null, AiRacingProfile profile = null,
            bool applyPersonalityHandling = false)
        {
            if (_rb == null) return;

            float scale = GetMotionScale();
            float speedScale = scale * RaceSpeedMultiplier;
            float scaledMax = (profile?.maximumSpeed ?? maxSpeed) * speedScale;
            float scaledAccel = accelerationRate * scale;
            float scaledDecel = decelerationRate * scale;

            Vector3 velocity = _rb.linearVelocity;
            ForwardSpeed = Vector3.Dot(velocity, transform.forward);

            float steerResponse = steerResponsiveness;
            if (applyPersonalityHandling && profile != null)
            {
                scaledAccel *= profile.accelerationMultiplier;
                scaledDecel *= profile.brakingMultiplier;
                steerResponse *= profile.steeringResponsivenessMultiplier;
            }
            _smoothedSteer = Mathf.MoveTowards(_smoothedSteer, SteerInput, steerResponse * dt);

            if (aiSpeed.HasValue)
            {
                TargetSpeed = Mathf.Clamp(aiSpeed.Value * speedScale, -scaledMax, scaledMax);
            }
            else if (controlEnabled)
            {
                float turnDrag = turnSpeedBleed * Mathf.Abs(_smoothedSteer);
                float totalBoostDecay = boostDecayRate + turnDrag;
                _boostSpeed = Mathf.MoveTowards(_boostSpeed, 0f, totalBoostDecay * dt);

                TargetSpeed = Mathf.Min(scaledMax, (baseCruiseSpeed + _boostSpeed) * speedScale);
            }
            else
            {
                _boostSpeed = 0f;
                TargetSpeed = 0f;
            }

            float rate = TargetSpeed >= ForwardSpeed ? scaledAccel : scaledDecel;
            float nextForwardSpeed = Mathf.MoveTowards(ForwardSpeed, TargetSpeed, rate * dt);

            Vector3 lateralVelocity = Vector3.Project(velocity, transform.right);
            float lateralKeep = Mathf.Exp(-lateralKeelGrip * dt);
            Vector3 dampedLateral = lateralVelocity * lateralKeep;

            Vector3 newVelocity = transform.forward * nextForwardSpeed + dampedLateral;
            newVelocity.y = 0f;
            float maxCap = profile == null ? scaledMax : scaledMax * 1.15f;
            if (newVelocity.magnitude > maxCap)
            {
                newVelocity = newVelocity.normalized * maxCap;
            }
            _rb.linearVelocity = newVelocity;

            float speedRatio = scaledMax > 0.01f ? Mathf.Clamp01(Mathf.Abs(nextForwardSpeed) / scaledMax) : 0f;
            float turnSpeedScale = Mathf.Lerp(lowSpeedTurnFactor, 1.0f, speedRatio);
            float targetYawRad = _smoothedSteer * turnRateDeg * turnSpeedScale * Mathf.Deg2Rad;
            float yawRateChange = Mathf.Abs(SteerInput) > 0.01f ? yawAcceleration : yawReleaseDamping;

            Vector3 angVel = _rb.angularVelocity;
            angVel.x = 0f;
            angVel.y = Mathf.MoveTowards(angVel.y, targetYawRad, yawRateChange * dt);
            float maxYawRad = 180.0f * Mathf.Deg2Rad;
            angVel.y = Mathf.Clamp(angVel.y, -maxYawRad, maxYawRad);
            angVel.z = 0f;
            _rb.angularVelocity = angVel;

            ForwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            CurrentYawRateDeg = _rb.angularVelocity.y * Mathf.Rad2Deg;
        }

        void EnforceWaterlineStability()
        {
            if (_rb == null) return;

            Vector3 pos = transform.position;
            if (Mathf.Abs(pos.y - _activeWaterlineY) > 0.0001f || Mathf.Abs(_rb.position.y - _activeWaterlineY) > 0.0001f)
            {
                pos.y = _activeWaterlineY;
                transform.position = pos;
                _rb.position = pos;
            }

            Vector3 vel = _rb.linearVelocity;
            if (Mathf.Abs(vel.y) > 0.0001f)
            {
                vel.y = 0f;
                _rb.linearVelocity = vel;
            }

            Vector3 angVel = _rb.angularVelocity;
            if (Mathf.Abs(angVel.x) > 0.0001f || Mathf.Abs(angVel.z) > 0.0001f)
            {
                angVel.x = 0f;
                angVel.z = 0f;
                _rb.angularVelocity = angVel;
            }

            Vector3 euler = transform.rotation.eulerAngles;
            if (Mathf.Abs(Mathf.DeltaAngle(euler.x, 0f)) > 0.01f || Mathf.Abs(Mathf.DeltaAngle(euler.z, 0f)) > 0.01f)
            {
                Quaternion upright = Quaternion.Euler(0f, euler.y, 0f);
                transform.rotation = upright;
                _rb.rotation = upright;
            }
        }

        void UpdateVisualWaterStability(float dt)
        {
            if (_visualChildren == null || _visualChildren.Length == 0) return;

            _visualTime += dt;

            float bobOffsetY = Mathf.Sin(_visualTime * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
            float targetRollDeg = -_smoothedSteer * maxBankAngleDeg;

            float maxBoost = Mathf.Max(0.01f, maxSpeed - baseCruiseSpeed);
            float boostRatio = Mathf.Clamp01(_boostSpeed / maxBoost);
            float targetPitchDeg = -boostRatio * maxBoostPitchDeg;

            _currentRollDeg = Mathf.Lerp(_currentRollDeg, targetRollDeg, Mathf.Clamp01(visualTiltSmooth * dt));
            _currentPitchDeg = Mathf.Lerp(_currentPitchDeg, targetPitchDeg, Mathf.Clamp01(visualTiltSmooth * dt));

            Quaternion visualTilt = Quaternion.Euler(_currentPitchDeg, 0f, _currentRollDeg);
            Vector3 bobOffset = new Vector3(0f, bobOffsetY, 0f);

            for (int i = 0; i < _visualChildren.Length; i++)
            {
                Transform child = _visualChildren[i].Transform;
                if (child == null) continue;

                child.localPosition = visualTilt * _visualChildren[i].LocalPosition + bobOffset;
                child.localRotation = visualTilt * _visualChildren[i].LocalRotation;
            }
        }

        void OnGUI()
        {
            if (_aiDriver != null || !showDebugHud) return;

            const float pad = 14f;
            const float width = 260f;
            const float height = 94f;

            GUI.Box(new Rect(pad, pad, width, height), "Om Touk — Boat HUD");

            float y = pad + 26f;
            GUI.Label(new Rect(pad + 10f, y, width - 20f, 20f),
                $"Speed: {ForwardSpeed:F1} / {MaxSpeed:F1} m/s  (Boost +{CurrentBoost:F1})");
            y += 22f;

            float barW = width - 20f;
            GUI.Box(new Rect(pad + 10f, y, barW, 12f), GUIContent.none);
            float markerX = pad + 10f + BeatPhase * (barW - 8f);
            GUI.Box(new Rect(pad + 10f, y, 8f, 12f), "|");
            GUI.Box(new Rect(markerX, y, 8f, 12f), "O");
            y += 16f;

            string gradeLabel = _lastGradeDisplayTimer > 0f && LastPaddleGrade != PaddleGrade.None
                ? $"{LastPaddleGrade} (x{Combo})"
                : "Press SPACE on beat | A/D Steer | R Reset";
            GUI.Label(new Rect(pad + 10f, y, width - 20f, 20f), gradeLabel);
        }
    }
}
