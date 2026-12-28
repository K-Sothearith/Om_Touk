using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

namespace OmTouk.Gameplay
{
    public enum PracticeTutorialStep
    {
        Inactive = 0,
        IntroCruise = -1,
        SteerLeft = 1,
        SteerRight = 2,
        RhythmicPaddle = 3,
        AvoidObstacle = 4,
        ReachFinish = 5,
        Complete = 6
    }

    public readonly struct PracticeTutorialView
    {
        public readonly bool IsVisible;
        public readonly int StepNumber;
        public readonly int TotalSteps;
        public readonly string ProgressLabel;
        public readonly string Title;
        public readonly string Instruction;
        public readonly string InputHint;
        public readonly bool IsFrozenPrompt;

        public PracticeTutorialView(
            bool isVisible,
            int stepNumber,
            int totalSteps,
            string title,
            string instruction,
            string inputHint,
            bool isFrozenPrompt)
        {
            IsVisible = isVisible;
            StepNumber = stepNumber;
            TotalSteps = totalSteps;
            ProgressLabel = stepNumber > 0 ? $"STEP {stepNumber}/{totalSteps}" : string.Empty;
            Title = title ?? string.Empty;
            Instruction = instruction ?? string.Empty;
            InputHint = inputHint ?? string.Empty;
            IsFrozenPrompt = isFrozenPrompt;
        }
    }

    [DisallowMultipleComponent]
    public class PracticeTutorialController : MonoBehaviour
    {
        public const int TotalSteps = 5;

        [Header("Tutorial Timing")]
        [SerializeField, Min(0.5f)] float introCruiseSeconds = 2f;
        [SerializeField, Min(0.5f)] float steerFollowThroughSeconds = 1.5f;
        [SerializeField, Min(0.5f)] float paddleFollowThroughSeconds = 1.6f;
        [SerializeField, Min(0.15f)] float injectedSteerDuration = 0.45f;

        const float GuidedCruiseScale = 0.45f;
        const float CenterToleranceMeters = 1.5f;
        const float HeadingToleranceDegrees = 8f;

        RaceManager _raceManager;
        Player_controller _playerBoat;
        bool _isRunning;
        bool _isWaitingForInput;
        float _postActionTimer;
        float _steerDemonstrationRemaining;
        bool _isCentered;
        int _stepEnteredFrame = -1;
        bool _steerLeftTriggered;
        bool _steerRightTriggered;
        bool _paddleTriggered;

        public PracticeTutorialStep CurrentStep { get; private set; } = PracticeTutorialStep.Inactive;
        public bool IsActive => _isRunning && CurrentStep != PracticeTutorialStep.Inactive && CurrentStep != PracticeTutorialStep.Complete;
        public bool IsWaitingForInput => IsActive && _isWaitingForInput;
        internal bool IsGuidingDrive => _isRunning && CurrentStep is PracticeTutorialStep.IntroCruise or
            PracticeTutorialStep.SteerLeft or PracticeTutorialStep.SteerRight or PracticeTutorialStep.RhythmicPaddle;
        public bool IsComplete => CurrentStep == PracticeTutorialStep.Complete;
        public bool SteerLeftTriggered => _steerLeftTriggered;
        public bool SteerRightTriggered => _steerRightTriggered;
        public bool PaddleTriggered => _paddleTriggered;

        public event Action<PracticeTutorialStep> OnStepChanged;

        public PracticeTutorialView CurrentView
        {
            get
            {
                if (!IsActive) return default;

                return CurrentStep switch
                {
                    PracticeTutorialStep.SteerLeft => new PracticeTutorialView(
                        true, 1, TotalSteps,
                        "STEER LEFT",
                        "Tap A or Left Arrow to steer left.",
                        SteeringHint("A / LEFT ARROW  |  LEFT STICK", "Turning left..."),
                        _isWaitingForInput),
                    PracticeTutorialStep.SteerRight => new PracticeTutorialView(
                        true, 2, TotalSteps,
                        "STEER RIGHT",
                        "Tap D or Right Arrow to steer right.",
                        SteeringHint("D / RIGHT ARROW  |  LEFT STICK", "Turning right..."),
                        _isWaitingForInput),
                    PracticeTutorialStep.RhythmicPaddle => new PracticeTutorialView(
                        true, 3, TotalSteps,
                        "RHYTHMIC PADDLING",
                        "Press Space to paddle in rhythm.",
                        _isWaitingForInput ? "SPACE  |  GAMEPAD SOUTH" : "Nice stroke! Get ready to take control.",
                        _isWaitingForInput),
                    PracticeTutorialStep.AvoidObstacle => new PracticeTutorialView(
                        true, 4, TotalSteps,
                        "AVOID THE OBSTACLE",
                        "Steer around the obstacle ahead.",
                        "KEY HINT:  A / D  or  LEFT / RIGHT ARROW",
                        false),
                    PracticeTutorialStep.ReachFinish => new PracticeTutorialView(
                        true, 5, TotalSteps,
                        "REACH THE FINISH LINE",
                        "Reach the finish line to complete your practice.",
                        "KEY HINT:  A / D  steer   |   SPACE  paddle",
                        false),
                    _ => default
                };
            }
        }

