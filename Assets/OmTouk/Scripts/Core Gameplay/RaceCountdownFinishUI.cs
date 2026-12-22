using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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
        public Text timerTitleText;
        public Text timerClockText;
        public Text timerBestText;
        public GameObject progressPanelRoot;
        public Text progressPercentText;
        public Text progressDistanceText;
        public Image progressFillImage;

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

        [Header("Pause Panel Elements")]
        public GameObject pausePanelRoot;
        public RectTransform pauseCardRect;
        public Button resumeButton;
        public Button pauseRestartButton;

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

        static Font s_DefaultFont;
        static Sprite s_FallbackFill;
        static Sprite s_FallbackBorder;
        static Sprite s_FallbackCoinIcon;

        int _lastAnimatedStep = -99;
        RaceState _lastHintState = (RaceState)(-1);
        float _popTimer;
        float _coinPopTimer;
        int _lastCoinCount = -1;
        float _gradeTimer;
        PaddleGrade _recentGrade = PaddleGrade.None;
        int _recentCombo;
        bool _isBuildingUi;
        string _activeHintSummary = string.Empty;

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
        public bool IsCountdownVisible => countdownRoot != null && countdownRoot.activeSelf;
        public bool IsPausePanelVisible => pausePanelRoot != null && pausePanelRoot.activeSelf;
        public bool IsFinishPanelVisible => finishPanelRoot != null && finishPanelRoot.activeSelf;
        public Button RestartButton => restartButton;
        public Button ResumeButton => resumeButton;

        void Awake()
        {
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            if (playerBoat == null) playerBoat = raceManager != null && raceManager.playerBoat != null
                ? raceManager.playerBoat
                : FindFirstObjectByType<Player_controller>();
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

            UpdateBoatTelemetry();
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

        public void UpdateBoatTelemetry()
        {
            if (playerBoat == null)
            {
                playerBoat = raceManager != null && raceManager.playerBoat != null
                    ? raceManager.playerBoat
                    : FindFirstObjectByType<Player_controller>();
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

        public void ShowPausePanel()
        {
            BuildUiIfNeeded();
            if (pausePanelRoot == null) return;

            pausePanelRoot.SetActive(true);
            RefreshLayout(pauseCardRect);

            if (resumeButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            }
        }

        public void HidePausePanel()
        {
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
        }

        public void ShowFinishPanel(float completionSeconds, float bestSeconds, bool isNewBest, int attemptNumber)
        {
            BuildUiIfNeeded();
            if (finishPanelRoot == null) return;

            string actualText = RaceManager.FormatRaceTime(completionSeconds);
            string bestText = bestSeconds > 0f ? RaceManager.FormatRaceTime(bestSeconds) : actualText;

            finishBannerText.text = "RACE COMPLETE";
            finishTitleText.text = "FINISH!";
            finishTimeLabelText.text = "COMPLETION TIME";
            finishTimeValueText.text = actualText;
            finishBestValueText.text = bestText;
            finishAttemptText.text = "#" + Mathf.Max(1, attemptNumber);
            restartButtonText.text = "RESTART RACE";

            if (finishRecordText != null)
            {
                finishRecordText.gameObject.SetActive(isNewBest);
                finishRecordText.text = attemptNumber <= 1 ? "FIRST TIME" : "NEW BEST!";
            }

            if (inputHintsRoot != null) inputHintsRoot.SetActive(false);

            finishPanelRoot.SetActive(true);
            RefreshLayout(finishCardRect);

            if (restartButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
            }
        }

        public void HideFinishPanel()
        {
            if (finishPanelRoot != null) finishPanelRoot.SetActive(false);
            if (inputHintsRoot != null) inputHintsRoot.SetActive(true);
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

            if (!hasStaleFinishHints
                && countdownRoot != null
                && finishPanelRoot != null
                && pausePanelRoot != null
                && telemetryPanelRoot != null
                && coinPanelRoot != null
                && coinCountText != null
                && progressPanelRoot != null
                && timerClockText != null
                && restartButton != null
                && resumeButton != null
                && inputHintsRow != null)
            {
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

                CreateTelemetryBox(rootRect);
                CreateCoinBox(rootRect);
                CreateTimerBox(rootRect);
                CreateProgressBox(rootRect);
                CreateCountdownBox(rootRect);
                CreateInputHintsBar(rootRect);
                CreatePausePanel(rootRect);
                CreateFinishPanel(rootRect);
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
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartButtonClicked);
                if (restartButton.onClick.GetPersistentEventCount() == 0)
                {
                    restartButton.onClick.AddListener(OnRestartButtonClicked);
                }
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
                if (resumeButton.onClick.GetPersistentEventCount() == 0)
                {
                    resumeButton.onClick.AddListener(OnResumeButtonClicked);
                }
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.RemoveListener(OnRestartButtonClicked);
                if (pauseRestartButton.onClick.GetPersistentEventCount() == 0)
                {
                    pauseRestartButton.onClick.AddListener(OnRestartButtonClicked);
                }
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

        void CreatePausePanel(RectTransform parent)
        {
            GameObject backdrop = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(parent, false);
            pausePanelRoot = backdrop;

            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = ScrimBg;

            RectTransform card = CreateBox("PauseCard", backdropRect,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(460f, 300f), PanelBg, GoldColor);
            pauseCardRect = card;

            RectTransform ribbon = CreateSolidBox("PauseHeaderRibbon", card, RedRibbonColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(-28f, 34f));

            CreateText("PauseBannerText", ribbon, "RACE PAUSED", 15, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            CreateText("PauseTitleText", card, "PAUSED", 42, FontStyle.Bold,
                TextWhite, TextAnchor.MiddleCenter, new Vector2(0f, 0.58f), new Vector2(1f, 0.82f),
                new Vector2(20f, 0f), new Vector2(-20f, 0f));

            resumeButton = CreateStyledButton("ResumeButton", card, "RESUME RACE",
                new Vector2(0.5f, 0.39f), new Vector2(290f, 54f), GoldColor, new Color(0.08f, 0.10f, 0.14f, 1f));

            pauseRestartButton = CreateStyledButton("PauseRestartButton", card, "RESTART RACE",
                new Vector2(0.5f, 0.17f), new Vector2(290f, 50f), InnerCardBg, TextWhite);

            backdrop.SetActive(false);
        }

        void CreateFinishPanel(RectTransform parent)
        {
            GameObject backdrop = new GameObject("FinishPanel", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(parent, false);
            finishPanelRoot = backdrop;

            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = ScrimBg;

            RectTransform card = CreateBox("FinishCard", backdropRect,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 430f), PanelBg, GoldColor);
            finishCardRect = card;

            RectTransform ribbon = CreateSolidBox("HeaderRibbon", card, RedRibbonColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(-28f, 36f));

            finishBannerText = CreateText("FinishBannerText", ribbon, "RACE COMPLETE", 15, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            finishTitleText = CreateText("FinishTitleText", card, "FINISH!", 50, FontStyle.Bold,
                GoldColor, TextAnchor.MiddleCenter, new Vector2(0f, 0.70f), new Vector2(1f, 0.88f),
                new Vector2(20f, 0f), new Vector2(-20f, 0f));

            finishRecordText = CreateText("FinishRecordText", card, "NEW BEST!", 15, FontStyle.Bold,
                GoGreenColor, TextAnchor.MiddleCenter, new Vector2(0f, 0.63f), new Vector2(1f, 0.70f),
                new Vector2(20f, 0f), new Vector2(-20f, 0f));

            RectTransform timeCard = CreateBox("CompletionTimeCard", card,
                new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(600f, 148f), InnerCardBg, KeycapBorder);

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

            restartButton = CreateStyledButton("RestartButton", card, "RESTART RACE",
                new Vector2(0.5f, 0.145f), new Vector2(290f, 60f), GoldColor, new Color(0.08f, 0.10f, 0.14f, 1f));
            restartButtonText = restartButton.GetComponentInChildren<Text>();

            backdrop.SetActive(false);
        }

        Button CreateStyledButton(string name, RectTransform parent, string label, Vector2 anchorPos, Vector2 size, Color bgColor, Color labelColor)
        {
            RectTransform btnRect = CreateBox(name, parent,
                anchorPos, anchorPos, new Vector2(0.5f, 0.5f),
                Vector2.zero, size, bgColor, ButtonBorder);

            Button btn = btnRect.gameObject.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.18f);
            cb.pressedColor = Color.Lerp(bgColor, Color.black, 0.18f);
            cb.selectedColor = Color.Lerp(bgColor, Color.white, 0.18f);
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
