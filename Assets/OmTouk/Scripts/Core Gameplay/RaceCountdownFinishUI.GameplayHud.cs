using OmTouk.UI;
using UnityEngine;
using UnityEngine.UI;

namespace OmTouk.Gameplay
{
    public partial class RaceCountdownFinishUI
    {
        static readonly Color HudStroke = FestivalUi.GoldEdge;
        static readonly Color HudGold = FestivalUi.Gold;
        static readonly Color HudText = FestivalUi.Ivory;
        static readonly Color HudMuted = FestivalUi.MutedIvory;
        static readonly Color HudMint = FestivalUi.Success;
        static readonly Color HudMiss = FestivalUi.Warning;
        static readonly Color HudTrack = FestivalUi.Track;
        static readonly string[] CountdownDigits = { "", "1", "2", "3" };

        [System.Serializable]
        struct StandingCells
        {
            public Text place;
            public Text progress;
            public Image surface;
        }

        [SerializeField] GameObject gameplayHudRoot;
        [SerializeField] GameObject speedPanelRoot;
        [SerializeField] Text playerPlaceText;
        [SerializeField] StandingCells[] standingCells;
        [SerializeField] RectTransform goodZone;
        [SerializeField] RectTransform perfectZone;
        [SerializeField] Text coinTotalText;
        [SerializeField] GameObject recoveryNotice;
        [SerializeField] Image boostFillImage;
        [SerializeField] Text boostValueText;
        [SerializeField] GameObject practiceFreezeDimmer;
        [SerializeField] GameObject practiceGuideRoot;
        [SerializeField] Text practiceGuideStepText;
        [SerializeField] Text practiceGuideTitleText;
        [SerializeField] Text practiceGuideText;
        [SerializeField] Text practiceGuideHintText;

        struct StandingDisplay
        {
            public bool initialized;
            public int racerId;
            public int place;
            public int progress;
            public bool finished;
        }

        readonly StandingDisplay[] _standingDisplay = new StandingDisplay[4];
        int _shownPlayerPlace = -1;
        int _shownCoursePercent = -1, _shownCourseMeters = -1, _shownCourseLength = -1;
        float _shownBestTime = -1f;
        int _shownClockHundredths = int.MinValue;
        int _shownSpeed = -1, _shownMaxSpeed = -1;
        PaddleGrade _shownGrade = (PaddleGrade)(-1);
        int _shownCombo = -1;
        bool _shownControl;
        float _recoveryUntil;
        Player_controller _zonesBoat;

        public bool HasGameplayHud => gameplayHudRoot != null && speedPanelRoot != null &&
            standingCells != null && standingCells.Length == 4
            && boostFillImage != null && boostValueText != null
            && practiceFreezeDimmer != null
            && practiceGuideRoot != null && practiceGuideText != null
            && practiceGuideStepText != null && practiceGuideTitleText != null
            && practiceGuideHintText != null;

        public void RebuildGameplayHud()
        {
            var canvas = GetComponentInChildren<Canvas>(true);
            if (canvas == null) return;
            var parent = (RectTransform)canvas.transform;

            foreach (GameObject root in new[] { gameplayHudRoot, telemetryPanelRoot, coinPanelRoot,
                standingsPanelRoot, timerPanelRoot, progressPanelRoot, countdownRoot, practiceGuideRoot })
            {
                if (root == null || root.transform.parent != parent) continue;
                root.SetActive(false);
                if (Application.isPlaying) Destroy(root);
                else DestroyImmediate(root);
            }

            CreateGameplayHud(parent);
        }