        string SteeringHint(string prompt, string demonstration)
        {
            if (_isWaitingForInput) return prompt;
            return _steerDemonstrationRemaining > 0f ? demonstration : "Returning to the middle of the river...";
        }

        public void Initialize(RaceManager raceManager, Player_controller playerBoat)
        {
            _raceManager = raceManager;
            _playerBoat = playerBoat;
        }

        public void BeginTutorial()
        {
            if (_raceManager == null) _raceManager = GetComponent<RaceManager>();
            if (_playerBoat == null && _raceManager != null) _playerBoat = _raceManager.playerBoat;

            _isRunning = true;
            _steerLeftTriggered = false;
            _steerRightTriggered = false;
            _paddleTriggered = false;
            _postActionTimer = Mathf.Max(0f, introCruiseSeconds);
            _isWaitingForInput = false;
            _stepEnteredFrame = Time.frameCount;
            CurrentStep = PracticeTutorialStep.IntroCruise;

            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (_playerBoat != null)
            {
                _playerBoat.SetControlEnabled(true);
                _playerBoat.SetTutorialDriving(true);
            }

            OnStepChanged?.Invoke(CurrentStep);
        }

        public void StopAndReset()
        {
            bool wasWaiting = _isWaitingForInput;
            _isRunning = false;
            _isWaitingForInput = false;
            _postActionTimer = 0f;
            _steerLeftTriggered = false;
            _steerRightTriggered = false;
            _paddleTriggered = false;
            _stepEnteredFrame = -1;
            CurrentStep = PracticeTutorialStep.Inactive;
            if (_playerBoat != null) _playerBoat.SetTutorialDriving(false);

            if (wasWaiting)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        public void MarkComplete()
        {
            if (!_isRunning && CurrentStep == PracticeTutorialStep.Complete) return;
            _isRunning = false;
            _isWaitingForInput = false;
            _postActionTimer = 0f;
            CurrentStep = PracticeTutorialStep.Complete;
            if (_playerBoat != null) _playerBoat.SetTutorialDriving(false);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            OnStepChanged?.Invoke(CurrentStep);
        }

        public void ApplyFreezeStateIfNeeded()
        {
            if (_isRunning && _isWaitingForInput)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
                if (_playerBoat != null) _playerBoat.SetControlEnabled(false);
            }
        }

