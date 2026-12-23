using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OmTouk.Gameplay
{
    public partial class RaceCountdownFinishUI
    {
        static readonly Color HudGlass = new Color32(19, 34, 32, 236);
        static readonly Color HudSurface = new Color32(40, 58, 52, 244);
        static readonly Color HudStroke = new Color32(228, 196, 126, 98);
        static readonly Color HudGold = new Color32(244, 207, 129, 255);
        static readonly Color HudText = new Color32(246, 248, 244, 255);
        static readonly Color HudMuted = new Color32(184, 207, 198, 255);
        static readonly Color HudMint = new Color32(111, 231, 184, 255);
        static readonly Color HudMiss = new Color32(255, 154, 150, 255);
        static readonly Color HudTrack = new Color32(9, 22, 22, 246);
        static readonly Color HudPlayerRow = new Color32(86, 74, 43, 246);
        static readonly Color HudButtonDown = new Color32(118, 97, 53, 255);
        static readonly string[] CountdownDigits = { "", "1", "2", "3" };

        [System.Serializable]
        struct StandingCells
        {
            public Text place;
            public Text progress;
            public Image surface;
        }

        [System.Serializable]
        struct InputChip
        {
            public Text caption;
            public Text binding;
            public Image surface;
        }

        [SerializeField] GameObject gameplayHudRoot;
        [SerializeField] GameObject speedPanelRoot;
        [SerializeField] Text playerPlaceText;
        [SerializeField] StandingCells[] standingCells;
        [SerializeField] RectTransform goodZone;
        [SerializeField] RectTransform perfectZone;
        [SerializeField] Text coinTotalText;
        [SerializeField] InputChip[] inputChips;
        [SerializeField] GameObject recoveryNotice;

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
        int _shownSpeed = -1, _shownMaxSpeed = -1;
        PaddleGrade _shownGrade = (PaddleGrade)(-1);
        int _shownCombo = -1;
        bool _shownControl, _usingGamepad, _padWasSteering;
        float _recoveryUntil;
        Player_controller _zonesBoat;

        public bool HasGameplayHud => gameplayHudRoot != null && speedPanelRoot != null &&
            standingCells != null && standingCells.Length == 4 && inputChips != null && inputChips.Length == 4;

        public void RebuildGameplayHud()
        {
            var canvas = GetComponentInChildren<Canvas>(true);
            if (canvas == null) return;
            var parent = (RectTransform)canvas.transform;

            foreach (GameObject root in new[] { gameplayHudRoot, telemetryPanelRoot, coinPanelRoot,
                standingsPanelRoot, timerPanelRoot, progressPanelRoot, countdownRoot, inputHintsRoot })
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
            CreateInputHud(root);
            CreateCountdownHud(root);
            CreateRecoveryHud(root);
            _zonesBoat = null;
            _shownSpeed = _shownMaxSpeed = _shownPlayerPlace = -1;
            _shownCoursePercent = _shownCourseMeters = _shownCourseLength = -1;
            _lastCoinCount = -1;
            _shownBestTime = -1;
            _shownGrade = (PaddleGrade)(-1);
            _lastHintState = (RaceState)(-1);
            System.Array.Clear(_standingDisplay, 0, _standingDisplay.Length);
            ApplyInputHints(RaceState.Countdown);
        }

        RectTransform HudPanel(string label, RectTransform parent, Vector2 anchor, Vector2 pivot,
            Vector2 offset, Vector2 size, bool accent = false)
        {
            var box = CreateBox(label, parent, anchor, anchor, pivot, offset, size, HudGlass, HudStroke);
            box.GetComponent<Image>().raycastTarget = false;
            if (accent)
                HudBlock("Accent", box, HudGold, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(18f, -1f), new Vector2(44f, 2f));
            return box;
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
            var box = HudPanel("Standings", parent, Vector2.up, Vector2.up, new Vector2(32f, -28f), new Vector2(304f, 238f), true);
            standingsPanelRoot = box.gameObject;
            HudLabel("PositionLabel", box, "YOUR POSITION", 15, HudMuted, 18f, 12f, 154f, 23f);
            playerPlaceText = HudLabel("PlayerPosition", box, "—", 39, HudGold, 172f, 10f, 114f, 48f, TextAnchor.MiddleRight);
            HudLabel("StandingsLabel", box, "LIVE STANDINGS", 13, HudMuted, 18f, 34f, 154f, 24f);
            HudBlock("Rule", box, HudStroke, Vector2.up, Vector2.up, new Vector2(18f, -61f), new Vector2(268f, 1f));

            standingsRowTexts = new Text[4];
            standingCells = new StandingCells[4];
            for (int i = 0; i < standingCells.Length; i++)
            {
                var row = HudBlock($"RacerRow{i + 1}", box, HudSurface, Vector2.up, Vector2.up,
                    new Vector2(12f, -72f - i * 39f), new Vector2(280f, 34f));
                standingsRowTexts[i] = HudLabel("Racer", row, "", 18, HudText, 75f, 0f, 108f, 34f);
                standingCells[i] = new StandingCells
                {
                    place = HudLabel("Place", row, "", 17, HudMuted, 12f, 0f, 62f, 34f),
                    progress = HudLabel("Progress", row, "", 15, HudMuted, 181f, 0f, 85f, 34f, TextAnchor.MiddleRight),
                    surface = row.GetComponent<Image>()
                };
            }
            box.gameObject.SetActive(false);
        }

        public void UpdateStandingsDisplay(RaceState state, System.Collections.Generic.IReadOnlyList<RacerProgress> standings, float totalMeters)
        {
            if (!HasGameplayHud) return;
            bool visible = (state == RaceState.Racing || state == RaceState.Paused) && standings != null;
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
                    cell.surface.color = player ? HudPlayerRow : HudSurface;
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
            var box = HudPanel("Race Clock", parent, anchor, anchor, new Vector2(0f, -28f), new Vector2(378f, 130f), true);
            timerPanelRoot = box.gameObject;
            timerTitleText = HudLabel("State", box, "RACE TIME", 14, HudGold, 16f, 11f, 346f, 22f, TextAnchor.MiddleCenter);
            timerClockText = HudLabel("Clock", box, "00:00.00", 45, HudText, 16f, 27f, 346f, 55f, TextAnchor.MiddleCenter);
            timerBestText = HudLabel("BestTime", box, "BEST  --:--.--", 13, HudMuted, 16f, 11f, 346f, 22f, TextAnchor.MiddleRight);
            var progress = HudRect("Authorized Progress", box, 18f, 84f, 342f, 37f);
            progressPanelRoot = progress.gameObject;
            progressDistanceText = HudLabel("Distance", progress, "0 m", 14, HudMuted, 0f, 0f, 264f, 22f);
            progressPercentText = HudLabel("Percent", progress, "0%", 16, HudGold, 267f, 0f, 75f, 22f, TextAnchor.MiddleRight);
            var track = HudBlock("Progress Track", progress, HudTrack, Vector2.up, Vector2.up, new Vector2(0f, -26f), new Vector2(342f, 6f));
            progressFillImage = CreateFillBar("Progress Fill", track, HudGold);
        }

        void CreateCoinsHud(RectTransform parent)
        {
            var box = HudPanel("Coins", parent, Vector2.one, Vector2.one, new Vector2(-32f, -28f), new Vector2(192f, 72f), true);
            coinPanelRoot = box.gameObject;
            coinIconRect = HudRect("Coin Icon", box, 18f, 17f, 38f, 38f);
            coinIconRect.pivot = new Vector2(.5f, .5f);
            coinIconRect.anchoredPosition = new Vector2(37f, -36f);
            coinIconImage = coinIconRect.gameObject.AddComponent<Image>();
            coinIconImage.sprite = GetCoinIconSprite();
            coinIconImage.preserveAspect = true;
            coinIconImage.raycastTarget = false;
            HudLabel("CoinLabelText", box, "COINS", 14, HudGold, 68f, 10f, 100f, 23f);
            coinCountText = HudLabel("Collected", box, "00", 32, HudText, 68f, 25f, 60f, 43f);
            coinTotalText = HudLabel("Available", box, "", 17, HudMuted, 122f, 31f, 50f, 35f, TextAnchor.MiddleRight);
        }

        void CreateSpeedHud(RectTransform parent)
        {
            var box = HudPanel("Boat Speed", parent, Vector2.one, Vector2.one, new Vector2(-32f, -112f), new Vector2(192f, 80f));
            speedPanelRoot = box.gameObject;
            HudLabel("SpeedLabel", box, "SPEED", 14, HudMuted, 14f, 6f, 63f, 21f);
            speedMaxText = HudLabel("TopSpeed", box, "", 13, HudMuted, 76f, 6f, 102f, 21f, TextAnchor.MiddleRight);
            speedValueText = HudLabel("SpeedValue", box, "0.0 m/s", 29, HudText, 14f, 27f, 164f, 32f);
            var track = HudBlock("Speed Track", box, HudTrack, Vector2.up, Vector2.up, new Vector2(14f, -65f), new Vector2(164f, 5f));
            speedFillImage = CreateFillBar("Speed Fill", track, HudMint);
        }

        void CreateRhythmHud(RectTransform parent)
        {
            var anchor = new Vector2(.5f, 0f);
            var box = HudPanel("Paddle Rhythm", parent, anchor, anchor, new Vector2(0f, 28f), new Vector2(566f, 117f), true);
            telemetryPanelRoot = box.gameObject;
            HudLabel("RhythmTitle", box, "PADDLE RHYTHM", 17, HudText, 21f, 12f, 235f, 26f);
            rhythmFeedbackText = HudLabel("RhythmFeedback", box, "WAIT FOR GO", 20, HudMuted, 263f, 9f, 281f, 32f, TextAnchor.MiddleRight);
            var track = HudBlock("Timing Track", box, HudTrack, Vector2.up, Vector2.up, new Vector2(22f, -50f), new Vector2(522f, 24f));
            beatTrackRect = track;

            HudBlock("Track Center Line", track, HudStroke, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(522f, 2f));
            goodZone = HudBlock("Good Window", track, new Color32(121, 92, 46, 255), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(380f, 20f));
            perfectZone = HudBlock("Perfect Window", track, new Color32(52, 110, 91, 255), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(166f, 24f));
            foreach (float edge in new[] { 0f, 1f })
                HudBlock("Perfect Edge", perfectZone, HudMint, new Vector2(edge, .5f), new Vector2(.5f, .5f),
                    Vector2.zero, new Vector2(2f, 24f));
            HudBlock("Beat Target", track, HudGold, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(2f, 28f));
            beatMarkerRect = HudBlock("Timing Cursor", track, HudText, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(5f, 31f));
            var diamond = HudBlock("Cursor Diamond", beatMarkerRect, HudText, new Vector2(.5f, 1f), new Vector2(.5f, .5f),
                new Vector2(0f, 3f), new Vector2(9f, 9f));
            diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);

            HudLabel("GoodLegend", box, "•  GOOD WINDOW", 13, HudGold, 22f, 83f, 167f, 24f);
            HudLabel("PerfectLegend", box, "│  PERFECT WINDOW  │", 13, HudMint, 171f, 83f, 224f, 24f, TextAnchor.MiddleCenter);
            HudLabel("TimingGuide", box, "PADDLE AT CENTER", 13, HudMuted, 373f, 83f, 171f, 24f, TextAnchor.MiddleRight);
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
            var anchor = new Vector2(.5f, .64f);
            var box = HudPanel("Countdown", parent, anchor, new Vector2(.5f, .5f), Vector2.zero, new Vector2(154f, 132f), true);
            countdownRoot = box.gameObject;
            countdownBadgeRect = box;
            countdownBorderImage = box.Find("Accent").GetComponent<Image>();
            countdownNumberText = HudLabel("Count", box, "3", 62, HudGold, 10f, 10f, 134f, 82f, TextAnchor.MiddleCenter);
            countdownHintText = HudLabel("Prompt", box, "GET READY", 15, HudText, 10f, 91f, 134f, 25f, TextAnchor.MiddleCenter);
            countdownRoot.SetActive(false);
        }

        void CreateRecoveryHud(RectTransform parent)
        {
            var anchor = new Vector2(.5f, .73f);
            var box = HudPanel("Recovery Notice", parent, anchor, new Vector2(.5f, .5f), Vector2.zero, new Vector2(242f, 48f), true);
            recoveryNotice = box.gameObject;
            HudLabel("Notice", box, "BOAT RECOVERED", 17, HudText, 12f, 4f, 218f, 40f, TextAnchor.MiddleCenter);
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

        void CreateInputHud(RectTransform parent)
        {
            var anchor = new Vector2(1f, 0f);
            var box = HudPanel("Input Indicators", parent, anchor, anchor, new Vector2(-32f, 28f), new Vector2(286f, 117f));
            inputHintsRoot = box.gameObject;
            inputHintsRow = box;
            inputChips = new InputChip[4];
            for (int i = 0; i < inputChips.Length; i++)
            {
                var chip = HudBlock($"Input{i + 1}", box, HudSurface, Vector2.up, Vector2.up,
                    new Vector2(12f + i % 2 * 134f, -12f - i / 2 * 49f), new Vector2(128f, 43f));
                inputChips[i] = new InputChip
                {
                    caption = HudLabel("Action", chip, "", 12, HudMuted, 10f, 3f, 108f, 16f),
                    binding = HudLabel("Binding", chip, "", 16, HudText, 10f, 18f, 108f, 22f),
                    surface = chip.GetComponent<Image>()
                };
                Text binding = inputChips[i].binding;
                binding.resizeTextForBestFit = true;
                binding.resizeTextMinSize = 11;
                binding.resizeTextMaxSize = 16;
                binding.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        void ApplyInputHints(RaceState state)
        {
            if (inputChips == null || (_lastHintState == state && inputHintsRow != null)) return;
            _lastHintState = state;

            bool paused = state == RaceState.Paused;
            bool finished = state == RaceState.Finished;
            SetInputChip(0, "STEER", SteeringLabel(), !paused && !finished);
            SetInputChip(1, "PADDLE", BindingLabel(playerBoat?.HudPaddleAction, _usingGamepad ? PadName(Gamepad.current?.buttonSouth, "South") : "Space"),
                !paused && !finished);
            SetInputChip(2, paused ? "RESUME" : "PAUSE",
                BindingLabel(playerBoat?.HudPauseAction, _usingGamepad ? PadName(Gamepad.current?.startButton, "Start") : "Esc"), !finished);
            bool gamepadReset = _usingGamepad && !paused && playerBoat != null && playerBoat.HudResetEnabled;
            string reset = !_usingGamepad ? (finished ? "R / Enter" : "R") : finished ?
                PadName(Gamepad.current?.buttonSouth, "South") : gamepadReset ?
                BindingLabel(playerBoat?.HudResetAction, PadName(Gamepad.current?.selectButton, "Select")) : "R (keyboard)";
            SetInputChip(3, "RESTART", reset, true);
            ((RectTransform)inputHintsRoot.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, paused ? 67f : 117f);
            for (int i = 2; i < inputChips.Length; i++)
                inputChips[i].surface.rectTransform.anchoredPosition = new Vector2(12f + i % 2 * 134f, paused ? -12f : -61f);

            _activeHintSummary = string.Empty;
            foreach (var chip in inputChips)
            {
                if (!chip.surface.gameObject.activeSelf) continue;
                if (_activeHintSummary.Length > 0) _activeHintSummary += "  |  ";
                _activeHintSummary += $"[{chip.binding.text}] {chip.caption.text}";
            }
        }

        void SetInputChip(int index, string caption, string binding, bool visible)
        {
            var chip = inputChips[index];
            chip.caption.text = caption;
            chip.binding.text = binding;
            chip.surface.color = HudSurface;
            chip.surface.gameObject.SetActive(visible);
        }

        string SteeringLabel() => BindingLabel(playerBoat?.HudSteerAction, _usingGamepad ? "Left Stick" : "A/D  ·  ←/→");

        static string PadName(InputControl control, string fallback) =>
            control == null || string.IsNullOrEmpty(control.shortDisplayName) ? control?.displayName ?? fallback : control.shortDisplayName;

        string BindingLabel(InputAction action, string fallback)
        {
            if (action == null) return fallback;
            foreach (InputControl control in action.controls)
            {
                if (_usingGamepad ? control.device is not Gamepad : control.device is not Keyboard) continue;
                int index = action.GetBindingIndexForControl(control);
                if (index < 0) continue;
                while (index > 0 && action.bindings[index].isPartOfComposite) index--;
                return action.GetBindingDisplayString(index);
            }
            return "—";
        }

        void UpdateInputDisplay(RaceState state)
        {
            if (inputChips == null || playerBoat == null) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool keySteer = kb != null && (kb.aKey.isPressed || kb.dKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed);
            bool keyPaddle = kb != null && kb.spaceKey.isPressed;
            bool keyPause = kb != null && kb.escapeKey.isPressed;
            bool keyReset = kb != null && (kb.rKey.isPressed || (state == RaceState.Finished && (kb.enterKey.isPressed || kb.numpadEnterKey.isPressed)));
            bool padSteer = pad != null && Mathf.Abs(pad.leftStick.x.ReadValue()) > .15f;
            bool padPaddle = pad != null && pad.buttonSouth.isPressed;
            bool padPause = pad != null && pad.startButton.isPressed;
            bool padReset = pad != null && pad.selectButton.isPressed;
            bool usePad = _usingGamepad;
            bool keyEdge = kb != null && (kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame ||
                kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame ||
                kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame ||
                kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            bool padEdge = pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame ||
                pad.selectButton.wasPressedThisFrame || (padSteer && !_padWasSteering));
            _padWasSteering = padSteer;
            if (keyEdge) usePad = false;
            else if (padEdge) usePad = true;

            InputAction active = playerBoat.HudPaddleAction;
            if (active?.WasPerformedThisFrame() != true) active = playerBoat.HudSteerAction;
            if (active?.WasPerformedThisFrame() != true) active = playerBoat.HudPauseAction;
            if (active?.WasPerformedThisFrame() != true) active = playerBoat.HudResetAction;
            if (active?.WasPerformedThisFrame() == true && active.activeControl?.device is Keyboard or Gamepad)
                usePad = active.activeControl.device is Gamepad;

            if (_usingGamepad != usePad)
            {
                _usingGamepad = usePad;
                _lastHintState = (RaceState)(-1);
            }
            ApplyInputHints(state);

            SetInputPressed(0, playerBoat.HudSteerAction != null ? Mathf.Abs(playerBoat.HudSteerAction.ReadValue<float>()) > .15f : usePad ? padSteer : keySteer);
            SetInputPressed(1, playerBoat.HudPaddleAction?.IsPressed() ?? (usePad ? padPaddle : keyPaddle));
            SetInputPressed(2, playerBoat.HudPauseAction?.IsPressed() ?? (usePad ? padPause : keyPause));
            bool restartPressed = usePad && state != RaceState.Paused && playerBoat.HudResetEnabled
                ? (state == RaceState.Finished ? padPaddle : playerBoat.HudResetAction?.IsPressed() ?? padReset)
                : keyReset;
            SetInputPressed(3, restartPressed);
        }

        void SetInputPressed(int index, bool pressed)
        {
            var chip = inputChips[index];
            chip.surface.color = pressed ? HudButtonDown : HudSurface;
            chip.binding.color = pressed ? HudGold : HudText;
        }
    }
}
