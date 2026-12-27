using System;
using UnityEngine;
using UnityEngine.InputSystem;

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

        RaceManager _raceManager;
        Player_controller _playerBoat;
        bool _isRunning;
        bool _isWaitingForInput;
        float _postActionTimer;
        int _stepEnteredFrame = -1;
        bool _steerLeftTriggered;
        bool _steerRightTriggered;
        bool _paddleTriggered;

        public PracticeTutorialStep CurrentStep { get; private set; } = PracticeTutorialStep.Inactive;
        public bool IsActive => _isRunning && CurrentStep != PracticeTutorialStep.Inactive && CurrentStep != PracticeTutorialStep.Complete;
        public bool IsWaitingForInput => IsActive && _isWaitingForInput;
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
                        _isWaitingForInput ? "KEY HINT:  A  or  LEFT ARROW" : "Steering left...",
                        _isWaitingForInput),
                    PracticeTutorialStep.SteerRight => new PracticeTutorialView(
                        true, 2, TotalSteps,
                        "STEER RIGHT",
                        "Tap D or Right Arrow to steer right.",
                        _isWaitingForInput ? "KEY HINT:  D  or  RIGHT ARROW" : "Steering right...",
                        _isWaitingForInput),
                    PracticeTutorialStep.RhythmicPaddle => new PracticeTutorialView(
                        true, 3, TotalSteps,
                        "RHYTHMIC PADDLING",
                        "Press Space to paddle in rhythm.",
                        _isWaitingForInput ? "KEY HINT:  SPACE" : "Nice stroke! Watch the rhythm bar.",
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
                _playerBoat.SetAutoCruiseOnly(true);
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
            if (_playerBoat != null) _playerBoat.SetAutoCruiseOnly(false);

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
                    if (_playerBoat != null) _playerBoat.SetAutoCruiseOnly(true);
                    if (AdvanceActiveWindow())
                    {
                        if (_playerBoat != null) _playerBoat.SetAutoCruiseOnly(false);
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
                    ResumeForActiveWindow(steerFollowThroughSeconds, () =>
                        _playerBoat?.InjectTutorialSteer(-1f, injectedSteerDuration));
                }
                return;
            }

            if (AdvanceActiveWindow())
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
                    ResumeForActiveWindow(steerFollowThroughSeconds, () =>
                        _playerBoat?.InjectTutorialSteer(1f, injectedSteerDuration));
                }
                return;
            }

            if (AdvanceActiveWindow())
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
                    ResumeForActiveWindow(paddleFollowThroughSeconds, () =>
                        _playerBoat?.InjectTutorialPaddle());
                }
                return;
            }

            if (AdvanceActiveWindow())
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

            if (freezeGameplay)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
                if (_playerBoat != null)
                {
                    _playerBoat.SetAutoCruiseOnly(false);
                    _playerBoat.SetControlEnabled(false);
                }
            }
            else
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                if (_playerBoat != null)
                {
                    _playerBoat.SetAutoCruiseOnly(false);
                    _playerBoat.SetControlEnabled(true);
                }
            }

            OnStepChanged?.Invoke(CurrentStep);
        }

        void ResumeForActiveWindow(float durationSeconds, Action applyTriggerInput)
        {
            _isWaitingForInput = false;
            _postActionTimer = Mathf.Max(0.1f, durationSeconds);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (_playerBoat != null)
            {
                _playerBoat.SetControlEnabled(true);
            }
            applyTriggerInput?.Invoke();
        }

        bool AdvanceActiveWindow()
        {
            if (_postActionTimer <= 0f) return true;
            _postActionTimer -= Time.deltaTime;
            return _postActionTimer <= 0f;
        }

        static bool WasSteerLeftPressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame);
        }

        static bool WasSteerRightPressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame);
        }

        static bool WasPaddlePressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && kb.spaceKey.wasPressedThisFrame;
        }
    }
}