        void CreateGameplayHud(RectTransform parent)
        {
            var root = new GameObject("Gameplay HUD", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.SetAsFirstSibling();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            gameplayHudRoot = root.gameObject;

            CreateStandingsHud(root);
            CreateTimeHud(root);
            CreateCoinsHud(root);
            CreateSpeedHud(root);
            CreateRhythmHud(root);
            CreatePracticeGuide(root);
            CreateCountdownHud(root);
            CreateRecoveryHud(root);
            _zonesBoat = null;
            _shownSpeed = _shownMaxSpeed = _shownPlayerPlace = -1;
            _shownCoursePercent = _shownCourseMeters = _shownCourseLength = -1;
            _lastCoinCount = -1;
            _shownBestTime = -1;
            _shownGrade = (PaddleGrade)(-1);
            System.Array.Clear(_standingDisplay, 0, _standingDisplay.Length);
        }

        static RectTransform HudPanel(string label, RectTransform parent, Vector2 anchor, Vector2 pivot,
            Vector2 offset, Vector2 size, Color fill, FestivalMark.Shape shape = FestivalMark.Shape.Instrument)
        {
            var box = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(parent, false);
            SetFrame(box, anchor, pivot, offset, size);
            var surface = FestivalUi.Mark(box, "Surface silhouette", shape, fill);
            FestivalUi.Stretch(surface.rectTransform);
            return box;
        }

        Text HudDisplay(Text label)
        {
            if (festivalDisplayFont != null)
            {
                label.font = festivalDisplayFont;
                label.fontStyle = FontStyle.Normal;
            }
            return label;
        }

        static RectTransform HudRect(string name, RectTransform parent, float x, float top, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        static Text HudLabel(string name, RectTransform parent, string initial, int size, Color color,
            float x, float top, float width, float height, TextAnchor align = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Bold)
        {
            var text = CreateText(name, parent, initial, size, style, color, align,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -top - height), new Vector2(x + width, -top));
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.GetComponent<Shadow>().effectDistance = new Vector2(0f, -1f);
            return text;
        }

        static RectTransform HudBlock(string name, RectTransform parent, Color color, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size)
        {
            var rect = CreateSolidBox(name, parent, color, anchor, anchor, pivot, position, size);
            rect.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        void CreateStandingsHud(RectTransform parent)
        {
            var box = HudPanel("Standings", parent, Vector2.up, Vector2.up, new Vector2(34f, -24f),
                new Vector2(252f, 195f), Color.white, FestivalMark.Shape.StandingsScroll);
            standingsPanelRoot = box.gameObject;
            HudLabel("StandingsLabel", box, "LIVE STANDINGS", 15, HudGold, 27f, 32f, 141f, 20f);
            HudLabel("PositionLabel", box, "YOUR POSITION", 13, HudMuted, 27f, 51f, 132f, 19f);
            playerPlaceText = HudDisplay(HudLabel("PlayerPosition", box, "—", 34, HudGold,
                154f, 29f, 69f, 42f, TextAnchor.MiddleRight));
            HudBlock("Gold rule", box, HudStroke, Vector2.up, Vector2.up, new Vector2(26f, -73f), new Vector2(197f, 1f));

            standingsRowTexts = new Text[4];
            standingCells = new StandingCells[4];
            for (int i = 0; i < standingCells.Length; i++)
            {
                var row = HudBlock($"RacerRow{i + 1}", box, Color.clear, Vector2.up, Vector2.up,
                    new Vector2(25f, -78f - i * 26f), new Vector2(199f, 25f));
                standingsRowTexts[i] = HudLabel("Racer", row, "", 16, HudText, 51f, 0f, 87f, 25f);
                standingCells[i] = new StandingCells
                {
                    place = HudDisplay(HudLabel("Place", row, "", 18, HudMuted, 7f, 0f, 44f, 25f)),
                    progress = HudLabel("Progress", row, "", 14, HudMuted, 128f, 0f, 64f, 25f, TextAnchor.MiddleRight),
                    surface = row.GetComponent<Image>()
                };
                if (i < standingCells.Length - 1)
                    HudBlock("Row rule", row, HudStroke * new Color(1f, 1f, 1f, .32f),
                        Vector2.up, Vector2.up, new Vector2(4f, -24f), new Vector2(191f, 1f));
            }
            box.gameObject.SetActive(false);
        }

        public void UpdateStandingsDisplay(RaceState state, System.Collections.Generic.IReadOnlyList<RacerProgress> standings, float totalMeters)
        {
            if (!HasGameplayHud) return;
            bool visible = (state == RaceState.Racing || state == RaceState.Paused) && standings != null
                && (raceManager == null || !raceManager.IsPracticeMode);
            standingsPanelRoot.SetActive(visible);
            if (!visible) return;

            float safeTotal = Mathf.Max(1f, totalMeters);
            for (int i = 0; i < standingCells.Length; i++)
            {
                var cell = standingCells[i];
                bool occupied = i < standings.Count;
                cell.surface.gameObject.SetActive(occupied);
                if (!occupied) continue;

                RacerProgress racer = standings[i];
                int place = racer.HasFinished ? racer.FinishPosition : i + 1;
                int progress = Mathf.RoundToInt(Mathf.Clamp01(racer.DistanceCoveredMeters / safeTotal) * 100f);
                bool player = racer.Boat == playerBoat;
                if (player && _shownPlayerPlace != place)
                {
                    _shownPlayerPlace = place;
                    playerPlaceText.text = FormatPlacement(place);
                }
                ref StandingDisplay shown = ref _standingDisplay[i];
                bool changedRacer = !shown.initialized || shown.racerId != racer.RacerId;
                if (changedRacer)
                {
                    standingsRowTexts[i].text = GetRacerDisplayName(racer);
                    standingsRowTexts[i].color = cell.place.color = player ? HudGold : HudText;
                    cell.surface.color = player ? FestivalUi.HeritageRed : Color.clear;
                }
                if (shown.place != place) cell.place.text = FormatPlacement(place);
                if (shown.progress != progress || shown.finished != racer.HasFinished || changedRacer)
                {
                    cell.progress.text = racer.HasFinished ? "FINISHED" : $"{progress}%";
                    cell.progress.color = racer.HasFinished ? HudMint : player ? HudGold : HudMuted;
                }
                shown = new StandingDisplay { initialized = true, racerId = racer.RacerId, place = place, progress = progress, finished = racer.HasFinished };
            }
        }

        void CreateTimeHud(RectTransform parent)
        {
            var anchor = new Vector2(.5f, 1f);
            var box = HudPanel("Race Clock", parent, anchor, anchor, new Vector2(0f, -22f),
                new Vector2(454f, 135f), Color.white, FestivalMark.Shape.TimerScroll);
            timerPanelRoot = box.gameObject;
            timerTitleText = HudLabel("State", box, "RACE TIME", 15, HudGold, 33f, 19f, 374f, 21f);
            _shownClockHundredths = int.MinValue;
            timerClockText = HudDisplay(HudLabel("Clock", box, "00:00.00", 53, HudText, 30f, 35f, 268f, 55f));
            timerBestText = HudLabel("BestTime", box, "BEST  --:--.--", 14, HudMuted, 280f, 48f, 125f, 31f, TextAnchor.MiddleRight);
            var progress = HudRect("Authorized Progress", box, 33f, 87f, 372f, 33f);
            progressPanelRoot = progress.gameObject;
            progressDistanceText = HudLabel("Distance", progress, "0 m", 14, HudMuted, 0f, 0f, 272f, 18f);
            progressPercentText = HudLabel("Percent", progress, "0%", 16, HudGold, 292f, 0f, 80f, 18f, TextAnchor.MiddleRight);
            var track = HudBlock("Progress Track", progress, HudTrack, Vector2.up, Vector2.up, new Vector2(0f, -22f), new Vector2(372f, 4f));
            progressFillImage = CreateFillBar("Progress Fill", track, HudGold);
        }

        void CreateCoinsHud(RectTransform parent)
        {
            var box = HudPanel("Coins", parent, Vector2.one, Vector2.one, new Vector2(-35f, -27f), new Vector2(238f, 153f), Color.white, FestivalMark.Shape.LacquerPlaque);
            coinPanelRoot = box.gameObject;
            coinIconRect = HudRect("Coin mark", box, 24f, 19f, 26f, 26f);
            coinIconRect.pivot = new Vector2(.5f, .5f);
            coinIconRect.anchoredPosition = new Vector2(37f, -32f);
            coinIconImage = coinIconRect.gameObject.AddComponent<Image>();
            coinIconImage.sprite = GetCoinIconSprite();
            coinIconImage.preserveAspect = true;
            coinIconImage.raycastTarget = false;
            HudLabel("CoinLabelText", box, "COINS", 15, HudGold, 62f, 7f, 110f, 18f);
            coinCountText = HudDisplay(HudLabel("Collected", box, "00", 35, HudText, 62f, 24f, 100f, 35f));
            coinTotalText = HudLabel("Available", box, "", 16, HudMuted, 155f, 26f, 53f, 30f, TextAnchor.MiddleRight);
            HudBlock("Telemetry rule", box, HudStroke, Vector2.up, Vector2.up, new Vector2(23f, -64f), new Vector2(185f, 1f));
        }

        void CreateSpeedHud(RectTransform parent)
        {
            var box = new GameObject("Boat Speed", typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(parent, false);
            SetFrame(box, Vector2.one, Vector2.one, new Vector2(-35f, -97f), new Vector2(238f, 83f));
            speedPanelRoot = box.gameObject;
            var mark = FestivalUi.Mark(box, "Speed mark", FestivalMark.Shape.Speed, HudGold);
            Place(mark.rectTransform, 23f, 9f, 34f, 21f);
            HudLabel("SpeedLabel", box, "SPEED", 15, HudMuted, 62f, 7f, 70f, 21f);
            speedMaxText = HudLabel("TopSpeed", box, "", 13, HudMuted, 142f, 7f, 68f, 21f, TextAnchor.MiddleRight);
            speedValueText = HudDisplay(HudLabel("SpeedValue", box, "0.0 m/s", 36, HudText, 23f, 27f, 188f, 37f));
            var track = HudBlock("Speed Track", box, HudTrack, Vector2.up, Vector2.up, new Vector2(24f, -67f), new Vector2(184f, 4f));
            speedFillImage = CreateFillBar("Speed Fill", track, HudGold);
        }

        void CreateRhythmHud(RectTransform parent)
        {
            var anchor = new Vector2(.5f, 0f);
            var boat = HudPanel("Paddle Rhythm", parent, anchor, anchor, new Vector2(0f, 27f),
                new Vector2(620f, 138f), Color.white, FestivalMark.Shape.DragonRhythm);
            telemetryPanelRoot = boat.gameObject;
            var box = HudRect("Rhythm instruments", boat, 58f, 16f, 512f, 110f);
            HudLabel("RhythmTitle", box, "PADDLE RHYTHM", 15, HudGold, 17f, 6f, 212f, 23f);
            rhythmFeedbackText = HudLabel("RhythmFeedback", box, "WAIT FOR GO", 17, HudMuted, 267f, 4f, 220f, 27f, TextAnchor.MiddleRight);
            var track = HudBlock("Timing Track", box, HudTrack, Vector2.up, Vector2.up, new Vector2(24f, -38f), new Vector2(464f, 17f));
            beatTrackRect = track;

            HudBlock("Track Center Line", track, HudStroke, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(464f, 1f));
            goodZone = HudBlock("Good Window", track, new Color32(121, 92, 46, 255), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(340f, 14f));
            perfectZone = HudBlock("Perfect Window", track, new Color32(52, 110, 91, 255), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(152f, 17f));
            foreach (float edge in new[] { 0f, 1f })
                HudBlock("Perfect Edge", perfectZone, HudMint, new Vector2(edge, .5f), new Vector2(.5f, .5f),
                    Vector2.zero, new Vector2(2f, 17f));
            HudBlock("Beat Target", track, HudGold, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(2f, 21f));
            beatMarkerRect = HudBlock("Timing Cursor", track, HudText, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(4f, 24f));
            var diamond = HudBlock("Cursor Diamond", beatMarkerRect, HudText, new Vector2(.5f, 1f), new Vector2(.5f, .5f),
                new Vector2(0f, 2f), new Vector2(7f, 7f));
            diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);

            HudLabel("GoodLegend", box, "GOOD", 14, HudGold, 24f, 62f, 106f, 20f);
            HudLabel("PerfectLegend", box, "PERFECT", 14, HudMint, 146f, 62f, 220f, 20f, TextAnchor.MiddleCenter);
            HudLabel("TimingGuide", box, "PADDLE AT CENTER", 13, HudMuted, 349f, 62f, 139f, 20f, TextAnchor.MiddleRight);
            HudLabel("BoostLabel", box, "BOOST", 12, HudMuted, 24f, 84f, 55f, 16f);
            var boostTrack = HudBlock("Boost Track", box, HudTrack, Vector2.up, Vector2.up,
                new Vector2(82f, -91f), new Vector2(356f, 6f));
            boostFillImage = CreateFillBar("Boost Fill", boostTrack, HudMint);
            boostValueText = HudLabel("Boost Amount", box, "0%", 12, HudText, 451f, 82f, 45f, 18f, TextAnchor.MiddleRight);
        }

        void CreatePracticeGuide(RectTransform parent)
        {
            var dimmerGo = new GameObject("Practice Freeze Dimmer", typeof(RectTransform), typeof(Image));
            dimmerGo.transform.SetParent(parent, false);
            var dimmerRect = dimmerGo.GetComponent<RectTransform>();
            FestivalUi.Stretch(dimmerRect);
            var dimmerImage = dimmerGo.GetComponent<Image>();
            dimmerImage.color = new Color(0f, 0f, 0f, 0.58f);
            dimmerImage.raycastTarget = false;
            practiceFreezeDimmer = dimmerGo;
            practiceFreezeDimmer.SetActive(false);

            var anchor = new Vector2(.5f, 1f);
            var box = HudPanel("Practice Guide", parent, anchor, anchor, new Vector2(0f, -22f),
                new Vector2(680f, 148f), Color.white, FestivalMark.Shape.LacquerPlaque);
            practiceGuideRoot = box.gameObject;

            HudLabel("Practice Guide Header", box, "PRACTICE TUTORIAL", 14, HudGold, 30f, 15f, 260f, 20f);
            practiceGuideStepText = HudLabel("Practice Guide Step", box, "STEP 1/5", 15, HudGold,
                470f, 15f, 180f, 20f, TextAnchor.MiddleRight);
            HudBlock("Practice Guide Rule", box, HudStroke, Vector2.up, Vector2.up,
                new Vector2(30f, -40f), new Vector2(620f, 1f));

            practiceGuideTitleText = HudDisplay(HudLabel("Practice Guide Title", box, "STEER LEFT", 26, HudText,
                30f, 45f, 620f, 32f));
            practiceGuideText = HudLabel("Practice Guide Text", box, "", 19, HudText,
                30f, 79f, 620f, 32f);
            practiceGuideText.fontStyle = FontStyle.Normal;
            practiceGuideText.horizontalOverflow = HorizontalWrapMode.Wrap;
            practiceGuideText.verticalOverflow = VerticalWrapMode.Overflow;

            practiceGuideHintText = HudLabel("Practice Guide Hint", box, "", 15, HudGold,
                30f, 114f, 620f, 22f);
            practiceGuideHintText.fontStyle = FontStyle.Bold;
            practiceGuideHintText.horizontalOverflow = HorizontalWrapMode.Wrap;

            practiceGuideRoot.SetActive(false);
        }

        public void UpdateBoatTelemetry()
        {
            if (playerBoat == null)
            {
                playerBoat = raceManager != null && raceManager.playerBoat != null ? raceManager.playerBoat : Player_controller.FindPlayerBoat();
                SubscribeBoatEvents();
            }
            if (playerBoat == null || !HasGameplayHud) return;

            BoatHudData hud = playerBoat.HudData;
            int speed = Mathf.RoundToInt(Mathf.Max(0f, hud.ForwardSpeed) * 10f);
            int maxSpeed = Mathf.RoundToInt(hud.MaxSpeed * 10f);
            if (_shownSpeed != speed)
            {
                _shownSpeed = speed;
                speedValueText.text = $"{speed * .1f:F1} m/s";
            }
            if (_shownMaxSpeed != maxSpeed)
            {
                _shownMaxSpeed = maxSpeed;
                speedMaxText.text = $"MAX {maxSpeed * .1f:F1}";
            }
            speedFillImage.fillAmount = Mathf.Clamp01(hud.NormalizedSpeed);
            float boostRatio = playerBoat.MaxSpeed > 0.01f
                ? Mathf.Clamp01(playerBoat.CurrentBoost / (playerBoat.MaxSpeed * 0.65f))
                : 0f;
            boostFillImage.fillAmount = boostRatio;
            boostValueText.text = $"{Mathf.RoundToInt(boostRatio * 100f)}%";
            float span = Mathf.Max(1f, beatTrackRect.rect.width * .5f - 8f);
            if (_zonesBoat != playerBoat)
            {
                _zonesBoat = playerBoat;
                goodZone.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Clamp01(playerBoat.HudGoodWindow * 2f) * span * 2f);
                perfectZone.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Clamp01(playerBoat.HudPerfectWindow * 2f) * span * 2f);
            }
            float centered = hud.BeatPhase <= .5f ? hud.BeatPhase : hud.BeatPhase - 1f;
            beatMarkerRect.anchoredPosition = new Vector2(centered * 2f * span, 0f);

            PaddleGrade grade = _gradeTimer > 0f ? _recentGrade : PaddleGrade.None;
            if (_shownGrade == grade && _shownCombo == _recentCombo && _shownControl == hud.ControlEnabled) return;
            _shownGrade = grade;
            _shownCombo = _recentCombo;
            _shownControl = hud.ControlEnabled;
            rhythmFeedbackText.text = grade switch
            {
                PaddleGrade.Perfect => $"PERFECT   ×{_recentCombo}",
                PaddleGrade.Good => $"GOOD   ×{_recentCombo}",
                PaddleGrade.Miss => "MISS",
                _ => hud.ControlEnabled ? string.Empty : "WAIT FOR GO"
            };
            rhythmFeedbackText.color = grade switch
            {
                PaddleGrade.Perfect => HudMint,
                PaddleGrade.Good => HudGold,
                PaddleGrade.Miss => HudMiss,
                _ => HudMuted
            };
        }

