using System;
using UnityEngine;
using UnityEngine.InputSystem;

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

    public class RaceManager : MonoBehaviour
    {
        [Header("Scene Links")]
        public Player_controller playerBoat;
        public BoatFollowCamera followCamera;
        public FinishLine finishLine;
        public RaceCountdownFinishUI raceUi;

        [Header("Race Settings")]
        [Min(1f)] public float countdownDuration = 3f;
        [Min(0.1f)] public float goDisplayDuration = 0.85f;
        public bool autoStartOnPlay = true;

        float _countdownTimer;
        int _lastStep = -1;
        float _goBannerTimer;
        float _finishedRealtime = -10f;
        bool _isResettingBoat;
        int _lastResetFrame = -1;

        public RaceState CurrentState { get; private set; } = RaceState.PreRace;
        public float CountdownRemaining => _countdownTimer;
        public int CurrentCountdownStep => CurrentState == RaceState.Countdown
            ? Mathf.Clamp(Mathf.CeilToInt(_countdownTimer), 1, Mathf.CeilToInt(countdownDuration))
            : 0;
        public bool IsShowingGoBanner => CurrentState == RaceState.Racing && _goBannerTimer > 0f;
        public float ElapsedTime { get; private set; }
        public float CompletionTime { get; private set; }
        public float BestTime { get; private set; }
        public int AttemptNumber { get; private set; } = 1;

        public event Action<RaceState> OnStateChanged;
        public event Action<int, bool> OnCountdownChanged;
        public event Action<float, float, bool> OnRaceFinished;
        public event Action OnRaceReset;

        void Awake()
        {
            FindMissingLinks();
            if (playerBoat != null)
            {
                playerBoat.OnBoatReset -= OnExternalBoatReset;
                playerBoat.OnBoatReset += OnExternalBoatReset;
            }
        }

        void OnDestroy()
        {
            if (playerBoat != null)
            {
                playerBoat.OnBoatReset -= OnExternalBoatReset;
            }
        }

        void Start()
        {
            if (autoStartOnPlay)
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
            CheckRestartKeys();
            UpdateRaceStep(Time.deltaTime);
        }

        // Starts the 3-2-1 countdown, hides the finish screen, and locks boat controls so the player cannot move early.
        public void StartRace()
        {
            FindMissingLinks();
            ResetBoatAndFinishGate();

            ElapsedTime = 0f;
            CompletionTime = 0f;
            _goBannerTimer = 0f;
            _countdownTimer = countdownDuration;
            _lastStep = Mathf.Max(1, Mathf.CeilToInt(countdownDuration));

            SetState(RaceState.Countdown);
            raceUi?.HideFinishPanel();
            RefreshUi();
            OnCountdownChanged?.Invoke(_lastStep, false);
        }

        // Counts down from 3 to 1, switches state to Racing when it hits 0 (unlocking controls), and then tracks the real race clock.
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

                RefreshUi();
            }
        }

        // Stops the race timer when the boat crosses the finish line, saves the actual finish time, locks steering/paddling, and opens the Finish Panel.
        public void CompleteRace()
        {
            if (CurrentState != RaceState.Racing) return;

            CompletionTime = ElapsedTime;
            _goBannerTimer = 0f;
            _finishedRealtime = Time.unscaledTime;

            bool isNewBest = BestTime <= 0f || CompletionTime < BestTime;
            if (isNewBest)
            {
                BestTime = CompletionTime;
            }

            if (playerBoat != null)
            {
                playerBoat.SetControlEnabled(false);
            }

            SetState(RaceState.Finished);
            RefreshUi();
            raceUi?.ShowFinishPanel(CompletionTime, BestTime, isNewBest, AttemptNumber);
            OnRaceFinished?.Invoke(CompletionTime, BestTime, isNewBest);
        }

        // Resets the whole race for a replay: sends the boat back to start, clears stamina/velocity, resets the timer, re-arms the finish trigger, and restarts the countdown.
        public void RestartRace()
        {
            if (_lastResetFrame == Time.frameCount && CurrentState == RaceState.Countdown && ElapsedTime <= 0f)
            {
                return;
            }

            _lastResetFrame = Time.frameCount;
            AttemptNumber++;
            StartRace();
            OnRaceReset?.Invoke();
        }

        // Turns raw seconds into a clean "MM:SS.ff" clock string (example: 00:12.35) for the HUD and Finish Panel.
        public static string FormatRaceTime(float seconds)
        {
            float safe = Mathf.Max(0f, seconds);
            int totalHundredths = Mathf.FloorToInt(safe * 100f + 0.0001f);
            int minutes = totalHundredths / 6000;
            int secs = (totalHundredths / 100) % 60;
            int hundredths = totalHundredths % 100;
            return $"{minutes:00}:{secs:00}.{hundredths:00}";
        }

        void SetupReadyState()
        {
            ResetBoatAndFinishGate();
            ElapsedTime = 0f;
            CompletionTime = 0f;
            _countdownTimer = countdownDuration;
            _lastStep = 0;
            _goBannerTimer = 0f;

            SetState(RaceState.PreRace);
            raceUi?.HideFinishPanel();
            RefreshUi();
        }

        void StartRacing()
        {
            _countdownTimer = 0f;
            _lastStep = 0;
            _goBannerTimer = goDisplayDuration;
            ElapsedTime = 0f;

            SetState(RaceState.Racing);
            if (playerBoat != null)
            {
                playerBoat.SetControlEnabled(true);
            }

            OnCountdownChanged?.Invoke(0, true);
            RefreshUi();
        }

        void ResetBoatAndFinishGate()
        {
            finishLine?.ResetTrigger();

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

            followCamera?.SnapToTarget();
        }

        void CheckRestartKeys()
        {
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

                if (enterPressed || padPressed)
                {
                    RestartRace();
                }
            }
        }

        void OnExternalBoatReset()
        {
            if (_isResettingBoat) return;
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
            raceUi.UpdateInputHints(CurrentState);
        }

        void FindMissingLinks()
        {
            if (playerBoat == null) playerBoat = FindFirstObjectByType<Player_controller>();
            if (followCamera == null) followCamera = FindFirstObjectByType<BoatFollowCamera>();
            if (finishLine == null) finishLine = FindFirstObjectByType<FinishLine>();
            if (raceUi == null) raceUi = FindFirstObjectByType<RaceCountdownFinishUI>();
        }
    }
}
