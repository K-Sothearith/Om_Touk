using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace OmTouk.Gameplay
{
    public class RaceCountdownFinishUI : MonoBehaviour
    {
        static readonly Color PanelBg = new Color(0.08f, 0.11f, 0.15f, 0.92f);
        static readonly Color InnerCardBg = new Color(0.11f, 0.16f, 0.22f, 0.96f);
        static readonly Color ScrimBg = new Color(0.03f, 0.05f, 0.08f, 0.72f);
        static readonly Color GoldColor = new Color(0.94f, 0.75f, 0.27f, 1f);
        static readonly Color GoGreenColor = new Color(0.29f, 0.85f, 0.54f, 1f);
        static readonly Color CyanAccent = new Color(0.32f, 0.78f, 0.94f, 1f);
        static readonly Color MissRedColor = new Color(0.92f, 0.36f, 0.32f, 1f);
        static readonly Color RedRibbonColor = new Color(0.75f, 0.22f, 0.20f, 1f);
        static readonly Color KeycapBg = new Color(0.19f, 0.25f, 0.32f, 1f);
        static readonly Color KeycapBorder = new Color(0.94f, 0.75f, 0.27f, 0.65f);
        static readonly Color ButtonBorder = new Color(0.55f, 0.39f, 0.10f, 1f);
        static readonly Color ButtonBorderFocused = new Color(1.00f, 0.89f, 0.52f, 1f);
        static readonly Color MainMenuScrimBg = new Color(0.03f, 0.05f, 0.08f, 0.44f);
        static readonly Color TutorialScrimBg = new Color(0.03f, 0.05f, 0.08f, 0.78f);
        static readonly Color QuitButtonBg = new Color(0.24f, 0.14f, 0.16f, 0.96f);
        static readonly Color BarTrackColor = new Color(0.05f, 0.08f, 0.12f, 0.95f);
        static readonly Color TextWhite = new Color(0.97f, 0.97f, 0.95f, 1f);
        static readonly Color TextGray = new Color(0.74f, 0.80f, 0.85f, 1f);

        [Header("Links & Sprites")]
        public RaceManager raceManager;
        public Player_controller playerBoat;
        public CoinManager coinManager;
        public Sprite panelFillSprite;
        public Sprite panelBorderSprite;
        public Sprite coinIconSprite;

        [Header("Countdown Elements")]
        public GameObject countdownRoot;
        public RectTransform countdownBadgeRect;
        public Image countdownBorderImage;
        public Text countdownNumberText;
        public Text countdownHintText;

        [Header("Timer & Progress Elements")]
        public GameObject timerPanelRoot;
        public Text timerTitleText;
        public Text timerClockText;
        public Text timerBestText;
        public GameObject progressPanelRoot;
        public Text progressPercentText;
        public Text progressDistanceText;
        public Image progressFillImage;

        [Header("Live Standings")]
        public GameObject standingsPanelRoot;
        public Text[] standingsRowTexts;

        [Header("Boat Telemetry & Rhythm Elements")]
        public GameObject telemetryPanelRoot;
        public Text speedValueText;
        public Text speedMaxText;
        public Image speedFillImage;
        public RectTransform beatTrackRect;
        public RectTransform beatMarkerRect;
        public Text rhythmFeedbackText;

        [Header("Coin Counter Elements")]
        public GameObject coinPanelRoot;
        public Image coinIconImage;
        public RectTransform coinIconRect;
        public Text coinCountText;

        [Header("Bottom Input Hints")]
        public GameObject inputHintsRoot;
        public Transform inputHintsRow;

        [Header("Main Menu Elements")]
        public GameObject mainMenuPanelRoot;
        public RectTransform mainMenuCardRect;
        public Button playButton;
        public Button howToPlayButton;
        public Button quitButton;

        [Header("How To Play Elements")]
        public GameObject howToPlayPanelRoot;
        public RectTransform howToPlayCardRect;
        public Text howToPlayObjectiveText;
        public Button howToPlayBackButton;
        public Button howToPlayPlayButton;

        [Header("Pause Panel Elements")]
        public GameObject pausePanelRoot;
        public RectTransform pauseCardRect;
        public Text pauseStatusText;
        public Button resumeButton;
        public Button pauseRestartButton;
        public Button pauseHowToPlayButton;
        public Button pauseMainMenuButton;

        [Header("Finish Panel Elements")]
        public GameObject finishPanelRoot;
        public RectTransform finishCardRect;
        public Text finishBannerText;
        public Text finishTitleText;
        public Text finishRecordText;
        public Text finishTimeLabelText;
        public Text finishTimeValueText;
        public Text finishBestValueText;
        public Text finishAttemptText;
        public Button restartButton;
        public Text restartButtonText;
        public Button finishMainMenuButton;

        [System.Serializable]
        struct FinishResultRow
        {
            public Text place;
            public Text racerName;
            public Text time;
        }

        [SerializeField] FinishResultRow[] finishResultRows;
        [SerializeField] Text finishCoinsText;

        [Header("Main Menu Glassmorphism")]
        [Range(0f, 1f)] public float menuGlassBlurRadius = 0.72f;
        [Range(0f, 1f)] public float menuGlassTintAlpha = 0.24f;

        static Font s_DefaultFont;
        static Sprite s_FallbackFill;
        static Sprite s_FallbackBorder;
        static Sprite s_FallbackCoinIcon;
        static Sprite s_GlassVeilSprite;

        Volume _menuBlurVolume;
        VolumeProfile _menuBlurProfile;
        DepthOfField _menuBlurDof;

        int _lastAnimatedStep = -99;
        RaceState _lastHintState = (RaceState)(-1);
        float _popTimer;
        float _coinPopTimer;
        int _lastCoinCount = -1;
        float _gradeTimer;
        PaddleGrade _recentGrade = PaddleGrade.None;
        int _recentCombo;
        bool _isBuildingUi;
        bool _howToPlayFromPause;
        int _howToPlayOpenedFrame = -1;
        string _activeHintSummary = string.Empty;
        GameObject _lastHighlightedButton;
        readonly List<Button> _managedButtons = new List<Button>(12);

        public string CountdownDisplayText => countdownNumberText != null ? countdownNumberText.text : string.Empty;
        public string CountdownSubtitle => countdownHintText != null ? countdownHintText.text : string.Empty;
        public string TimerDisplayText => timerClockText != null ? timerClockText.text : string.Empty;
        public string ProgressDisplayText => progressPercentText != null ? progressPercentText.text : string.Empty;
        public string SpeedDisplayText => speedValueText != null ? speedValueText.text : string.Empty;
        public string CoinDisplayText => coinCountText != null ? coinCountText.text : string.Empty;
        public bool IsCoinPanelVisible => coinPanelRoot != null && coinPanelRoot.activeSelf;
        public string FinishCompletionTimeText => finishTimeValueText != null ? finishTimeValueText.text : string.Empty;
        public string FinishBestTimeText => finishBestValueText != null ? finishBestValueText.text : string.Empty;
        public string ActiveInputHintsText => _activeHintSummary;
        public bool IsMainMenuVisible => mainMenuPanelRoot != null && mainMenuPanelRoot.activeSelf;
        public bool IsHowToPlayVisible => howToPlayPanelRoot != null && howToPlayPanelRoot.activeSelf;
        public bool IsCountdownVisible => countdownRoot != null && countdownRoot.activeSelf;
        public bool IsPausePanelVisible => pausePanelRoot != null && pausePanelRoot.activeSelf;
        public bool IsFinishPanelVisible => finishPanelRoot != null && finishPanelRoot.activeSelf;
        public bool IsGameplayHudVisible =>
            (telemetryPanelRoot != null && telemetryPanelRoot.activeSelf)
            || (timerPanelRoot != null && timerPanelRoot.activeSelf)
            || (progressPanelRoot != null && progressPanelRoot.activeSelf);
        public Button PlayButton => playButton;
        public Button HowToPlayButton => howToPlayButton;
        public Button QuitButton => quitButton;
        public Button HowToPlayBackButton => howToPlayBackButton;
        public Button HowToPlayPlayButton => howToPlayPlayButton;
        public Button RestartButton => restartButton;
        public Button ResumeButton => resumeButton;
        public Button PauseHowToPlayButton => pauseHowToPlayButton;
        public Button PauseMainMenuButton => pauseMainMenuButton;
        public Button FinishMainMenuButton => finishMainMenuButton;

        void Awake()
        {
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            if (playerBoat == null) playerBoat = raceManager != null && raceManager.playerBoat != null
                ? raceManager.playerBoat
                : Player_controller.FindPlayerBoat();
            if (coinManager == null) coinManager = FindFirstObjectByType<CoinManager>();

            BuildUiIfNeeded();
            HookButtons();
        }

        void OnEnable()
        {
            SubscribeBoatEvents();
            SubscribeCoinEvents();
        }

        void OnDisable()
        {
            UnsubscribeBoatEvents();
            UnsubscribeCoinEvents();
            SetMenuGlassBlurActive(false);
        }

        void OnDestroy()
        {
            if (_menuBlurProfile != null)
            {
                if (Application.isPlaying) Destroy(_menuBlurProfile);
                else DestroyImmediate(_menuBlurProfile);
            }
        }

        void Update()
        {
            if (_popTimer > 0f && countdownBadgeRect != null)
            {
                _popTimer = Mathf.Max(0f, _popTimer - Time.unscaledDeltaTime);
                float t = _popTimer / 0.25f;
                countdownBadgeRect.localScale = Vector3.one * (1f + 0.22f * t * t);
            }
            else if (countdownBadgeRect != null)
            {
                countdownBadgeRect.localScale = Vector3.one;
            }

            if (_coinPopTimer > 0f && coinIconRect != null)
            {
                _coinPopTimer = Mathf.Max(0f, _coinPopTimer - Time.unscaledDeltaTime);
                float t = _coinPopTimer / 0.22f;
                coinIconRect.localScale = Vector3.one * (1f + 0.28f * t * t);
            }
            else if (coinIconRect != null)
            {
                coinIconRect.localScale = Vector3.one;
            }

            if (_gradeTimer > 0f)
            {
                _gradeTimer = Mathf.Max(0f, _gradeTimer - Time.unscaledDeltaTime);
            }

            HandleOverlayNavigationAndCancel();
            UpdateButtonFocusBorders();

            if (!IsMainMenuVisible)
            {
                UpdateBoatTelemetry();
            }
        }

        public void UpdateCountdownDisplay(RaceState state, int step, bool showGo)
        {
            BuildUiIfNeeded();
            if (countdownRoot == null) return;

            if (state == RaceState.Countdown && step > 0)
            {
                countdownRoot.SetActive(true);
                if (_lastAnimatedStep != step)
                {
                    _lastAnimatedStep = step;
                    _popTimer = 0.25f;
                }

                countdownNumberText.text = step.ToString();
                countdownNumberText.color = GoldColor;

                if (step == 3) countdownHintText.text = "GET READY";
                else if (step == 2) countdownHintText.text = "PADDLES UP";
                else countdownHintText.text = "STEADY...";

                if (countdownBorderImage != null) countdownBorderImage.color = GoldColor;
            }
            else if (state == RaceState.Racing && showGo)
            {
                countdownRoot.SetActive(true);
                if (_lastAnimatedStep != 0)
                {
                    _lastAnimatedStep = 0;
                    _popTimer = 0.28f;
                }

                countdownNumberText.text = "GO!";
                countdownNumberText.color = GoGreenColor;
                countdownHintText.text = "PADDLE NOW!";
                if (countdownBorderImage != null) countdownBorderImage.color = GoGreenColor;
            }
            else
            {
                _lastAnimatedStep = -99;
                countdownRoot.SetActive(false);
            }
        }

        public void UpdateTimerDisplay(RaceState state, float seconds, float bestSeconds)
        {
            BuildUiIfNeeded();

            if (timerTitleText != null)
            {
                if (state == RaceState.Countdown) timerTitleText.text = "COUNTDOWN";
                else if (state == RaceState.Racing) timerTitleText.text = "RACE TIME";
                else if (state == RaceState.Paused) timerTitleText.text = "PAUSED";
                else if (state == RaceState.Finished) timerTitleText.text = "FINAL TIME";
                else timerTitleText.text = "READY";
            }

            if (timerClockText != null)
            {
                timerClockText.text = RaceManager.FormatRaceTime(seconds);
                timerClockText.color = state == RaceState.Finished ? GoGreenColor : TextWhite;
            }

            if (timerBestText != null)
            {
                timerBestText.text = bestSeconds > 0f
                    ? "BEST  " + RaceManager.FormatRaceTime(bestSeconds)
                    : "BEST  --:--.--";
            }
        }

        public void UpdateProgressDisplay(float progress, float coveredMeters, float totalMeters)
        {
            BuildUiIfNeeded();

            float clamped = Mathf.Clamp01(progress);
            float safeTotal = Mathf.Max(1f, totalMeters);
            float safeCovered = Mathf.Clamp(coveredMeters, 0f, safeTotal);

            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = clamped;
            }

            if (progressPercentText != null)
            {
                progressPercentText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
            }

            if (progressDistanceText != null)
            {
                progressDistanceText.text = $"{safeCovered:N0} / {safeTotal:N0} m";
            }
        }

        public void UpdateCoinDisplay(int collected, int total)
        {
            BuildUiIfNeeded();

            int safeCollected = Mathf.Max(0, collected);
            if (coinCountText != null)
            {
                coinCountText.text = safeCollected.ToString("00");
            }

            if (_lastCoinCount >= 0 && safeCollected > _lastCoinCount)
            {
                _coinPopTimer = 0.22f;
            }

            _lastCoinCount = safeCollected;
        }

        public void UpdateStandingsDisplay(RaceState state, IReadOnlyList<RacerProgress> standings, float totalMeters)
        {
            if (standingsPanelRoot == null || standingsRowTexts == null) return;

            bool visible = state == RaceState.Racing || state == RaceState.Paused;
            standingsPanelRoot.SetActive(visible && standings != null);
            if (!visible || standings == null) return;

            float safeTotal = Mathf.Max(1f, totalMeters);
            for (int i = 0; i < standingsRowTexts.Length; i++)
            {
                Text row = standingsRowTexts[i];
                if (row == null) continue;
                if (i >= standings.Count)
                {
                    row.gameObject.SetActive(false);
                    continue;
                }

                RacerProgress racer = standings[i];
                string boatName = GetRacerDisplayName(racer);
                string progress = racer.HasFinished
                    ? "FINISHED"
                    : $"{Mathf.RoundToInt(Mathf.Clamp01(racer.DistanceCoveredMeters / safeTotal) * 100f)}%";
                int place = racer.HasFinished ? racer.FinishPosition : i + 1;
                row.text = $"{FormatPlacement(place)}    {boatName}    {progress}";
                row.color = racer.Boat == playerBoat ? GoldColor : racer.HasFinished ? GoGreenColor : TextWhite;
                row.gameObject.SetActive(true);
            }
        }

        string GetRacerDisplayName(RacerProgress racer) =>
            racer.Boat == playerBoat ? "YOU" : $"BOAT {racer.RacerId}";

        static string FormatPlacement(int place)
        {
            if (place % 100 >= 11 && place % 100 <= 13) return place + "TH";
            return place + (place % 10 == 1 ? "ST" : place % 10 == 2 ? "ND" : place % 10 == 3 ? "RD" : "TH");
        }

        public void UpdateBoatTelemetry()
        {
            if (playerBoat == null)
            {
                playerBoat = raceManager != null && raceManager.playerBoat != null
                    ? raceManager.playerBoat
                    : Player_controller.FindPlayerBoat();
                SubscribeBoatEvents();
            }

            if (playerBoat == null) return;

            BoatHudData hud = playerBoat.HudData;

            if (speedValueText != null)
            {
                speedValueText.text = $"{Mathf.Max(0f, hud.ForwardSpeed):F1} m/s";
            }

            if (speedMaxText != null)
            {
                speedMaxText.text = $"MAX {hud.MaxSpeed:F1} m/s";
            }

            if (speedFillImage != null)
            {
                speedFillImage.fillAmount = Mathf.Clamp01(hud.NormalizedSpeed);
            }

            if (beatMarkerRect != null && beatTrackRect != null)
            {
                float halfW = beatTrackRect.rect.width * 0.5f;
                if (halfW <= 1f) halfW = 112f;
                // Map beat phase [0..1) so 0/1 (on-beat) aligns with the center target marker.
                float centered = hud.BeatPhase <= 0.5f ? hud.BeatPhase : hud.BeatPhase - 1f;
                float x = Mathf.Clamp(centered * 2f, -1f, 1f) * (halfW - 8f);
                beatMarkerRect.anchoredPosition = new Vector2(x, 0f);
            }

            if (rhythmFeedbackText != null)
            {
                if (_gradeTimer > 0f && _recentGrade != PaddleGrade.None)
                {
                    if (_recentGrade == PaddleGrade.Perfect)
                    {
                        rhythmFeedbackText.text = $"PERFECT  x{_recentCombo}";
                        rhythmFeedbackText.color = GoGreenColor;
                    }
                    else if (_recentGrade == PaddleGrade.Good)
                    {
                        rhythmFeedbackText.text = $"GOOD  x{_recentCombo}";
                        rhythmFeedbackText.color = GoldColor;
                    }
                    else
                    {
                        rhythmFeedbackText.text = "MISS";
                        rhythmFeedbackText.color = MissRedColor;
                    }
                }
                else
                {
                    rhythmFeedbackText.text = hud.ControlEnabled
                        ? "PRESS SPACE ON BEAT"
                        : "WAIT FOR GO";
                    rhythmFeedbackText.color = TextGray;
                }
            }
        }

        public void UpdateInputHints(RaceState state)
        {
            BuildUiIfNeeded();
            ApplyInputHints(state);
        }

        void ApplyInputHints(RaceState state)
        {
            if (inputHintsRow == null) return;
            if (_lastHintState == state && inputHintsRow.childCount > 0) return;

            _lastHintState = state;
            ClearChildren(inputHintsRow);
            var parts = new List<string>();

            if (state == RaceState.Paused)
            {
                AddSingleHint(inputHintsRow, "ESC", "Resume", parts);
                AddSingleHint(inputHintsRow, "R", "Restart", parts);
            }
            else if (state == RaceState.Finished)
            {
                AddSingleHint(inputHintsRow, "R / ENTER", "Restart", parts);
            }
            else
            {
                AddSteerHint(inputHintsRow, parts);
                AddSingleHint(inputHintsRow, "SPACE", "Paddle", parts);
                AddSingleHint(inputHintsRow, "ESC", "Pause", parts);
                AddSingleHint(inputHintsRow, "R", "Restart", parts);
            }

            _activeHintSummary = string.Join("  |  ", parts);
            RefreshLayout(inputHintsRoot.GetComponent<RectTransform>());
        }

        public void SetGameplayHudVisible(bool visible)
        {
            BuildUiIfNeeded();

            if (telemetryPanelRoot != null) telemetryPanelRoot.SetActive(visible);
            if (coinPanelRoot != null) coinPanelRoot.SetActive(visible);
            if (timerPanelRoot != null) timerPanelRoot.SetActive(visible);
            else if (timerClockText != null && timerClockText.transform.parent != null)
                timerClockText.transform.parent.gameObject.SetActive(visible);
            if (progressPanelRoot != null) progressPanelRoot.SetActive(visible);

            if (!visible && countdownRoot != null)
            {
                countdownRoot.SetActive(false);
            }

            if (inputHintsRoot != null)
            {
                inputHintsRoot.SetActive(visible && !IsFinishPanelVisible);
            }
        }

        public void HideAllOverlays()
        {
            HideMainMenuPanel();
            HideHowToPlayPanel();
            HidePausePanel();
            HideFinishPanel();
            ClearEventSystemSelection();
        }

        public void ShowMainMenuPanel()
        {
            BuildUiIfNeeded();
            if (mainMenuPanelRoot == null) return;

            _howToPlayFromPause = false;
            if (howToPlayPanelRoot != null) howToPlayPanelRoot.SetActive(false);
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            if (finishPanelRoot != null) finishPanelRoot.SetActive(false);
            SetGameplayHudVisible(false);

            mainMenuPanelRoot.SetActive(true);
            SetMenuGlassBlurActive(true);
            RefreshLayout(mainMenuCardRect);
            SelectButton(playButton);
        }

        public void HideMainMenuPanel()
        {
            if (mainMenuPanelRoot != null) mainMenuPanelRoot.SetActive(false);
            SetMenuGlassBlurActive(IsPausePanelVisible || IsFinishPanelVisible);
        }

        public void ShowHowToPlayPanel(bool openedFromPause)
        {
            BuildUiIfNeeded();
            if (howToPlayPanelRoot == null) return;

            _howToPlayFromPause = openedFromPause;
            _howToPlayOpenedFrame = Time.frameCount;

            if (mainMenuPanelRoot != null) mainMenuPanelRoot.SetActive(false);
            SetMenuGlassBlurActive(false);
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            if (finishPanelRoot != null) finishPanelRoot.SetActive(false);

            if (howToPlayPlayButton != null)
            {
                howToPlayPlayButton.gameObject.SetActive(!openedFromPause);
            }

            PositionHowToPlayButtons(!openedFromPause);
            ConfigureHowToPlayNavigation(!openedFromPause);

            howToPlayPanelRoot.SetActive(true);
            RefreshLayout(howToPlayCardRect);
            SelectButton(howToPlayBackButton);
        }

        public void HideHowToPlayPanel()
        {
            if (howToPlayPanelRoot != null) howToPlayPanelRoot.SetActive(false);
        }

        public void CloseHowToPlayToPrevious()
        {
            if (!IsHowToPlayVisible) return;

            HideHowToPlayPanel();
            if (_howToPlayFromPause)
            {
                if (pausePanelRoot != null)
                {
                    pausePanelRoot.SetActive(true);
                    SetMenuGlassBlurActive(true);
                    RefreshLayout(pauseCardRect);
                }
                SelectButton(pauseHowToPlayButton != null ? pauseHowToPlayButton : resumeButton);
            }
            else
            {
                if (mainMenuPanelRoot != null)
                {
                    mainMenuPanelRoot.SetActive(true);
                    SetMenuGlassBlurActive(true);
                    RefreshLayout(mainMenuCardRect);
                }
                SelectButton(howToPlayButton != null ? howToPlayButton : playButton);
            }
        }

        public void ShowPausePanel()
        {
            float elapsed = raceManager != null ? raceManager.ElapsedTime : 0f;
            float progress = raceManager != null ? raceManager.RaceProgress : 0f;
            ShowPausePanel(elapsed, progress);
        }

        public void ShowPausePanel(float elapsedSeconds, float progress)
        {
            BuildUiIfNeeded();
            if (pausePanelRoot == null) return;

            if (mainMenuPanelRoot != null) mainMenuPanelRoot.SetActive(false);
            if (howToPlayPanelRoot != null) howToPlayPanelRoot.SetActive(false);
            if (finishPanelRoot != null) finishPanelRoot.SetActive(false);

            if (pauseStatusText != null)
            {
                int pct = Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f);
                pauseStatusText.text = $"TIME  {RaceManager.FormatRaceTime(elapsedSeconds)}  |  {pct}% COURSE";
            }

            pausePanelRoot.SetActive(true);
            SetMenuGlassBlurActive(true);
            RefreshLayout(pauseCardRect);
            SelectButton(resumeButton);
        }

        public void HidePausePanel()
        {
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            SetMenuGlassBlurActive(IsMainMenuVisible || IsFinishPanelVisible);
        }

        public void ShowFinishPanel(float completionSeconds, float bestSeconds, bool isNewBest, int attemptNumber)
        {
            BuildUiIfNeeded();
            if (finishPanelRoot == null) return;

            if (mainMenuPanelRoot != null) mainMenuPanelRoot.SetActive(false);
            if (howToPlayPanelRoot != null) howToPlayPanelRoot.SetActive(false);
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            SetMenuGlassBlurActive(false);

            string actualText = RaceManager.FormatRaceTime(completionSeconds);
            string bestText = bestSeconds > 0f ? RaceManager.FormatRaceTime(bestSeconds) : actualText;

            if (finishBannerText != null) finishBannerText.text = "RACE COMPLETE";
            finishTitleText.text = "FINISH!";
            finishTimeLabelText.text = "COMPLETION TIME";
            finishTimeValueText.text = actualText;
            finishBestValueText.text = bestText;
            finishAttemptText.text = "#" + Mathf.Max(1, attemptNumber);
            restartButtonText.text = "RESTART RACE";
            UpdateFinishResults(raceManager?.GetStandings());

            if (finishRecordText != null)
            {
                finishRecordText.gameObject.SetActive(isNewBest);
                finishRecordText.text = attemptNumber <= 1 ? "FIRST TIME" : "NEW BEST!";
            }

            if (inputHintsRoot != null) inputHintsRoot.SetActive(false);

            finishPanelRoot.SetActive(true);
            SetMenuGlassBlurActive(true);
            RefreshLayout(finishCardRect);
            SelectButton(restartButton);
        }

        void UpdateFinishResults(IReadOnlyList<RacerProgress> standings)
        {
            if (finishResultRows == null || finishResultRows.Length == 0)
            {
                foreach (Button button in new[] { restartButton, finishMainMenuButton })
                {
                    var rect = (RectTransform)button.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.140f);
                }
                CreateFinishResults(finishCardRect);
            }

            for (int i = 0; i < finishResultRows.Length; i++)
            {
                FinishResultRow row = finishResultRows[i];
                RacerProgress racer = standings != null && i < standings.Count ? standings[i] : null;
                row.place.transform.parent.gameObject.SetActive(racer != null);
                if (racer == null) continue;

                row.place.text = racer.HasFinished ? FormatPlacement(racer.FinishPosition) : "—";
                row.racerName.text = GetRacerDisplayName(racer);
                row.time.text = racer.HasFinished ? RaceManager.FormatRaceTime(racer.FinishTime) : "UNFINISHED";
                Color color = racer.Boat == playerBoat ? GoldColor : racer.HasFinished ? TextWhite : TextGray;
                row.place.color = row.racerName.color = row.time.color = color;
            }

            finishCoinsText.gameObject.SetActive(coinManager != null);
            if (coinManager != null)
                finishCoinsText.text = $"COINS  {coinManager.CoinsCollected} / {coinManager.TotalCoins}";
        }

        public void HideFinishPanel()
        {
            if (finishPanelRoot != null) finishPanelRoot.SetActive(false);
            SetMenuGlassBlurActive(IsMainMenuVisible || IsPausePanelVisible);
            if (inputHintsRoot != null && !IsMainMenuVisible) inputHintsRoot.SetActive(true);
        }

        public void OnPlayButtonClicked()
        {
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            raceManager?.StartRace();
        }

        public void OnHowToPlayButtonClicked()
        {
            ShowHowToPlayPanel(openedFromPause: false);
        }

        public void OnPauseHowToPlayButtonClicked()
        {
            ShowHowToPlayPanel(openedFromPause: true);
        }

        public void OnHowToPlayBackButtonClicked()
        {
            CloseHowToPlayToPrevious();
        }

        public void OnMainMenuButtonClicked()
        {
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            raceManager?.ReturnToMainMenu();
        }

        public void OnQuitButtonClicked()
        {
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            if (raceManager != null)
            {
                raceManager.QuitGame();
                return;
            }

            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OnResumeButtonClicked()
        {
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            raceManager?.ResumeRace();
        }

        public void OnRestartButtonClicked()
        {
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            raceManager?.RestartRace();
        }

        public void BuildUiIfNeeded()
        {
            if (_isBuildingUi) return;

            bool hasStaleFinishHints = finishPanelRoot != null
                && finishPanelRoot.transform.Find("FinishCard/FinishInputHintsStrip") != null;

            bool hasLegacyMenuCard = mainMenuPanelRoot != null
                && mainMenuPanelRoot.transform.Find("MainMenuCard") != null;

            bool hasLegacyPauseCard = pausePanelRoot != null
                && pausePanelRoot.transform.Find("PauseCard") != null;

            bool hasLegacyFinishCard = finishPanelRoot != null
                && finishPanelRoot.transform.Find("FinishCard") != null;

            if (!hasStaleFinishHints
                && !hasLegacyMenuCard
                && !hasLegacyPauseCard
                && !hasLegacyFinishCard
                && mainMenuPanelRoot != null
                && howToPlayPanelRoot != null
                && playButton != null
                && howToPlayButton != null
                && quitButton != null
                && howToPlayBackButton != null
                && howToPlayPlayButton != null
                && countdownRoot != null
                && finishPanelRoot != null
                && pausePanelRoot != null
                && telemetryPanelRoot != null
                && coinPanelRoot != null
                && coinCountText != null
                && timerPanelRoot != null
                && progressPanelRoot != null
                && timerClockText != null
                && restartButton != null
                && finishMainMenuButton != null
                && resumeButton != null
                && pauseRestartButton != null
                && pauseHowToPlayButton != null
                && pauseMainMenuButton != null
                && inputHintsRow != null)
            {
                if (standingsPanelRoot == null)
                    CreateStandingsBox((RectTransform)telemetryPanelRoot.transform.parent);
                CollectManagedButtons();
                ConfigureAllNavigation();
                HookButtons();
                return;
            }

            _isBuildingUi = true;
            try
            {
                Canvas canvas = GetComponentInChildren<Canvas>(true);
                if (canvas == null)
                {
                    GameObject canvasGo = new GameObject("OmTouk_RaceUI_Canvas");
                    canvasGo.transform.SetParent(transform, false);
                    canvas = canvasGo.AddComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 20;

                    CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;

                    canvasGo.AddComponent<GraphicRaycaster>();
                }

                EnsureEventSystem();

                RectTransform rootRect = canvas.GetComponent<RectTransform>();
                for (int i = rootRect.childCount - 1; i >= 0; i--)
                {
                    Transform child = rootRect.GetChild(i);
                    child.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }

                _managedButtons.Clear();
                CreateTelemetryBox(rootRect);
                CreateCoinBox(rootRect);
                CreateStandingsBox(rootRect);
                CreateTimerBox(rootRect);
                CreateProgressBox(rootRect);
                CreateCountdownBox(rootRect);
                CreateInputHintsBar(rootRect);
                CreateMainMenuPanel(rootRect);
                CreateHowToPlayPanel(rootRect);
                CreatePausePanel(rootRect);
                CreateFinishPanel(rootRect);
                CollectManagedButtons();
                ConfigureAllNavigation();
                HookButtons();
            }
            finally
            {
                _isBuildingUi = false;
            }
        }

        void SubscribeBoatEvents()
        {
            if (playerBoat == null) return;
            playerBoat.OnPaddleEvaluated -= OnPaddleEvaluated;
            playerBoat.OnPaddleEvaluated += OnPaddleEvaluated;
            playerBoat.OnBoatReset -= OnBoatReset;
            playerBoat.OnBoatReset += OnBoatReset;
        }

        void UnsubscribeBoatEvents()
        {
            if (playerBoat == null) return;
            playerBoat.OnPaddleEvaluated -= OnPaddleEvaluated;
            playerBoat.OnBoatReset -= OnBoatReset;
        }

        void SubscribeCoinEvents()
        {
            if (coinManager == null) coinManager = FindFirstObjectByType<CoinManager>();
            if (coinManager == null) return;
            coinManager.OnCoinsChanged -= UpdateCoinDisplay;
            coinManager.OnCoinsChanged += UpdateCoinDisplay;
        }

        void UnsubscribeCoinEvents()
        {
            if (coinManager == null) return;
            coinManager.OnCoinsChanged -= UpdateCoinDisplay;
        }

        void OnPaddleEvaluated(PaddleGrade grade, int combo)
        {
            _recentGrade = grade;
            _recentCombo = combo;
            _gradeTimer = 0.75f;
        }

        void OnBoatReset()
        {
            _recentGrade = PaddleGrade.None;
            _recentCombo = 0;
            _gradeTimer = 0f;
            UpdateBoatTelemetry();
        }

        void HookButtons()
        {
            BindRuntimeListener(playButton, OnPlayButtonClicked);
            BindRuntimeListener(howToPlayButton, OnHowToPlayButtonClicked);
            BindRuntimeListener(quitButton, OnQuitButtonClicked);
            BindRuntimeListener(howToPlayBackButton, OnHowToPlayBackButtonClicked);
            BindRuntimeListener(howToPlayPlayButton, OnPlayButtonClicked);
            BindRuntimeListener(resumeButton, OnResumeButtonClicked);
            BindRuntimeListener(pauseRestartButton, OnRestartButtonClicked);
            BindRuntimeListener(pauseHowToPlayButton, OnPauseHowToPlayButtonClicked);
            BindRuntimeListener(pauseMainMenuButton, OnMainMenuButtonClicked);
            BindRuntimeListener(restartButton, OnRestartButtonClicked);
            BindRuntimeListener(finishMainMenuButton, OnMainMenuButtonClicked);
        }

        static void BindRuntimeListener(Button btn, UnityEngine.Events.UnityAction callback)
        {
            if (btn == null) return;
            btn.onClick.RemoveListener(callback);
            if (btn.onClick.GetPersistentEventCount() == 0)
            {
                btn.onClick.AddListener(callback);
            }
        }

        void CollectManagedButtons()
        {
            _managedButtons.Clear();
            void Add(Button btn) { if (btn != null) _managedButtons.Add(btn); }
            Add(playButton);
            Add(howToPlayButton);
            Add(quitButton);
            Add(howToPlayBackButton);
            Add(howToPlayPlayButton);
            Add(resumeButton);
            Add(pauseRestartButton);
            Add(pauseHowToPlayButton);
            Add(pauseMainMenuButton);
            Add(restartButton);
            Add(finishMainMenuButton);
        }

        void ConfigureAllNavigation()
        {
            LinkVerticalCycle(playButton, howToPlayButton, quitButton);
            LinkVerticalCycle(resumeButton, pauseRestartButton, pauseHowToPlayButton, pauseMainMenuButton);
            LinkHorizontalCycle(restartButton, finishMainMenuButton);
            ConfigureHowToPlayNavigation(howToPlayPlayButton != null && howToPlayPlayButton.gameObject.activeSelf);
        }

        void ConfigureHowToPlayNavigation(bool showPlayShortcut)
        {
            if (showPlayShortcut)
            {
                LinkHorizontalCycle(howToPlayBackButton, howToPlayPlayButton);
            }
            else if (howToPlayBackButton != null)
            {
                howToPlayBackButton.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        static void LinkVerticalCycle(params Button[] buttons)
        {
            if (buttons == null || buttons.Length == 0) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                Button current = buttons[i];
                if (current == null) continue;
                Navigation nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = buttons[(i - 1 + buttons.Length) % buttons.Length],
                    selectOnDown = buttons[(i + 1) % buttons.Length]
                };
                current.navigation = nav;
            }
        }

        static void LinkHorizontalCycle(params Button[] buttons)
        {
            if (buttons == null || buttons.Length == 0) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                Button current = buttons[i];
                if (current == null) continue;
                Navigation nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = buttons[(i - 1 + buttons.Length) % buttons.Length],
                    selectOnRight = buttons[(i + 1) % buttons.Length]
                };
                current.navigation = nav;
            }
        }

        void HandleOverlayNavigationAndCancel()
        {
            if (!Application.isPlaying) return;

            bool anyOverlayOpen = IsMainMenuVisible || IsHowToPlayVisible || IsPausePanelVisible || IsFinishPanelVisible;
            if (!anyOverlayOpen) return;

            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;

            if (IsHowToPlayVisible && _howToPlayOpenedFrame != Time.frameCount)
            {
                bool eastPressed = pad != null && pad.buttonEast.wasPressedThisFrame;
                if (eastPressed)
                {
                    CloseHowToPlayToPrevious();
                    return;
                }
            }

            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                bool navInput = (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame
                                                || kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame
                                                || kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame
                                                || kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame
                                                || kb.tabKey.wasPressedThisFrame))
                                || (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame
                                                    || pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame));
                if (navInput)
                {
                    if (IsHowToPlayVisible) SelectButton(howToPlayBackButton);
                    else if (IsPausePanelVisible) SelectButton(resumeButton);
                    else if (IsMainMenuVisible) SelectButton(playButton);
                    else if (IsFinishPanelVisible) SelectButton(restartButton);
                }
            }
        }

        void UpdateButtonFocusBorders()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == _lastHighlightedButton) return;
            _lastHighlightedButton = selected;

            for (int i = 0; i < _managedButtons.Count; i++)
            {
                Button btn = _managedButtons[i];
                if (btn == null) continue;
                Transform focusBar = btn.transform.Find("FocusBar");
                if (focusBar != null)
                {
                    focusBar.gameObject.SetActive(btn.gameObject == selected);
                }
                Transform borderTransform = btn.transform.Find("Border");
                if (borderTransform == null) continue;
                Image borderImg = borderTransform.GetComponent<Image>();
                if (borderImg == null) continue;
                borderImg.color = btn.gameObject == selected ? ButtonBorderFocused : ButtonBorder;
            }
        }

        void SelectButton(Button btn)
        {
            if (btn == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(btn.gameObject);
            UpdateButtonFocusBorders();
        }

        static void ClearEventSystemSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        void PositionHowToPlayButtons(bool showPlayShortcut)
        {
            if (howToPlayBackButton != null)
            {
                RectTransform backRect = howToPlayBackButton.GetComponent<RectTransform>();
                backRect.anchorMin = backRect.anchorMax = showPlayShortcut
                    ? new Vector2(0.35f, 0.085f)
                    : new Vector2(0.5f, 0.085f);
                backRect.anchoredPosition = Vector2.zero;
            }

            if (howToPlayPlayButton != null)
            {
                RectTransform playRect = howToPlayPlayButton.GetComponent<RectTransform>();
                playRect.anchorMin = playRect.anchorMax = new Vector2(0.65f, 0.085f);
                playRect.anchoredPosition = Vector2.zero;
            }
        }

        void CreateTelemetryBox(RectTransform parent)
        {
            RectTransform box = CreateBox("BoatTelemetryPanel", parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -24f), new Vector2(284f, 146f), PanelBg, GoldColor);
            telemetryPanelRoot = box.gameObject;

            CreateText("SpeedHeaderText", box, "BOAT SPEED", 13, FontStyle.Bold,
                GoldColor, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0.55f, 1f),
                new Vector2(16f, -30f), new Vector2(0f, -10f));

            speedMaxText = CreateText("SpeedMaxText", box, "MAX 60.6 m/s", 12, FontStyle.Bold,
                TextGray, TextAnchor.UpperRight, new Vector2(0.45f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -30f), new Vector2(-16f, -10f));

            speedValueText = CreateText("SpeedValueText", box, "0.0 m/s", 26, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleLeft, new Vector2(0f, 0.56f), new Vector2(1f, 0.84f),
                new Vector2(16f, 0f), new Vector2(-16f, 0f));

            RectTransform speedTrack = CreateSolidBox("SpeedBarTrack", box, BarTrackColor,
                new Vector2(0f, 0.46f), new Vector2(1f, 0.46f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-32f, 10f));

            speedFillImage = CreateFillBar("SpeedBarFill", speedTrack, CyanAccent);

            CreateText("RhythmHeaderText", box, "PADDLE RHYTHM", 12, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleLeft, new Vector2(0f, 0.28f), new Vector2(0.48f, 0.42f),
                new Vector2(16f, 0f), Vector2.zero);

            rhythmFeedbackText = CreateText("RhythmFeedbackText", box, "WAIT FOR GO", 12, FontStyle.Bold,
                TextGray, TextAnchor.MiddleRight, new Vector2(0.44f, 0.28f), new Vector2(1f, 0.42f),
                Vector2.zero, new Vector2(-16f, 0f));

            RectTransform beatTrack = CreateSolidBox("BeatTrack", box, BarTrackColor,
                new Vector2(0f, 0.14f), new Vector2(1f, 0.14f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-32f, 14f));
            beatTrackRect = beatTrack;

            // Center sweet-spot indicator for on-beat timing.
            CreateSolidBox("BeatSweetSpot", beatTrack, new Color(0.29f, 0.85f, 0.54f, 0.35f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(44f, 0f));

            CreateSolidBox("BeatCenterTick", beatTrack, GoldColor,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(3f, 4f));

            beatMarkerRect = CreateSolidBox("BeatMarker", beatTrack, TextWhite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(10f, 18f));
        }

        void CreateCoinBox(RectTransform parent)
        {
            RectTransform box = CreateBox("CoinCounterPanel", parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -180f), new Vector2(284f, 62f), PanelBg, GoldColor);
            coinPanelRoot = box.gameObject;

            GameObject iconGo = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(box, false);
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(36f, 0f);
            iconRect.sizeDelta = new Vector2(36f, 36f);
            coinIconRect = iconRect;

            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = GetCoinIconSprite();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            coinIconImage = iconImg;

            CreateText("CoinLabelText", box, "COINS", 13, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.58f, 1f),
                new Vector2(64f, 0f), Vector2.zero);

            coinCountText = CreateText("CoinCountText", box, "00", 30, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleRight, new Vector2(0.54f, 0f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(-18f, 0f));
        }

        void CreateTimerBox(RectTransform parent)
        {
            RectTransform box = CreateBox("RaceTimerPanel", parent,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(268f, 108f), PanelBg, GoldColor);
            timerPanelRoot = box.gameObject;

            timerTitleText = CreateText("TimerTitleText", box, "RACE TIME", 14, FontStyle.Bold,
                GoldColor, TextAnchor.UpperRight, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, -32f), new Vector2(-16f, -12f));

            timerClockText = CreateText("TimerClockText", box, "00:00.00", 36, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleRight, new Vector2(0f, 0.34f), new Vector2(1f, 0.78f),
                new Vector2(16f, 0f), new Vector2(-16f, 0f));

            timerBestText = CreateText("TimerBestText", box, "BEST  --:--.--", 14, FontStyle.Bold,
                TextGray, TextAnchor.LowerRight, new Vector2(0f, 0f), new Vector2(1f, 0.34f),
                new Vector2(16f, 10f), new Vector2(-16f, 0f));
        }

        void CreateProgressBox(RectTransform parent)
        {
            RectTransform box = CreateBox("RaceProgressPanel", parent,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -142f), new Vector2(268f, 68f), PanelBg, KeycapBorder);
            progressPanelRoot = box.gameObject;

            CreateText("ProgressLabelText", box, "COURSE PROGRESS", 12, FontStyle.Bold,
                GoldColor, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0.70f, 1f),
                new Vector2(16f, -28f), new Vector2(0f, -10f));

            progressPercentText = CreateText("ProgressPercentText", box, "0%", 15, FontStyle.Bold,
                TextWhite, TextAnchor.UpperRight, new Vector2(0.68f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -28f), new Vector2(-16f, -8f));

            RectTransform track = CreateSolidBox("ProgressTrack", box, BarTrackColor,
                new Vector2(0f, 0.44f), new Vector2(1f, 0.44f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-32f, 8f));

            progressFillImage = CreateFillBar("ProgressFill", track, GoGreenColor);

            progressDistanceText = CreateText("ProgressDistanceText", box, "0 / 4,085 m", 12, FontStyle.Bold,
                TextGray, TextAnchor.LowerRight, new Vector2(0f, 0f), new Vector2(1f, 0.36f),
                new Vector2(16f, 6f), new Vector2(-16f, 0f));
        }

        void CreateStandingsBox(RectTransform parent)
        {
            RectTransform box = CreateBox("LiveStandingsPanel", parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -254f), new Vector2(284f, 164f), PanelBg, GoldColor);
            standingsPanelRoot = box.gameObject;

            CreateText("StandingsHeaderText", box, "LIVE STANDINGS", 13, FontStyle.Bold,
                GoldColor, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, -30f), new Vector2(-16f, -10f));

            standingsRowTexts = new Text[4];
            for (int i = 0; i < standingsRowTexts.Length; i++)
            {
                float top = -34f - i * 29f;
                standingsRowTexts[i] = CreateText($"StandingsRow{i + 1}", box, string.Empty, 14,
                    FontStyle.Bold, TextWhite, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(16f, top - 25f), new Vector2(-16f, top));
            }

            box.gameObject.SetActive(false);
        }

        void CreateCountdownBox(RectTransform parent)
        {
            GameObject root = new GameObject("CountdownPanel", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            countdownRoot = root;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.62f);
            rect.anchorMax = new Vector2(0.5f, 0.62f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(360f, 224f);

            RectTransform badge = CreateBox("CountdownBadge", rect,
                new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(168f, 168f), PanelBg, GoldColor);
            countdownBadgeRect = badge;
            countdownBorderImage = badge.transform.Find("Border")?.GetComponent<Image>();

            countdownNumberText = CreateText("CountdownNumberText", badge, "3", 78, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                new Vector2(6f, 6f), new Vector2(-6f, -6f));

            RectTransform subBox = CreateBox("CountdownHintBg", rect,
                new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(280f, 38f), InnerCardBg, KeycapBorder);

            countdownHintText = CreateText("CountdownHintText", subBox, "GET READY", 17, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                new Vector2(10f, 2f), new Vector2(-10f, -2f));
        }

        void CreateInputHintsBar(RectTransform parent)
        {
            RectTransform bar = CreateBox("InputHintsBar", parent,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(780f, 54f), PanelBg, KeycapBorder);
            inputHintsRoot = bar.gameObject;

            HorizontalLayoutGroup barLayout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            barLayout.padding = new RectOffset(22, 22, 9, 9);
            barLayout.spacing = 22f;
            barLayout.childAlignment = TextAnchor.MiddleCenter;
            barLayout.childControlWidth = true;
            barLayout.childControlHeight = true;
            barLayout.childForceExpandWidth = false;
            barLayout.childForceExpandHeight = false;

            ContentSizeFitter barFitter = bar.gameObject.AddComponent<ContentSizeFitter>();
            barFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            barFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Transform border = bar.transform.Find("Border");
            if (border != null)
            {
                LayoutElement borderIgnore = border.gameObject.AddComponent<LayoutElement>();
                borderIgnore.ignoreLayout = true;
            }

            inputHintsRow = bar;
            _lastHintState = (RaceState)(-1);
            ApplyInputHints(RaceState.Countdown);
        }

        void CreateMainMenuPanel(RectTransform parent)
        {
            // Full-screen translucent glassmorphism veil — no card box or border.
            GameObject backdrop = new GameObject("MainMenuPanel", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(parent, false);
            mainMenuPanelRoot = backdrop;

            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;

            Image glassVeil = backdrop.GetComponent<Image>();
            glassVeil.sprite = GetGlassVeilSprite();
            glassVeil.type = Image.Type.Simple;
            glassVeil.color = new Color(1f, 1f, 1f, Mathf.Clamp01(menuGlassTintAlpha + 0.48f));
            glassVeil.raycastTarget = true;

            // Invisible centered layout container so existing refresh helpers keep working without any card box.
            GameObject contentGo = new GameObject("MainMenuContent", typeof(RectTransform));
            contentGo.transform.SetParent(backdropRect, false);
            RectTransform content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            mainMenuCardRect = content;

            // Extracted directly from the original Main Menu card: title, description, divider line, and three styled buttons (no card box, ribbon, or footer).
            Text titleTxt = CreateText("MainMenuTitleText", content, "OM TOUK", 64, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, new Vector2(0.1f, 0.675f), new Vector2(0.9f, 0.825f),
                Vector2.zero, Vector2.zero);
            Shadow titleShadow = titleTxt.GetComponent<Shadow>();
            if (titleShadow != null)
            {
                titleShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
                titleShadow.effectDistance = new Vector2(2f, -2f);
            }

            Text descTxt = CreateText("MainMenuSubtitleText", content, "Khmer Longboat River Racing", 19, FontStyle.Bold,
                TextGray, TextAnchor.MiddleCenter, new Vector2(0.15f, 0.640f), new Vector2(0.85f, 0.705f),
                Vector2.zero, Vector2.zero);
            Shadow descShadow = descTxt.GetComponent<Shadow>();
            if (descShadow != null)
            {
                descShadow.effectColor = new Color(0f, 0f, 0f, 0.60f);
                descShadow.effectDistance = new Vector2(1.5f, -1.5f);
            }

            CreateSolidBox("MainMenuDivider", content, new Color(0.94f, 0.75f, 0.27f, 0.55f),
                new Vector2(0.5f, 0.615f), new Vector2(0.5f, 0.615f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(360f, 2f));

            playButton = CreateStyledButton("PlayButton", content, "PLAY",
                new Vector2(0.5f, 0.510f), new Vector2(340f, 64f), GoldColor, new Color(0.08f, 0.10f, 0.14f, 1f));

            howToPlayButton = CreateStyledButton("HowToPlayButton", content, "HOW TO PLAY",
                new Vector2(0.5f, 0.438f), new Vector2(340f, 56f), InnerCardBg, TextWhite);

            quitButton = CreateStyledButton("QuitButton", content, "QUIT",
                new Vector2(0.5f, 0.370f), new Vector2(340f, 54f), QuitButtonBg, TextWhite);

            backdrop.SetActive(false);
        }

        void SetMenuGlassBlurActive(bool active)
        {
            if (!Application.isPlaying) return;

            if (active && _menuBlurVolume == null)
            {
                GameObject volGo = new GameObject("MainMenu_GlassBlurVolume");
                volGo.transform.SetParent(transform, false);
                _menuBlurVolume = volGo.AddComponent<Volume>();
                _menuBlurVolume.isGlobal = true;
                _menuBlurVolume.priority = 100f;

                _menuBlurProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                _menuBlurDof = _menuBlurProfile.Add<DepthOfField>(overrides: true);
                _menuBlurDof.mode.Override(DepthOfFieldMode.Gaussian);
                _menuBlurDof.gaussianStart.Override(0f);
                _menuBlurDof.gaussianEnd.Override(16f);
                _menuBlurDof.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, 1.5f, menuGlassBlurRadius));
                _menuBlurDof.highQualitySampling.Override(true);
                _menuBlurVolume.profile = _menuBlurProfile;
            }

            if (_menuBlurVolume != null)
            {
                if (_menuBlurDof != null)
                {
                    _menuBlurDof.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, 1.5f, menuGlassBlurRadius));
                }
                _menuBlurVolume.weight = active ? 1f : 0f;
                _menuBlurVolume.gameObject.SetActive(active);
            }
        }

        static Sprite GetGlassVeilSprite()
        {
            if (s_GlassVeilSprite != null) return s_GlassVeilSprite;

            const int w = 4;
            const int h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color top = new Color(0.84f, 0.92f, 0.98f, 0.14f);
            Color mid = new Color(0.08f, 0.16f, 0.24f, 0.24f);
            Color bot = new Color(0.04f, 0.09f, 0.15f, 0.42f);

            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color c = t < 0.45f
                    ? Color.Lerp(bot, mid, t / 0.45f)
                    : Color.Lerp(mid, top, (t - 0.45f) / 0.55f);
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            s_GlassVeilSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
            return s_GlassVeilSprite;
        }

        void CreateHowToPlayPanel(RectTransform parent)
        {
            GameObject backdrop = new GameObject("HowToPlayPanel", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(parent, false);
            howToPlayPanelRoot = backdrop;

            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = TutorialScrimBg;

            RectTransform card = CreateBox("HowToPlayCard", backdropRect,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960f, 670f), PanelBg, GoldColor);
            howToPlayCardRect = card;

            RectTransform ribbon = CreateSolidBox("TutorialHeaderRibbon", card, RedRibbonColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), new Vector2(-32f, 36f));

            CreateText("TutorialBannerText", ribbon, "QUICK GUIDE  -  TUTORIAL", 15, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            CreateText("TutorialTitleText", card, "HOW TO PLAY", 44, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleCenter, new Vector2(0f, 0.80f), new Vector2(1f, 0.91f),
                new Vector2(24f, 0f), new Vector2(-24f, 0f));

            // 1. Objective card
            RectTransform objectiveBox = CreateBox("ObjectiveCard", card,
                new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 92f), InnerCardBg, KeycapBorder);

            CreateText("ObjectiveLabel", objectiveBox, "OBJECTIVE", 13, FontStyle.Bold,
                GoldColor, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(22f, -28f), new Vector2(-22f, -10f));

            howToPlayObjectiveText = CreateText("ObjectiveText", objectiveBox,
                "Race 3 AI longboats down the river. Pass every checkpoint in order and cross the festival finish line first!",
                18, FontStyle.Normal, TextWhite, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.08f), new Vector2(1f, 0.72f),
                new Vector2(22f, 0f), new Vector2(-22f, 0f));

            // 2. Controls grid
            CreateText("ControlsSectionLabel", card, "CONTROLS", 14, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleLeft, new Vector2(0.052f, 0.585f), new Vector2(0.95f, 0.625f),
                Vector2.zero, Vector2.zero);

            CreateTutorialControlRow(card, "Ctrl_Steer", new Vector2(0.275f, 0.505f), "A / D\nLeft / Right",
                "STEER BOAT", "Turn left or right around bends and hazards");
            CreateTutorialControlRow(card, "Ctrl_Paddle", new Vector2(0.725f, 0.505f), "SPACE",
                "PADDLE ON BEAT", "Press as the marker hits the center zone");
            CreateTutorialControlRow(card, "Ctrl_Pause", new Vector2(0.275f, 0.375f), "ESC",
                "PAUSE RACE", "Freeze boat physics and race timer");
            CreateTutorialControlRow(card, "Ctrl_Restart", new Vector2(0.725f, 0.375f), "R",
                "QUICK RESTART", "Reset straight back to the starting line");

            // 3. Timing & Tips card
            RectTransform tipsBox = CreateBox("TipsCard", card,
                new Vector2(0.5f, 0.225f), new Vector2(0.5f, 0.225f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 114f), InnerCardBg, KeycapBorder);

            CreateText("TipsLabel", tipsBox, "PADDLE TIMING & RACING TIPS", 13, FontStyle.Bold,
                GoldColor, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(22f, -28f), new Vector2(-22f, -10f));

            CreateTimingPill(tipsBox, "Pill_Perfect", new Vector2(0.18f, 0.55f), GoGreenColor, "PERFECT - Big Boost");
            CreateTimingPill(tipsBox, "Pill_Good", new Vector2(0.50f, 0.55f), GoldColor, "GOOD - Steady Boost");
            CreateTimingPill(tipsBox, "Pill_Miss", new Vector2(0.82f, 0.55f), MissRedColor, "MISS - Combo Reset");

            CreateText("TipsText", tipsBox,
                "Avoid rocks, floating logs, and riverbanks - sharp turns slow your boost. If you get stuck, your boat recovers automatically.",
                16, FontStyle.Normal, TextGray, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.06f), new Vector2(1f, 0.36f),
                new Vector2(24f, 0f), new Vector2(-24f, 0f));

            howToPlayBackButton = CreateStyledButton("HowToPlayBackButton", card, "BACK",
                new Vector2(0.35f, 0.085f), new Vector2(240f, 54f), InnerCardBg, TextWhite);

            howToPlayPlayButton = CreateStyledButton("HowToPlayPlayButton", card, "START RACE",
                new Vector2(0.65f, 0.085f), new Vector2(240f, 54f), GoldColor, new Color(0.08f, 0.10f, 0.14f, 1f));

            backdrop.SetActive(false);
        }

        void CreateTutorialControlRow(RectTransform parent, string name, Vector2 anchorCenter, string keyLabel, string title, string detail)
        {
            RectTransform row = CreateBox(name, parent,
                anchorCenter, anchorCenter, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(420f, 76f), InnerCardBg, KeycapBorder);

            RectTransform keyBadge = CreateBox("KeyBadge", row,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(150f, 44f), KeycapBg, GoldColor);

            CreateText("KeyText", keyBadge, keyLabel, 14, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                new Vector2(6f, 2f), new Vector2(-6f, -2f));

            CreateText("TitleText", row, title, 16, FontStyle.Bold,
                TextWhite, TextAnchor.UpperLeft, new Vector2(0f, 0.50f), new Vector2(1f, 0.92f),
                new Vector2(178f, 0f), new Vector2(-14f, -4f));

            CreateText("DetailText", row, detail, 13, FontStyle.Normal,
                TextGray, TextAnchor.LowerLeft, new Vector2(0f, 0.08f), new Vector2(1f, 0.54f),
                new Vector2(178f, 4f), new Vector2(-14f, 0f));
        }

        void CreateTimingPill(RectTransform parent, string name, Vector2 anchorCenter, Color accentColor, string label)
        {
            RectTransform pill = CreateBox(name, parent,
                anchorCenter, anchorCenter, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(252f, 32f), KeycapBg, accentColor);

            CreateText("PillText", pill, label, 14, FontStyle.Bold,
                accentColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                new Vector2(8f, 0f), new Vector2(-8f, 0f));
        }

        void CreatePausePanel(RectTransform parent)
        {
            // Full-screen translucent glassmorphism veil matching Main Menu (no card box, ribbon, or border).
            GameObject backdrop = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(parent, false);
            pausePanelRoot = backdrop;

            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;

            Image glassVeil = backdrop.GetComponent<Image>();
            glassVeil.sprite = GetGlassVeilSprite();
            glassVeil.type = Image.Type.Simple;
            glassVeil.color = new Color(1f, 1f, 1f, Mathf.Clamp01(menuGlassTintAlpha + 0.48f));
            glassVeil.raycastTarget = true;

            // Invisible centered layout container so layout refresh helpers keep working without a card box.
            GameObject contentGo = new GameObject("PauseContent", typeof(RectTransform));
            contentGo.transform.SetParent(backdropRect, false);
            RectTransform content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            pauseCardRect = content;

            Text titleTxt = CreateText("PauseTitleText", content, "PAUSED", 64, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, new Vector2(0.1f, 0.675f), new Vector2(0.9f, 0.825f),
                Vector2.zero, Vector2.zero);
            Shadow titleShadow = titleTxt.GetComponent<Shadow>();
            if (titleShadow != null)
            {
                titleShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
                titleShadow.effectDistance = new Vector2(2f, -2f);
            }

            pauseStatusText = CreateText("PauseStatusText", content, "TIME  00:00.00  |  0% COURSE", 19, FontStyle.Bold,
                TextGray, TextAnchor.MiddleCenter, new Vector2(0.15f, 0.640f), new Vector2(0.85f, 0.705f),
                Vector2.zero, Vector2.zero);
            Shadow statusShadow = pauseStatusText.GetComponent<Shadow>();
            if (statusShadow != null)
            {
                statusShadow.effectColor = new Color(0f, 0f, 0f, 0.60f);
                statusShadow.effectDistance = new Vector2(1.5f, -1.5f);
            }

            CreateSolidBox("PauseDivider", content, new Color(0.94f, 0.75f, 0.27f, 0.55f),
                new Vector2(0.5f, 0.615f), new Vector2(0.5f, 0.615f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(360f, 2f));

            resumeButton = CreateStyledButton("ResumeButton", content, "RESUME RACE",
                new Vector2(0.5f, 0.510f), new Vector2(340f, 60f), GoldColor, new Color(0.08f, 0.10f, 0.14f, 1f));

            pauseRestartButton = CreateStyledButton("PauseRestartButton", content, "RESTART RACE",
                new Vector2(0.5f, 0.440f), new Vector2(340f, 52f), InnerCardBg, TextWhite);

            pauseHowToPlayButton = CreateStyledButton("PauseHowToPlayButton", content, "HOW TO PLAY",
                new Vector2(0.5f, 0.375f), new Vector2(340f, 52f), InnerCardBg, TextWhite);

            pauseMainMenuButton = CreateStyledButton("PauseMainMenuButton", content, "MAIN MENU",
                new Vector2(0.5f, 0.310f), new Vector2(340f, 52f), QuitButtonBg, TextWhite);

            backdrop.SetActive(false);
        }

        void CreateFinishPanel(RectTransform parent)
        {
            // Full-screen translucent glassmorphism veil matching Main Menu & Pause (no outer card box, ribbon, or border).
            GameObject backdrop = new GameObject("FinishPanel", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(parent, false);
            finishPanelRoot = backdrop;

            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;

            Image glassVeil = backdrop.GetComponent<Image>();
            glassVeil.sprite = GetGlassVeilSprite();
            glassVeil.type = Image.Type.Simple;
            glassVeil.color = new Color(1f, 1f, 1f, Mathf.Clamp01(menuGlassTintAlpha + 0.48f));
            glassVeil.raycastTarget = true;

            // Invisible centered layout container so layout refresh helpers keep working without an outer card box.
            GameObject contentGo = new GameObject("FinishContent", typeof(RectTransform));
            contentGo.transform.SetParent(backdropRect, false);
            RectTransform content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            finishCardRect = content;
            finishBannerText = null;

            finishTitleText = CreateText("FinishTitleText", content, "FINISH!", 64, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, new Vector2(0.1f, 0.675f), new Vector2(0.9f, 0.825f),
                Vector2.zero, Vector2.zero);
            Shadow titleShadow = finishTitleText.GetComponent<Shadow>();
            if (titleShadow != null)
            {
                titleShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
                titleShadow.effectDistance = new Vector2(2f, -2f);
            }

            finishRecordText = CreateText("FinishRecordText", content, "NEW BEST!", 19, FontStyle.Bold,
                GoGreenColor, TextAnchor.MiddleCenter, new Vector2(0.15f, 0.640f), new Vector2(0.85f, 0.705f),
                Vector2.zero, Vector2.zero);
            Shadow recordShadow = finishRecordText.GetComponent<Shadow>();
            if (recordShadow != null)
            {
                recordShadow.effectColor = new Color(0f, 0f, 0f, 0.60f);
                recordShadow.effectDistance = new Vector2(1.5f, -1.5f);
            }

            CreateSolidBox("FinishDivider", content, new Color(0.94f, 0.75f, 0.27f, 0.55f),
                new Vector2(0.5f, 0.615f), new Vector2(0.5f, 0.615f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(360f, 2f));

            // Keep CompletionTimeCard's border, styled with translucent frosted glass fill.
            RectTransform timeCard = CreateBox("CompletionTimeCard", content,
                new Vector2(0.5f, 0.490f), new Vector2(0.5f, 0.490f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(600f, 148f), new Color(0.08f, 0.14f, 0.21f, 0.50f), KeycapBorder);

            finishTimeLabelText = CreateText("FinishTimeLabelText", timeCard, "COMPLETION TIME", 15, FontStyle.Bold,
                TextGray, TextAnchor.UpperCenter, new Vector2(0f, 0.74f), new Vector2(1f, 0.96f),
                new Vector2(16f, 0f), new Vector2(-16f, -6f));

            finishTimeValueText = CreateText("FinishTimeValueText", timeCard, "00:00.00", 52, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleCenter, new Vector2(0f, 0.30f), new Vector2(1f, 0.76f),
                new Vector2(16f, 0f), new Vector2(-16f, 0f));

            CreateText("BestLabel", timeCard, "BEST:", 15, FontStyle.Bold,
                TextGray, TextAnchor.MiddleRight, new Vector2(0.06f, 0.04f), new Vector2(0.28f, 0.28f),
                Vector2.zero, Vector2.zero);

            finishBestValueText = CreateText("FinishBestValueText", timeCard, "00:00.00", 17, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleLeft, new Vector2(0.30f, 0.04f), new Vector2(0.56f, 0.28f),
                Vector2.zero, Vector2.zero);

            CreateText("AttemptLabel", timeCard, "RUN:", 15, FontStyle.Bold,
                TextGray, TextAnchor.MiddleRight, new Vector2(0.58f, 0.04f), new Vector2(0.74f, 0.28f),
                Vector2.zero, Vector2.zero);

            finishAttemptText = CreateText("FinishAttemptText", timeCard, "#1", 17, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleLeft, new Vector2(0.76f, 0.04f), new Vector2(0.94f, 0.28f),
                Vector2.zero, Vector2.zero);

            CreateFinishResults(content);

            // Consistent 44px horizontal gap between Restart Race and Main Menu across all resolutions.
            restartButton = CreateStyledButton("RestartButton", content, "RESTART RACE",
                new Vector2(0.5f, 0.140f), new Vector2(264f, 58f), GoldColor, new Color(0.08f, 0.10f, 0.14f, 1f));
            restartButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(-154f, 0f);
            restartButtonText = restartButton.GetComponentInChildren<Text>();

            finishMainMenuButton = CreateStyledButton("FinishMainMenuButton", content, "MAIN MENU",
                new Vector2(0.5f, 0.140f), new Vector2(264f, 58f), InnerCardBg, TextWhite);
            finishMainMenuButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(154f, 0f);

            backdrop.SetActive(false);
        }

        void CreateFinishResults(RectTransform content)
        {
            RectTransform panel = CreateBox("RaceResults", content,
                new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.39f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(600f, 0f), new Color(0.08f, 0.14f, 0.21f, 0.50f), KeycapBorder);
            panel.GetComponent<Image>().raycastTarget = false;

            CreateText("ResultsHeading", panel, "RACE RESULTS", 16, FontStyle.Bold, GoldColor,
                TextAnchor.MiddleLeft, new Vector2(0f, 0.77f), new Vector2(0.6f, 1f),
                new Vector2(22f, 0f), Vector2.zero);
            finishCoinsText = CreateText("ResultsCoins", panel, string.Empty, 15, FontStyle.Bold, GoldColor,
                TextAnchor.MiddleRight, new Vector2(0.6f, 0.77f), Vector2.one,
                Vector2.zero, new Vector2(-22f, 0f));

            finishResultRows = new FinishResultRow[4];
            for (int i = 0; i < finishResultRows.Length; i++)
            {
                float top = 0.77f - i * 0.18f;
                var row = new GameObject($"ResultRow{i + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(panel, false);
                row.anchorMin = new Vector2(0f, top - 0.18f);
                row.anchorMax = new Vector2(1f, top);
                row.offsetMin = new Vector2(22f, 0f);
                row.offsetMax = new Vector2(-22f, 0f);
                finishResultRows[i] = new FinishResultRow
                {
                    place = CreateText("Place", row, string.Empty, 18, FontStyle.Bold, TextWhite,
                        TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0.18f, 1f), Vector2.zero, Vector2.zero),
                    racerName = CreateText("RacerName", row, string.Empty, 18, FontStyle.Bold, TextWhite,
                        TextAnchor.MiddleLeft, new Vector2(0.18f, 0f), new Vector2(0.63f, 1f), Vector2.zero, Vector2.zero),
                    time = CreateText("Time", row, string.Empty, 18, FontStyle.Bold, TextWhite,
                        TextAnchor.MiddleRight, new Vector2(0.63f, 0f), Vector2.one, Vector2.zero, Vector2.zero)
                };
            }
        }

        Button CreateStyledButton(string name, RectTransform parent, string label, Vector2 anchorPos, Vector2 size, Color bgColor, Color labelColor)
        {
            // Keep targetGraphic white so Selectable ColorBlock tints do not double-multiply bgColor.
            RectTransform btnRect = CreateBox(name, parent,
                anchorPos, anchorPos, new Vector2(0.5f, 0.5f),
                Vector2.zero, size, Color.white, ButtonBorder);

            Button btn = btnRect.gameObject.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.22f);
            cb.pressedColor = Color.Lerp(bgColor, Color.black, 0.20f);
            cb.selectedColor = Color.Lerp(bgColor, GoldColor, bgColor.r > 0.7f ? 0.15f : 0.26f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.targetGraphic = btnRect.GetComponent<Image>();

            CreateText(name + "Text", btnRect, label, 20, FontStyle.Bold,
                labelColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            return btn;
        }

        Image CreateFillBar(string name, RectTransform track, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(track, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = GetFillSprite();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 0f;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        void AddSteerHint(Transform parent, List<string> summaryParts)
        {
            GameObject chip = CreateChipContainer("Hint_Steer", parent);
            CreateKeycapBadge(chip.transform, "A or <");
            CreateKeycapBadge(chip.transform, "D or >");
            CreateActionLabel(chip.transform, "Steer");
            summaryParts.Add("[A or <] [D or >] Steer");
        }

        void AddSingleHint(Transform parent, string keyText, string actionText, List<string> summaryParts)
        {
            GameObject chip = CreateChipContainer("Hint_" + keyText, parent);
            CreateKeycapBadge(chip.transform, keyText);
            CreateActionLabel(chip.transform, actionText);
            summaryParts.Add($"[{keyText}] {actionText}");
        }

        static GameObject CreateChipContainer(string name, Transform parent)
        {
            GameObject chip = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            chip.transform.SetParent(parent, false);

            HorizontalLayoutGroup layout = chip.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 7f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return chip;
        }

        void CreateKeycapBadge(Transform parent, string keyText)
        {
            RectTransform keyBox = CreateBox("Keycap_" + keyText, parent.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(60f, 32f), KeycapBg, KeycapBorder);

            HorizontalLayoutGroup boxLayout = keyBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            boxLayout.padding = new RectOffset(14, 14, 4, 4);
            boxLayout.childAlignment = TextAnchor.MiddleCenter;
            boxLayout.childControlWidth = true;
            boxLayout.childControlHeight = true;
            boxLayout.childForceExpandWidth = false;
            boxLayout.childForceExpandHeight = false;

            Transform border = keyBox.transform.Find("Border");
            if (border != null)
            {
                LayoutElement borderIgnore = border.gameObject.AddComponent<LayoutElement>();
                borderIgnore.ignoreLayout = true;
            }

            LayoutElement boxMinSize = keyBox.gameObject.AddComponent<LayoutElement>();
            boxMinSize.minHeight = 32f;
            boxMinSize.minWidth = 36f;

            Text label = CreateText("KeyText", keyBox, keyText, 14, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
        }

        static void CreateActionLabel(Transform parent, string actionText)
        {
            Text label = CreateText("ActionText", parent.GetComponent<RectTransform>(), actionText, 15, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
        }

        static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name == "Border") continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        static void RefreshLayout(RectTransform root)
        {
            if (root == null) return;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
        }

        static void EnsureEventSystem()
        {
            EventSystem es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es = esGo.GetComponent<EventSystem>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            InputSystemUIInputModule inputModule = es.GetComponent<InputSystemUIInputModule>();
            if (inputModule != null && inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }
        }

        RectTransform CreateBox(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 pos,
            Vector2 size,
            Color fillColor,
            Color borderColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image bg = go.GetComponent<Image>();
            bg.sprite = GetFillSprite();
            bg.type = Image.Type.Sliced;
            bg.color = fillColor;

            GameObject borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(rect, false);
            RectTransform bRect = borderGo.GetComponent<RectTransform>();
            bRect.anchorMin = Vector2.zero;
            bRect.anchorMax = Vector2.one;
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;

            Image borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = GetBorderSprite();
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;

            return rect;
        }

        static RectTransform CreateSolidBox(
            string name,
            RectTransform parent,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 pos,
            Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rect;
        }

        static Text CreateText(
            string name,
            RectTransform parent,
            string initialText,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Text txt = go.GetComponent<Text>();
            txt.font = GetFont();
            txt.text = initialText;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            Shadow shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            return txt;
        }

        static Font GetFont()
        {
            if (s_DefaultFont != null) return s_DefaultFont;

            s_DefaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (s_DefaultFont == null)
            {
                s_DefaultFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Helvetica" }, 24);
            }
            return s_DefaultFont;
        }

        Sprite GetFillSprite()
        {
            if (panelFillSprite != null) return panelFillSprite;
            if (s_FallbackFill == null) s_FallbackFill = BuildSprite(64, 14, filled: true);
            return s_FallbackFill;
        }

        Sprite GetBorderSprite()
        {
            if (panelBorderSprite != null) return panelBorderSprite;
            if (s_FallbackBorder == null) s_FallbackBorder = BuildSprite(64, 14, filled: false);
            return s_FallbackBorder;
        }

        Sprite GetCoinIconSprite()
        {
            if (coinIconSprite != null) return coinIconSprite;
            if (s_FallbackCoinIcon == null)
            {
                Texture2D tex = BuildCoinIconTexture(128);
                s_FallbackCoinIcon = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            return s_FallbackCoinIcon;
        }

        public static Texture2D BuildCoinIconTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float c = (size - 1) * 0.5f;
            float outerR = size * 0.46f;
            float rimR = size * 0.37f;
            float emblemR = size * 0.20f;

            Color rimOuter = new Color(0.82f, 0.54f, 0.08f, 1f);
            Color rimLight = new Color(0.99f, 0.85f, 0.34f, 1f);
            Color innerGold = new Color(0.94f, 0.72f, 0.16f, 1f);
            Color innerHighlight = new Color(1.0f, 0.93f, 0.56f, 1f);
            Color emblemCol = new Color(0.76f, 0.47f, 0.06f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(outerR - d + 0.75f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float light = Mathf.Clamp01((dx * -0.45f + dy * 0.65f) / outerR * 0.5f + 0.5f);
                    Color col;
                    if (d > rimR)
                    {
                        col = Color.Lerp(rimOuter, rimLight, light);
                    }
                    else
                    {
                        float diamond = Mathf.Abs(dx) + Mathf.Abs(dy);
                        if (diamond < emblemR && diamond > emblemR * 0.42f)
                        {
                            col = emblemCol;
                        }
                        else if (diamond <= emblemR * 0.42f)
                        {
                            col = Color.Lerp(innerGold, innerHighlight, light);
                        }
                        else
                        {
                            float shine = Mathf.Clamp01(1f - Mathf.Abs((dx + dy) / (outerR * 0.9f) + 0.12f) * 3.5f) * 0.35f;
                            col = Color.Lerp(innerGold, innerHighlight, Mathf.Clamp01(light * 0.6f + shine));
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return tex;
        }

        static Sprite BuildSprite(int size, int radius, bool filled)
        {
            Texture2D tex = BuildRoundedRectTexture(size, radius, filled);
            Vector4 border = new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static Texture2D BuildRoundedRectTexture(int size, int radius, bool filled)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float r = radius;
            float thickness = 3f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x - 0.5f, x + 0.5f - (size - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y - 0.5f, y + 0.5f - (size - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);

                    if (!filled)
                    {
                        float inner = Mathf.Clamp01((r - thickness) - dist + 0.5f);
                        alpha = Mathf.Clamp01(alpha - inner);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }
    }
}