        void OnDisable()
        {
            if (_playerBoat != null) _playerBoat.SetTutorialDriving(false);
            if (_isWaitingForInput)
            {
                _isWaitingForInput = false;
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        void OnDestroy()
        {
            if (_isWaitingForInput)
            {
                _isWaitingForInput = false;
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        void Update()
        {
            if (!_isRunning || _raceManager == null) return;
            if (_raceManager.CurrentState != RaceState.Racing) return;

            switch (CurrentStep)
            {
                case PracticeTutorialStep.IntroCruise:
                    if (AdvanceActiveWindow())
                    {
                        EnterStep(PracticeTutorialStep.SteerLeft, freezeGameplay: true);
                    }
                    break;
                case PracticeTutorialStep.SteerLeft:
                    UpdateSteerLeftStep();
                    break;
                case PracticeTutorialStep.SteerRight:
                    UpdateSteerRightStep();
                    break;
                case PracticeTutorialStep.RhythmicPaddle:
                    UpdateRhythmicPaddleStep();
                    break;
                case PracticeTutorialStep.AvoidObstacle:
                    if (_raceManager.HasPassedPracticeObstacle)
                    {
                        EnterStep(PracticeTutorialStep.ReachFinish, freezeGameplay: false);
                    }
                    break;
                case PracticeTutorialStep.ReachFinish:
                    // Completion is triggered legitimately by FinishLine -> RaceManager.CompleteRace().
                    break;
            }
        }

        void UpdateSteerLeftStep()
        {
            if (_isWaitingForInput)
            {
                if (Time.frameCount <= _stepEnteredFrame) return;
                if (WasSteerLeftPressedThisFrame())
                {
                    _steerLeftTriggered = true;
                    _steerDemonstrationRemaining = injectedSteerDuration;
                    ResumeForActiveWindow(steerFollowThroughSeconds);
                }
                return;
            }

            if (AdvanceActiveWindow() && _isCentered)
            {
                EnterStep(PracticeTutorialStep.SteerRight, freezeGameplay: true);
            }
        }

        void UpdateSteerRightStep()
        {
            if (_isWaitingForInput)
            {
                if (Time.frameCount <= _stepEnteredFrame) return;
                if (WasSteerRightPressedThisFrame())
                {
                    _steerRightTriggered = true;
                    _steerDemonstrationRemaining = injectedSteerDuration;
                    ResumeForActiveWindow(steerFollowThroughSeconds);
                }
                return;
            }

            if (AdvanceActiveWindow() && _isCentered)
            {
                EnterStep(PracticeTutorialStep.RhythmicPaddle, freezeGameplay: true);
            }
        }

        void UpdateRhythmicPaddleStep()
        {
            if (_isWaitingForInput)
            {
                if (Time.frameCount <= _stepEnteredFrame) return;
                if (WasPaddlePressedThisFrame())
                {
                    _paddleTriggered = true;
                    ResumeForActiveWindow(paddleFollowThroughSeconds);
                    _playerBoat?.InjectTutorialPaddle();
                }
                return;
            }

            if (AdvanceActiveWindow() && _isCentered)
            {
                EnterStep(PracticeTutorialStep.AvoidObstacle, freezeGameplay: false);
            }
        }

        void EnterStep(PracticeTutorialStep next, bool freezeGameplay)
        {
            CurrentStep = next;
            _stepEnteredFrame = Time.frameCount;
            _postActionTimer = 0f;
            _isWaitingForInput = freezeGameplay;
            _steerDemonstrationRemaining = 0f;
            _isCentered = false;

            if (freezeGameplay)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
                if (_playerBoat != null)
                {
                    _playerBoat.SetControlEnabled(false);
                }
            }
            else
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                if (_playerBoat != null)
                {
                    _playerBoat.SetTutorialDriving(false);
                    _playerBoat.SetControlEnabled(true);
                }
            }

            OnStepChanged?.Invoke(CurrentStep);
        }

        void ResumeForActiveWindow(float durationSeconds)
        {
            _isWaitingForInput = false;
            _postActionTimer = Mathf.Max(0.1f, durationSeconds);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (_playerBoat != null)
            {
                _playerBoat.SetTutorialDriving(true, GuidedCruiseScale);
                _playerBoat.SetControlEnabled(true);
            }
        }

        bool AdvanceActiveWindow()
        {
            if (_postActionTimer <= 0f) return true;
            _postActionTimer -= Time.deltaTime;
            return _postActionTimer <= 0f;
        }

        void FixedUpdate()
        {
            if (!IsGuidingDrive || _isWaitingForInput || CurrentStep == PracticeTutorialStep.IntroCruise ||
                _raceManager.CurrentState != RaceState.Racing || _playerBoat == null) return;

            if (_steerDemonstrationRemaining > 0f)
            {
                _steerDemonstrationRemaining -= Time.fixedDeltaTime;
                _playerBoat.SetTutorialSteer(CurrentStep == PracticeTutorialStep.SteerLeft ? -1f : 1f);
                return;
            }

            SplineContainer route = _raceManager.riverEnvironment?.riverSpline;
            if (route == null || route.Spline.Count < 2)
            {
                _playerBoat.SetTutorialSteer(0f);
                _isCentered = true;
                return;
            }

            Spline spline = route.Spline;
            Vector3 position = _playerBoat.Body.position;
            Vector3 localPosition = route.transform.InverseTransformPoint(position);
            SplineUtility.GetNearestPoint(spline, (float3)localPosition,
                out var nearest, out float nearestT, 12, 4);
            // Aim downstream on the centerline so the boat returns gradually while keeping forward speed.
            float distance = spline.ConvertIndexUnit(nearestT, PathIndexUnit.Normalized, PathIndexUnit.Distance);
            float lookAhead = Mathf.Clamp(_playerBoat.ForwardSpeed * 1.1f, 8f, 20f);
            float targetT = spline.ConvertIndexUnit(distance + lookAhead, PathIndexUnit.Distance, PathIndexUnit.Normalized);
            Vector3 target = route.EvaluatePosition(targetT);
            Vector3 forward = _playerBoat.Body.rotation * Vector3.forward;
            float headingError = Vector3.SignedAngle(forward, Vector3.ProjectOnPlane(target - position, Vector3.up), Vector3.up);
            _playerBoat.SetTutorialSteer((headingError - 0.18f * _playerBoat.CurrentYawRateDeg) / 35f);

            Vector3 offset = position - route.transform.TransformPoint((Vector3)nearest);
            Vector3 tangent = Vector3.ProjectOnPlane(route.EvaluateTangent(nearestT), Vector3.up);
            _isCentered = Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude <= CenterToleranceMeters * CenterToleranceMeters &&
                Vector3.Angle(forward, tangent) <= HeadingToleranceDegrees &&
                Mathf.Abs(_playerBoat.CurrentYawRateDeg) <= 10f;
        }

        static bool WasSteerLeftPressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            return (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) ||
                Gamepad.current?.leftStick.left.wasPressedThisFrame == true;
        }

        static bool WasSteerRightPressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            return (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) ||
                Gamepad.current?.leftStick.right.wasPressedThisFrame == true;
        }

        static bool WasPaddlePressedThisFrame()
        {
            return Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
        }
    }
}