        void CreateCountdownHud(RectTransform parent)
        {
            var anchor = new Vector2(.5f, .65f);
            var box = HudPanel("Countdown", parent, anchor, new Vector2(.5f, .5f), Vector2.zero, new Vector2(286f, 172f), Color.white, FestivalMark.Shape.LacquerPlaque);
            countdownRoot = box.gameObject;
            countdownBadgeRect = box;
            var trim = FestivalUi.Mark(box, "Woven trim", FestivalMark.Shape.Weave, HudGold);
            Place(trim.rectTransform, 99f, 19f, 80f, 12f);
            countdownNumberText = HudDisplay(HudLabel("Count", box, "3", 86, HudGold, 24f, 31f, 235f, 99f, TextAnchor.MiddleCenter));
            countdownHintText = HudLabel("Prompt", box, "GET READY", 18, HudText, 25f, 130f, 230f, 30f, TextAnchor.MiddleCenter);
            countdownRoot.SetActive(false);
        }

        void CreateRecoveryHud(RectTransform parent)
        {
            var anchor = new Vector2(.5f, .74f);
            var box = HudPanel("Recovery Notice", parent, anchor, new Vector2(.5f, .5f), Vector2.zero, new Vector2(282f, 45f), FestivalUi.DarkWood);
            recoveryNotice = box.gameObject;
            FestivalUi.AddReveal(recoveryNotice);
            var paddle = FestivalUi.Mark(box, "Recovery paddle", FestivalMark.Shape.Paddle, HudGold);
            Place(paddle.rectTransform, 22f, 12f, 22f, 22f);
            HudLabel("Notice", box, "BOAT RECOVERED", 18, HudText, 56f, 2f, 202f, 41f);
            recoveryNotice.SetActive(false);
        }

