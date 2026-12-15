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

    public enum BoatCollisionType
    {
        None,
        Log,
        Rock,
        Boat,
        Riverbank
    }

    public struct BoatHudData
    {
        public float ForwardSpeed;
        public float TargetSpeed;
        public float MaxSpeed;
        public float NormalizedSpeed;
        public float CurrentStamina;
        public float MaxStamina;
        public float NormalizedStamina;
        public bool IsExhausted;
        public float BeatPhase;
        public int Combo;
        public PaddleGrade LastPaddleGrade;
        public bool IsCollisionSlowed;
        public bool IsBraking;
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
        [Min(0f)] [SerializeField] float minBrakeSpeed = 1.2f;
        [Min(1f)] [SerializeField] float maxSpeed = 10.5f;
        [Min(0.5f)] [SerializeField] float accelerationRate = 16.0f;
        [Min(0.5f)] [SerializeField] float decelerationRate = 3.5f;
        [Min(0.5f)] [SerializeField] float brakeDeceleration = 7.5f;
        [Min(0.1f)] [SerializeField] float boostDecayRate = 1.50f;
        [Min(0f)] [SerializeField] float turnSpeedBleed = 0.65f;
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
        [Min(0.05f)] [SerializeField] float minPaddleCooldown = 0.14f;

        [Header("Stamina")]
        [Min(1f)] [SerializeField] float maxStamina = 100.0f;
        [Min(0f)] [SerializeField] float perfectStaminaCost = 10.0f;
        [Min(0f)] [SerializeField] float goodStaminaCost = 8.0f;
        [Min(0f)] [SerializeField] float missStaminaCost = 4.0f;
        [Min(0f)] [SerializeField] float staminaRegenRate = 22.0f;
        [Min(0f)] [SerializeField] float staminaRegenDelay = 0.85f;
        [Min(0f)] [SerializeField] float exhaustionRecoveryThreshold = 20.0f;

        [Header("Obstacle Collisions")]
        [Min(0.1f)] [SerializeField] float minCollisionImpactSpeed = 0.8f;
        [Min(0.05f)] [SerializeField] float collisionPenaltyCooldown = 0.45f;
        [Range(0.1f, 1f)] [SerializeField] float rockSpeedFactor = 0.40f;
        [Min(0.1f)] [SerializeField] float rockPenaltyDuration = 1.10f;
        [Min(0f)] [SerializeField] float rockDeflectSpeed = 2.6f;
        [Range(0.1f, 1f)] [SerializeField] float logSpeedFactor = 0.55f;
        [Min(0.1f)] [SerializeField] float logPenaltyDuration = 0.85f;
        [Min(0f)] [SerializeField] float logDeflectSpeed = 2.0f;
        [Range(0.1f, 1f)] [SerializeField] float boatSpeedFactor = 0.72f;
        [Min(0.1f)] [SerializeField] float boatPenaltyDuration = 0.55f;
        [Min(0f)] [SerializeField] float boatDeflectSpeed = 1.6f;
        [Range(0.1f, 1f)] [SerializeField] float bankSpeedFactor = 0.78f;
        [Min(0.1f)] [SerializeField] float bankPenaltyDuration = 0.40f;
        [Min(0f)] [SerializeField] float bankDeflectSpeed = 1.2f;
        [Min(0f)] [SerializeField] float collisionStaminaPenalty = 8.0f;
        [Min(10f)] [SerializeField] float maxCollisionYawDeg = 180.0f;

        [Header("HUD & Debug")]
        [SerializeField] bool showDebugHud = true;

        [Header("Optional Input System Actions")]
        [SerializeField] InputActionReference steerAction = null;
        [SerializeField] InputActionReference paddleAction = null;
        [SerializeField] InputActionReference brakeAction = null;
        [SerializeField] InputActionReference resetAction = null;
        [SerializeField] InputActionReference pauseAction = null;

        Rigidbody _rb;
        Collider[] _colliders;
        VisualChildRestPose[] _visualChildren;

        Vector3 _startPosition;
        Quaternion _startRotation;
        float _activeWaterlineY;

        bool _paddlePressedQueued;
        float _beatElapsed;
        int _beatIndex;
        int _lastScoredBeatIndex = -1;
        float _paddleCooldownTimer;
        float _boostSpeed;
        float _smoothedSteer;
        float _visualTime;
        float _currentRollDeg;
        float _currentPitchDeg;

        float _currentStamina;
        float _staminaRegenTimer;
        bool _isExhausted;

        float _collisionSlowTimer;
        float _collisionSlowFactor = 1f;
        float _collisionCooldownTimer;
        float _lastGradeDisplayTimer;

        public bool ControlEnabled => controlEnabled;
        public float SteerInput { get; private set; }
        public float SmoothedSteer => _smoothedSteer;
        public bool IsBraking { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float TargetSpeed { get; private set; }
        public float CurrentYawRateDeg { get; private set; }
        public float MaxSpeed => maxSpeed * GetMotionScale();
        public float NormalizedSpeed => MaxSpeed > 0.01f ? Mathf.Clamp01(ForwardSpeed / MaxSpeed) : 0f;
        public float CurrentBoost => _boostSpeed * GetMotionScale();
        public float BeatPhase => beatInterval > 0f ? _beatElapsed / beatInterval : 0f;
        public int Combo { get; private set; }
        public PaddleGrade LastPaddleGrade { get; private set; }
        public float CurrentStamina => _currentStamina;
        public float MaxStamina => maxStamina;
        public float NormalizedStamina => maxStamina > 0.01f ? Mathf.Clamp01(_currentStamina / maxStamina) : 0f;
        public bool IsExhausted => _isExhausted;
        public bool IsCollisionSlowed => _collisionSlowTimer > 0f;
        public BoatCollisionType LastCollisionType { get; private set; }
        public bool PaddlePressedThisStep => _paddlePressedQueued;
        public Rigidbody Body => _rb;
        public BoatHudData HudData => BuildHudData();

        public event Action OnPausePressed;
        public event Action<PaddleGrade, int> OnPaddleEvaluated;
        public event Action<float, float, bool> OnStaminaChanged;
        public event Action<BoatCollisionType, float> OnObstacleCollision;
        public event Action<BoatHudData> OnHudUpdated;
        public event Action OnBoatReset;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponents<Collider>();
            _activeWaterlineY = useStartHeightAsWaterline ? transform.position.y : waterLevelY;
            _startPosition = new Vector3(transform.position.x, _activeWaterlineY, transform.position.z);
            _startRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            _currentStamina = maxStamina;
            _isExhausted = false;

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
            steerAction?.action?.Enable();
            paddleAction?.action?.Enable();
            brakeAction?.action?.Enable();
            resetAction?.action?.Enable();
            pauseAction?.action?.Enable();
        }

        void OnDisable()
        {
            ResetRuntimeInputs();
        }

        void Update()
        {
            if (WasPauseTriggeredThisFrame())
            {
                OnPausePressed?.Invoke();
            }

            if (allowResetHotkey && WasResetTriggeredThisFrame())
            {
                ResetToStart();
                return;
            }

            ReadPlayerInput();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (_collisionCooldownTimer > 0f)
            {
                _collisionCooldownTimer = Mathf.Max(0f, _collisionCooldownTimer - dt);
            }

            if (_collisionSlowTimer > 0f)
            {
                _collisionSlowTimer = Mathf.Max(0f, _collisionSlowTimer - dt);
                if (_collisionSlowTimer <= 0f)
                {
                    _collisionSlowFactor = 1f;
                }
            }

            if (_lastGradeDisplayTimer > 0f)
            {
                _lastGradeDisplayTimer = Mathf.Max(0f, _lastGradeDisplayTimer - dt);
            }

            if (controlEnabled)
            {
                AdvanceBeatClock(dt);
                if (_paddlePressedQueued)
                {
                    EvaluatePaddleInput();
                }
                UpdateStamina(dt);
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

        void OnCollisionEnter(Collision collision)
        {
            HandleCollision(collision);
        }

        void OnCollisionStay(Collision collision)
        {
            EnforceWaterlineStability();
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

            _currentStamina = maxStamina;
            _staminaRegenTimer = 0f;
            _isExhausted = false;

            _collisionSlowTimer = 0f;
            _collisionSlowFactor = 1f;
            _collisionCooldownTimer = 0f;
            LastCollisionType = BoatCollisionType.None;
            _lastGradeDisplayTimer = 0f;

            _currentRollDeg = 0f;
            _currentPitchDeg = 0f;
            ResetVisualChildrenToRest();

            OnStaminaChanged?.Invoke(_currentStamina, maxStamina, _isExhausted);
            OnHudUpdated?.Invoke(BuildHudData());
            OnBoatReset?.Invoke();
        }

        public void ApplyExternalObstacleHit(BoatCollisionType type, Vector3 worldPushDirection, float impactSpeed)
        {
            ApplyObstaclePenalty(type, worldPushDirection, impactSpeed);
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
                CurrentStamina = _currentStamina,
                MaxStamina = maxStamina,
                NormalizedStamina = NormalizedStamina,
                IsExhausted = _isExhausted,
                BeatPhase = BeatPhase,
                Combo = Combo,
                LastPaddleGrade = LastPaddleGrade,
                IsCollisionSlowed = IsCollisionSlowed,
                IsBraking = IsBraking,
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
            SteerInput = 0f;
            _smoothedSteer = 0f;
            IsBraking = false;
            _paddlePressedQueued = false;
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

            if (_isExhausted || _currentStamina <= 0.01f)
            {
                Combo = 0;
                LastPaddleGrade = PaddleGrade.Miss;
                _lastGradeDisplayTimer = 0.65f;
                OnPaddleEvaluated?.Invoke(PaddleGrade.Miss, Combo);
                return;
            }

            float distanceToBeat = Mathf.Min(_beatElapsed, beatInterval - _beatElapsed);
            int targetBeatIndex = _beatElapsed <= beatInterval * 0.5f ? _beatIndex : _beatIndex + 1;

            PaddleGrade grade;
            float impulse;
            float staminaCost;

            if (targetBeatIndex == _lastScoredBeatIndex)
            {
                grade = PaddleGrade.Miss;
                impulse = 0f;
                staminaCost = missStaminaCost;
                Combo = 0;
            }
            else if (distanceToBeat <= perfectTolerance)
            {
                grade = PaddleGrade.Perfect;
                impulse = perfectBoostImpulse;
                staminaCost = perfectStaminaCost;
                _lastScoredBeatIndex = targetBeatIndex;
                Combo++;
            }
            else if (distanceToBeat <= goodTolerance)
            {
                grade = PaddleGrade.Good;
                impulse = goodBoostImpulse;
                staminaCost = goodStaminaCost;
                _lastScoredBeatIndex = targetBeatIndex;
                Combo++;
            }
            else
            {
                grade = PaddleGrade.Miss;
                impulse = missBoostImpulse;
                staminaCost = missStaminaCost;
                Combo = 0;
            }

            ConsumeStamina(staminaCost);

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

        void ConsumeStamina(float amount)
        {
            if (amount <= 0f) return;

            _currentStamina = Mathf.Max(0f, _currentStamina - amount);
            _staminaRegenTimer = staminaRegenDelay;

            if (_currentStamina <= 0.01f)
            {
                _currentStamina = 0f;
                _isExhausted = true;
            }

            OnStaminaChanged?.Invoke(_currentStamina, maxStamina, _isExhausted);
        }

        void UpdateStamina(float dt)
        {
            if (_staminaRegenTimer > 0f)
            {
                _staminaRegenTimer = Mathf.Max(0f, _staminaRegenTimer - dt);
                return;
            }

            if (_currentStamina >= maxStamina) return;

            _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRegenRate * dt);
            if (_isExhausted && _currentStamina >= exhaustionRecoveryThreshold)
            {
                _isExhausted = false;
            }

            OnStaminaChanged?.Invoke(_currentStamina, maxStamina, _isExhausted);
        }

        void HandleCollision(Collision collision)
        {
            EnforceWaterlineStability();

            if (collision == null || collision.collider == null) return;
            if (_collisionCooldownTimer > 0f) return;

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < minCollisionImpactSpeed && collision.contactCount > 0)
            {
                impactSpeed = Mathf.Max(impactSpeed, Mathf.Abs(ForwardSpeed));
            }
            if (impactSpeed < minCollisionImpactSpeed) return;

            BoatCollisionType type = ClassifyCollision(collision.collider);
            Vector3 normal = Vector3.zero;
            if (collision.contactCount > 0)
            {
                normal = collision.GetContact(0).normal;
            }
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = transform.position - collision.collider.bounds.ClosestPoint(transform.position);
                normal.y = 0f;
            }
            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = -transform.forward;
            }
            normal.Normalize();

            ApplyObstaclePenalty(type, normal, impactSpeed);
        }

        BoatCollisionType ClassifyCollision(Collider other)
        {
            if (other.GetComponentInParent<Player_controller>() != null)
            {
                return BoatCollisionType.Boat;
            }

            string lowerName = other.name.ToLowerInvariant();
            if (lowerName.Contains("boat") || other.CompareTag("Player"))
            {
                return BoatCollisionType.Boat;
            }
            if (lowerName.Contains("rock"))
            {
                return BoatCollisionType.Rock;
            }
            if (lowerName.Contains("log") || lowerName.Contains("wood") || lowerName.Contains("branch"))
            {
                return BoatCollisionType.Log;
            }
            return BoatCollisionType.Riverbank;
        }

        void ApplyObstaclePenalty(BoatCollisionType type, Vector3 pushDirection, float impactSpeed)
        {
            float speedFactor;
            float penaltyDuration;
            float deflectBase;
            float staminaHit = 0f;

            switch (type)
            {
                case BoatCollisionType.Rock:
                    speedFactor = rockSpeedFactor;
                    penaltyDuration = rockPenaltyDuration;
                    deflectBase = rockDeflectSpeed;
                    staminaHit = collisionStaminaPenalty;
                    break;
                case BoatCollisionType.Log:
                    speedFactor = logSpeedFactor;
                    penaltyDuration = logPenaltyDuration;
                    deflectBase = logDeflectSpeed;
                    staminaHit = collisionStaminaPenalty * 0.75f;
                    break;
                case BoatCollisionType.Boat:
                    speedFactor = boatSpeedFactor;
                    penaltyDuration = boatPenaltyDuration;
                    deflectBase = boatDeflectSpeed;
                    break;
                default:
                    speedFactor = bankSpeedFactor;
                    penaltyDuration = bankPenaltyDuration;
                    deflectBase = bankDeflectSpeed;
                    break;
            }

            _collisionCooldownTimer = collisionPenaltyCooldown;
            _collisionSlowFactor = Mathf.Min(_collisionSlowFactor, speedFactor);
            _collisionSlowTimer = Mathf.Max(_collisionSlowTimer, penaltyDuration);
            _boostSpeed *= speedFactor;
            Combo = 0;
            LastCollisionType = type;

            if (staminaHit > 0f)
            {
                ConsumeStamina(staminaHit);
            }

            if (_rb != null)
            {
                Vector3 horizNormal = new Vector3(pushDirection.x, 0f, pushDirection.z);
                if (horizNormal.sqrMagnitude > 0.0001f)
                {
                    horizNormal.Normalize();
                }
                else
                {
                    horizNormal = -transform.forward;
                }

                float scale = GetMotionScale();
                Vector3 vel = _rb.linearVelocity * speedFactor;
                vel += horizNormal * (deflectBase * scale);
                vel.y = 0f;

                float maxAllowed = MaxSpeed * 1.15f;
                if (vel.magnitude > maxAllowed)
                {
                    vel = vel.normalized * maxAllowed;
                }
                _rb.linearVelocity = vel;
            }

            float severity = Mathf.Clamp01(impactSpeed / Mathf.Max(1f, MaxSpeed));
            OnObstacleCollision?.Invoke(type, severity);
        }

        void ReadPlayerInput()
        {
            if (!controlEnabled)
            {
                SteerInput = 0f;
                IsBraking = false;
                _paddlePressedQueued = false;
                return;
            }

            SteerInput = Mathf.Clamp(ReadSteerValue(), -1f, 1f);
            IsBraking = IsBrakeHeld();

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

        bool IsBrakeHeld()
        {
            if (brakeAction != null && brakeAction.action != null)
            {
                return brakeAction.action.IsPressed();
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.sKey.isPressed || kb.downArrowKey.isPressed))
            {
                return true;
            }

            Gamepad pad = Gamepad.current;
            return pad != null && pad.leftTrigger.ReadValue() > 0.25f;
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

        void UpdateSteeringAndMotion(float dt)
        {
            if (_rb == null) return;

            float scale = GetMotionScale();
            float scaledCruise = baseCruiseSpeed * scale;
            float scaledMinBrake = minBrakeSpeed * scale;
            float scaledMax = maxSpeed * scale;
            float scaledAccel = accelerationRate * scale;
            float scaledDecel = decelerationRate * scale;
            float scaledBrakeDecel = brakeDeceleration * scale;

            Vector3 velocity = _rb.linearVelocity;
            ForwardSpeed = Vector3.Dot(velocity, transform.forward);

            _smoothedSteer = Mathf.MoveTowards(_smoothedSteer, SteerInput, steerResponsiveness * dt);

            if (controlEnabled)
            {
                float turnDrag = turnSpeedBleed * Mathf.Abs(_smoothedSteer);
                float totalBoostDecay = boostDecayRate + turnDrag;
                _boostSpeed = Mathf.MoveTowards(_boostSpeed, 0f, totalBoostDecay * dt);

                if (IsBraking)
                {
                    _boostSpeed = Mathf.MoveTowards(_boostSpeed, 0f, brakeDeceleration * dt);
                    TargetSpeed = Mathf.Min(scaledCruise, scaledMinBrake) * _collisionSlowFactor;
                }
                else
                {
                    float rawTarget = Mathf.Min(scaledMax, (baseCruiseSpeed + _boostSpeed) * scale);
                    TargetSpeed = rawTarget * _collisionSlowFactor;
                }
            }
            else
            {
                _boostSpeed = 0f;
                TargetSpeed = 0f;
            }

            float decelRate = IsBraking ? scaledBrakeDecel : scaledDecel;
            float rate = TargetSpeed >= ForwardSpeed ? scaledAccel : decelRate;
            float nextForwardSpeed = Mathf.MoveTowards(ForwardSpeed, TargetSpeed, rate * dt);

            Vector3 lateralVelocity = Vector3.Project(velocity, transform.right);
            float lateralKeep = Mathf.Exp(-lateralKeelGrip * dt);
            Vector3 dampedLateral = lateralVelocity * lateralKeep;

            Vector3 newVelocity = transform.forward * nextForwardSpeed + dampedLateral;
            newVelocity.y = 0f;
            float maxCap = scaledMax * 1.15f;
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
            float maxYawRad = maxCollisionYawDeg * Mathf.Deg2Rad;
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
            if (!showDebugHud) return;

            const float pad = 14f;
            const float width = 260f;
            const float height = 132f;

            GUI.Box(new Rect(pad, pad, width, height), "Om Touk — Boat HUD");

            float y = pad + 26f;
            GUI.Label(new Rect(pad + 10f, y, width - 20f, 20f),
                $"Speed: {ForwardSpeed:F1} / {MaxSpeed:F1} m/s  (Boost +{CurrentBoost:F1})");
            y += 22f;

            string exhaustText = _isExhausted ? " [EXHAUSTED]" : string.Empty;
            GUI.Label(new Rect(pad + 10f, y, width - 20f, 20f),
                $"Stamina: {_currentStamina:F0} / {maxStamina:F0}{exhaustText}");
            y += 20f;

            GUI.Box(new Rect(pad + 10f, y, width - 20f, 10f), GUIContent.none);
            GUI.Box(new Rect(pad + 10f, y, (width - 20f) * NormalizedStamina, 10f), " ");
            y += 16f;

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