        internal void ShowRecoveryNotification(float until)
        {
            if (recoveryNotice == null) return;
            _recoveryUntil = until;
            recoveryNotice.SetActive(true);
        }

        internal void HideRecoveryNotification()
        {
            if (recoveryNotice != null) recoveryNotice.SetActive(false);
        }

        public string PracticeStepLabel => practiceGuideStepText != null ? practiceGuideStepText.text : string.Empty;
        public string PracticeTitleLabel => practiceGuideTitleText != null ? practiceGuideTitleText.text : string.Empty;
        public string PracticeInstructionLabel => practiceGuideText != null ? practiceGuideText.text : string.Empty;
        public string PracticeHintLabel => practiceGuideHintText != null ? practiceGuideHintText.text : string.Empty;
        public bool IsPracticeGuideVisible => practiceGuideRoot != null && practiceGuideRoot.activeSelf;

        internal void ResetPracticeGuide()
        {
            _shownBestTime = -1f;
            if (practiceFreezeDimmer != null) practiceFreezeDimmer.SetActive(false);
            if (practiceGuideRoot != null) practiceGuideRoot.SetActive(false);
        }

        void UpdatePracticeGuide()
        {
            if (practiceGuideRoot == null) return;
            bool inPractice = raceManager != null && raceManager.IsPracticeMode
                && (raceManager.CurrentState == RaceState.Countdown || raceManager.CurrentState == RaceState.Racing);
            PracticeTutorialController tutorial = raceManager != null ? raceManager.PracticeTutorial : null;
            PracticeTutorialView view = inPractice && tutorial != null ? tutorial.CurrentView : default;

            bool showDimmer = view.IsVisible && view.IsFrozenPrompt && !IsPausePanelVisible;
            if (practiceFreezeDimmer != null)
            {
                practiceFreezeDimmer.SetActive(showDimmer);
                if (showDimmer && practiceFreezeDimmer.transform.parent == practiceGuideRoot.transform.parent)
                {
                    int guideIndex = practiceGuideRoot.transform.GetSiblingIndex();
                    int dimmerIndex = practiceFreezeDimmer.transform.GetSiblingIndex();
                    if (dimmerIndex != guideIndex - 1)
                    {
                        practiceGuideRoot.transform.SetAsLastSibling();
                        practiceFreezeDimmer.transform.SetSiblingIndex(practiceGuideRoot.transform.GetSiblingIndex());
                    }
                }
            }

            practiceGuideRoot.SetActive(view.IsVisible);
            if (!view.IsVisible) return;

            if (practiceGuideStepText != null) practiceGuideStepText.text = view.ProgressLabel;
            if (practiceGuideTitleText != null) practiceGuideTitleText.text = view.Title;
            if (practiceGuideText != null) practiceGuideText.text = view.Instruction;
            if (practiceGuideHintText != null)
            {
                practiceGuideHintText.text = view.InputHint;
                practiceGuideHintText.color = view.IsFrozenPrompt ? HudGold : HudMint;
            }
        }
    }
}
