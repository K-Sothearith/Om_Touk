using OmTouk.UI;
using UnityEngine;
using UnityEngine.UI;

namespace OmTouk.Gameplay
{
    public partial class RaceCountdownFinishUI
    {
        [SerializeField] Font festivalDisplayFont;
        bool _festivalThemeApplied;
        Text _finishPlacement;
        FestivalMark _finishCoinMark;
        PersonalRecordTexts _personalRecordValues;
        PersonalRecordTexts _finishRecordValues;
        RecentRunTexts[] _personalRecentCards;
        RecentRunTexts[] _finishRecentCards;
        Text _personalRecentEmptyText;
        Text _finishRecentEmptyText;
        const int VisibleRecentRunCount = 3;
        static readonly Color TitleDarkBrown = new Color32(56, 26, 12, 255);
        static readonly Color TitleGoldBorder = new Color32(252, 207, 25, 128);
        static readonly Color ResultsRowTint = new Color(0.24f, 0.165f, 0.133f, .23f);

        struct PersonalRecordTexts
        {
            public Text bestTime;
            public Text lastTime;
            public Text lastPosition;
            public Text racesCompleted;
            public Text totalCoins;

            public bool IsReady => bestTime != null && lastTime != null
                && lastPosition != null && racesCompleted != null && totalCoins != null;
        }

        struct RecentRunTexts
        {
            public GameObject root;
            public FestivalMark surface;
            public Text runNumber;
            public Text position;
            public Text time;
            public Text badge;
            public Text coins;
            public FestivalMark coinMark;

            public bool IsReady => root != null && runNumber != null && position != null
                && time != null && badge != null && coins != null;
        }

        void ApplyFestivalTheme(Canvas canvas)
        {
            if (_festivalThemeApplied) return;
            _festivalThemeApplied = true;

            // Expand keeps the authored minimum canvas area across desktop aspect ratios.
            if (canvas != null && canvas.TryGetComponent(out CanvasScaler scaler))
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            StyleMainMenu();
            BuildPersonalRecordsPanel((RectTransform)canvas.transform);
            StylePauseMenu();
            StyleFinishPanel();

            foreach (var (button, caption) in new[]
            {
                (playButton, "Play"), (practiceButton, "Practice"), (quitButton, "Quit"),
                (_personalRecordsButton, "Personal Records"), (_recordsBackButton, "Main Menu"),
                (resumeButton, "Resume Race"), (pauseRestartButton, "Restart Race"),
                (pausePracticeButton, "Practice"), (pauseMainMenuButton, "Main Menu"),
                (restartButton, "Restart Race"), (finishMainMenuButton, "Main Menu")
            })
            {
                if (button == null) continue;
                FestivalUi.StyleButton(button);
                Text label = button.GetComponentInChildren<Text>(true);
                label.text = caption;
                label.alignment = TextAnchor.MiddleCenter;
                label.rectTransform.offsetMin = new Vector2(62f, 0f);
                label.rectTransform.offsetMax = new Vector2(-62f, 0f);
                FestivalUi.StyleLabel(label, 24, FestivalUi.Ivory, FontStyle.Bold);
            }
        }

        void StyleMainMenu()
        {
            RectTransform content = mainMenuCardRect;
            SetFrame(content, new Vector2(0f, .5f), new Vector2(0f, .5f),
                new Vector2(152f, 34f), new Vector2(610f, 652f));
            HideLegacyBacking(content);
            var oldLeftShade = mainMenuPanelRoot.transform.Find("LeftHalfBackdrop");
            if (oldLeftShade != null) oldLeftShade.gameObject.SetActive(false);
            Backdrop(mainMenuPanelRoot, .03f, FestivalMark.Shape.FadeLeft, 1.0f, 1.0f);
            var menuFade = mainMenuPanelRoot.transform.Find("Contrast gradient");
            if (menuFade != null) menuFade.gameObject.SetActive(true);
            FestivalUi.AddReveal(content.gameObject);

            var weave = FestivalUi.Mark(content, "Woven trim", FestivalMark.Shape.Weave, FestivalUi.Gold);
            Place(weave.rectTransform, 0f, 20f, 106f, 16f);
            AddLabel(content, "FestivalName", "BON OM TOUK", 23, FestivalUi.Gold, 0f, 52f, 440f, 34f);
            Restyle(content, "MainMenuTitleText", "OM TOUK", 123, TitleDarkBrown,
                -4f, 81f, 665f, 156f);
            ApplyMainMenuTitleDesign(content);
            Restyle(content, "MainMenuSubtitleText", "Khmer longboat racing", 24, FestivalUi.Ivory,
                0f, 250f, 540f, 38f);
            PlaceRule(content, "MainMenuDivider", 0f, 305f, 396f);

            _personalRecordsButton = content.Find("PersonalRecordsButton")?.GetComponent<Button>();
            if (_personalRecordsButton == null)
                _personalRecordsButton = CreateStyledButton("PersonalRecordsButton", content, "Personal Records",
                    Vector2.up, FestivalUi.CarvedButtonSize);
            PlaceCarvedButton(playButton, 24f, 334f);
            PlaceCarvedButton(_personalRecordsButton, 24f, 417f);
            PlaceCarvedButton(practiceButton, 24f, 500f);
            PlaceCarvedButton(quitButton, 24f, 583f);

            var oldRecords = mainMenuPanelRoot.transform.Find("PersonalRecordsPlaque");
            if (oldRecords != null) oldRecords.gameObject.SetActive(false);
        }

        void BuildPersonalRecordsPanel(RectTransform parent)
        {
            var panel = parent.Find("PersonalRecordsPanel") as RectTransform;
            if (panel == null)
            {
                panel = new GameObject("PersonalRecordsPanel", typeof(RectTransform), typeof(Image))
                    .GetComponent<RectTransform>();
                panel.SetParent(parent, false);
            }

            _personalRecordsPanel = panel.gameObject;
            FestivalUi.Stretch(panel);
            StyleResultsBackdrop(_personalRecordsPanel);

            _personalRecordsContent = panel.Find("RecordsContent") as RectTransform;
            if (_personalRecordsContent == null)
            {
                _personalRecordsContent = new GameObject("RecordsContent", typeof(RectTransform))
                    .GetComponent<RectTransform>();
                _personalRecordsContent.SetParent(panel, false);
            }

            RectTransform content = _personalRecordsContent;
            var center = new Vector2(.5f, .5f);
            SetFrame(content, center, center, Vector2.zero, new Vector2(1280f, 476f));
            FestivalUi.AddReveal(content.gameObject);

            var weave = FestivalUi.Mark(content, "Woven trim", FestivalMark.Shape.Weave, FestivalUi.Gold);
            Place(weave.rectTransform, 0f, 12f, 111f, 16f);
            AddLabel(content, "RecordsHeading", "PERSONAL RECORDS", 70, FestivalUi.Ivory,
                0f, 38f, 1280f, 92f, festivalDisplayFont);

            (_personalRecordValues, _personalRecentCards, _personalRecentEmptyText) =
                BuildCareerRecords(content, 148f, "No run history saved yet");

            _recordsBackButton = content.Find("RecordsBackButton")?.GetComponent<Button>();
            if (_recordsBackButton == null)
                _recordsBackButton = CreateStyledButton("RecordsBackButton", content, "Main Menu",
                    Vector2.up, FestivalUi.CarvedButtonSize);
            PlaceCarvedButton(_recordsBackButton, 1280f - FestivalUi.CarvedButtonSize.x, 382f);
            _personalRecordsPanel.SetActive(false);
        }

        internal void UpdatePersonalRecords(CompetitiveProgressSnapshot snapshot)
        {
            if (!IsPersonalRecordsVisible) return;
            ApplyRecordsToTexts(_personalRecordValues, snapshot);
            ApplyRecentRuns(_personalRecentCards, _personalRecentEmptyText, snapshot,
                includeCoinsWord: true, highlightLatest: false);
        }

        static void ApplyMainMenuTitleDesign(RectTransform content)
        {
            Text titleLabel = content.Find("MainMenuTitleText").GetComponent<Text>();
            titleLabel.font = GetFont();
            if (titleLabel.TryGetComponent(out Shadow shadow)) shadow.enabled = false;

            Sprite logoSprite = Resources.Load<Sprite>("KhmerUi/OmToukTitle");
            if (logoSprite != null)
            {
                // Keep the Text object intact for scene references while rendering the crisp bordered emblem.
                titleLabel.color = Color.clear;
                var existing = content.Find("MainMenuTitleEmblem");
                Image emblem = existing != null
                    ? existing.GetComponent<Image>()
                    : new GameObject("MainMenuTitleEmblem", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                emblem.rectTransform.SetParent(content, false);
                emblem.sprite = logoSprite;
                emblem.color = Color.white;
                emblem.preserveAspect = true;
                emblem.raycastTarget = false;
                float aspect = logoSprite.rect.height > 0f ? logoSprite.rect.width / logoSprite.rect.height : 4.7635f;
                const float width = 684f;
                Place(emblem.rectTransform, -12f, 90f, width, width / aspect);
                emblem.transform.SetSiblingIndex(titleLabel.transform.GetSiblingIndex() + 1);
                return;
            }

            // Fallback if sprite resource is unavailable: dark brown text with #FCCF19 @ 0.5 alpha outline.
            titleLabel.color = TitleDarkBrown;
            Outline outline = titleLabel.GetComponent<Outline>();
            if (outline == null) outline = titleLabel.gameObject.AddComponent<Outline>();
            outline.effectColor = TitleGoldBorder;
            outline.effectDistance = new Vector2(3f, -3f);
            outline.useGraphicAlpha = true;
        }

        void StylePauseMenu()
        {
            RectTransform content = pauseCardRect;
            SetFrame(content, new Vector2(1f, .5f), new Vector2(1f, .5f),
                new Vector2(-92f, 0f), new Vector2(506f, 550f));
            HideLegacyBacking(content);
            Backdrop(pausePanelRoot, .18f, FestivalMark.Shape.FadeRight, .98f, .70f);
            FestivalUi.AddReveal(content.gameObject);

            var weave = FestivalUi.Mark(content, "Woven trim", FestivalMark.Shape.Weave, FestivalUi.Gold);
            Place(weave.rectTransform, 0f, 29f, 108f, 15f);
            Restyle(content, "PauseTitleText", "RACE PAUSED", 76, FestivalUi.Ivory,
                -3f, 54f, 500f, 106f, festivalDisplayFont);
            Restyle(content, "PauseStatusText", null, 19, FestivalUi.MutedIvory, 0f, 176f, 500f, 32f);
            PlaceRule(content, "PauseDivider", 0f, 222f, 425f);
            PlaceCarvedButton(resumeButton, 0f, 247f);
            PlaceCarvedButton(pauseRestartButton, 0f, 330f);
            PlaceCarvedButton(pausePracticeButton, 0f, 413f);
            PlaceCarvedButton(pauseMainMenuButton, 0f, 496f);
        }

        void StyleFinishPanel()
        {
            RectTransform content = finishCardRect;
            var center = new Vector2(.5f, .5f);
            SetFrame(content, center, center, Vector2.zero, new Vector2(1280f, 860f));
            HideLegacyBacking(content);
            StyleResultsBackdrop(finishPanelRoot);
            FestivalUi.AddReveal(content.gameObject);

            var weave = FestivalUi.Mark(content, "Woven trim", FestivalMark.Shape.Weave, FestivalUi.Gold);
            Place(weave.rectTransform, 0f, 14f, 111f, 16f);
            Restyle(content, "FinishTitleText", null, 70, FestivalUi.Ivory, 0f, 43f, 650f, 98f, festivalDisplayFont);
            PlaceRule(content, "FinishDivider", 0f, 150f, 1280f);
            AddLabel(content, "Placement label", "FINISHING POSITION", 17, FestivalUi.MutedIvory, 2f, 193f, 450f, 27f);
            _finishPlacement = AddLabel(content, "Final placement", "—", 124, FestivalUi.Gold,
                -2f, 220f, 440f, 143f, festivalDisplayFont);

            Transform time = content.Find("CompletionTimeCard");
            Place((RectTransform)time, 0f, 375f, 500f, 150f);
            ClearSurface(time);
            Restyle((RectTransform)time, "FinishTimeLabelText", null, 17, FestivalUi.MutedIvory, 0f, 0f, 300f, 24f);
            Restyle((RectTransform)time, "FinishTimeValueText", null, 70, FestivalUi.Ivory,
                0f, 22f, 480f, 83f, festivalDisplayFont);
            Restyle((RectTransform)time, "BestLabel", "PERSONAL BEST", 16, FestivalUi.MutedIvory, 0f, 117f, 142f, 28f);
            Restyle((RectTransform)time, "FinishBestValueText", null, 25, FestivalUi.Gold, 150f, 115f, 190f, 31f, festivalDisplayFont);
            Restyle((RectTransform)time, "AttemptLabel", "RUN", 15, FestivalUi.MutedIvory, 369f, 117f, 45f, 25f);
            Restyle((RectTransform)time, "FinishAttemptText", null, 22, FestivalUi.Ivory, 420f, 115f, 70f, 28f, festivalDisplayFont);
            Restyle(content, "FinishRecordText", null, 16, FestivalUi.Success, 304f, 381f, 200f, 24f);

            if (finishCoinsText != null)
            {
                finishCoinsText.rectTransform.SetParent(content, false);
                Place(finishCoinsText.rectTransform, 32f, 553f, 375f, 36f);
                finishCoinsText.alignment = TextAnchor.MiddleLeft;
                FestivalUi.StyleLabel(finishCoinsText, 24, FestivalUi.Gold, FontStyle.Bold, festivalDisplayFont);
                _finishCoinMark = FestivalUi.Mark(content, "Results coin mark", FestivalMark.Shape.Coin, FestivalUi.Gold);
                Place(_finishCoinMark.rectTransform, 0f, 560f, 22f, 22f);
            }

            PlaceFinishResults(content.Find("RaceResults"));
            float rightButtonLeft = content.rect.width - FestivalUi.CarvedButtonSize.x;
            PlaceCarvedButton(restartButton, rightButtonLeft - FestivalUi.CarvedButtonSize.x - 20f, 563f);
            PlaceCarvedButton(finishMainMenuButton, rightButtonLeft, 563f);

            BuildFinishCareerStrip(content);
            UpdateFinishRecords(GetCurrentSavedProgress());
        }

        void BuildFinishCareerStrip(RectTransform content)
        {
            (_finishRecordValues, _finishRecentCards, _finishRecentEmptyText) =
                BuildCareerRecords(content, 654f, "Future runs will appear here");
        }

        void ApplyPracticeFinishVisibility(bool isPractice)
        {
            if (finishCardRect == null) return;
            RectTransform content = finishCardRect;

            string[] competitiveOnlyNames =
            {
                "Placement label",
                "Final placement",
                "CompletionTimeCard",
                "FinishRecordText",
                "RaceResults",
                "CareerRecordsRule",
                "CareerRecordsStrip",
                "RecentRunsRule",
                "RecentRunsHeading",
                "RecentRunsEmpty",
                "RecentRunCard1",
                "RecentRunCard2",
                "RecentRunCard3"
            };

            for (int i = 0; i < competitiveOnlyNames.Length; i++)
            {
                Transform child = content.Find(competitiveOnlyNames[i]);
                if (child != null)
                {
                    child.gameObject.SetActive(!isPractice);
                }
            }

            if (finishCoinsText != null) finishCoinsText.gameObject.SetActive(!isPractice && coinManager != null);
            if (_finishCoinMark != null) _finishCoinMark.gameObject.SetActive(!isPractice && coinManager != null);

            Transform msgTransform = content.Find("PracticeCompleteMessage");
            Text message = msgTransform != null ? msgTransform.GetComponent<Text>() : null;
            if (isPractice && message == null)
            {
                message = AddLabel(content, "PracticeCompleteMessage",
                    "You completed all 5 tutorial steps!\nPractice never affects your official race records.",
                    30, FestivalUi.Ivory, 0f, 220f, 1280f, 160f, festivalDisplayFont);
                message.alignment = TextAnchor.MiddleCenter;
                message.lineSpacing = 1.35f;
            }
            if (message != null)
            {
                message.gameObject.SetActive(isPractice);
                if (isPractice)
                {
                    Place(message.rectTransform, 0f, 220f, 1280f, 160f);
                }
            }

            if (isPractice)
            {
                float pairWidth = FestivalUi.CarvedButtonSize.x * 2f + 24f;
                float startLeft = (content.rect.width - pairWidth) * 0.5f;
                PlaceCarvedButton(restartButton, startLeft, 440f);
                PlaceCarvedButton(finishMainMenuButton, startLeft + FestivalUi.CarvedButtonSize.x + 24f, 440f);
            }
            else
            {
                float rightButtonLeft = content.rect.width - FestivalUi.CarvedButtonSize.x;
                PlaceCarvedButton(restartButton, rightButtonLeft - FestivalUi.CarvedButtonSize.x - 20f, 563f);
                PlaceCarvedButton(finishMainMenuButton, rightButtonLeft, 563f);
            }
        }

        (PersonalRecordTexts values, RecentRunTexts[] runs, Text empty) BuildCareerRecords(
            RectTransform content, float top, string emptyMessage)
        {
            var rule = content.Find("CareerRecordsRule") as RectTransform;
            if (rule == null)
            {
                rule = CreateSolidBox("CareerRecordsRule", content, FestivalUi.GoldEdge,
                    Vector2.up, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
            }
            Place(rule, 0f, top, 1280f, 1f);

            var strip = content.Find("CareerRecordsStrip") as RectTransform;
            if (strip == null)
            {
                strip = new GameObject("CareerRecordsStrip", typeof(RectTransform)).GetComponent<RectTransform>();
                strip.SetParent(content, false);
            }
            Place(strip, 0f, top + 12f, 1280f, 66f);

            var best = AddCareerColumn(strip, "BestTimeCol", "BEST TIME", 0f, 240f, FestivalUi.Gold, false);
            var last = AddCareerColumn(strip, "LastTimeCol", "LAST TIME", 260f, 240f, FestivalUi.Ivory, false);
            var pos = AddCareerColumn(strip, "LastPosCol", "LAST POSITION", 520f, 240f, FestivalUi.Ivory, false);
            var races = AddCareerColumn(strip, "RacesCol", "RACES COMPLETED", 780f, 240f, FestivalUi.Ivory, false);
            var coins = AddCareerColumn(strip, "TotalCoinsCol", "TOTAL COINS", 1040f, 240f, FestivalUi.Gold, true);

            var values = new PersonalRecordTexts
            {
                bestTime = best,
                lastTime = last,
                lastPosition = pos,
                racesCompleted = races,
                totalCoins = coins
            };

            var runsRule = content.Find("RecentRunsRule") as RectTransform;
            if (runsRule == null)
            {
                runsRule = CreateSolidBox("RecentRunsRule", content, FestivalUi.GoldEdge,
                    Vector2.up, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
            }
            Place(runsRule, 0f, top + 88f, 1280f, 1f);

            AddLabel(content, "RecentRunsHeading", "RECENT RUNS", 13, FestivalUi.Gold, 0f, top + 97f, 360f, 22f);
            var empty = AddLabel(content, "RecentRunsEmpty", emptyMessage, 14,
                FestivalUi.MutedIvory, 0f, top + 128f, 640f, 28f);

            var runs = new RecentRunTexts[VisibleRecentRunCount];
            for (int i = 0; i < VisibleRecentRunCount; i++)
            {
                runs[i] = BuildRecentRunCard(content, $"RecentRunCard{i + 1}", i * 434f, top + 125f, 412f, 72f);
            }
            return (values, runs, empty);
        }

        RecentRunTexts BuildRecentRunCard(RectTransform parent, string name, float left, float top, float width, float height)
        {
            var card = parent.Find(name) as RectTransform;
            if (card == null)
            {
                card = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                card.SetParent(parent, false);
            }
            Place(card, left, top, width, height);

            var stripe = FestivalUi.Mark(card, "Card silhouette", FestivalMark.Shape.Instrument, ResultsRowTint);
            FestivalUi.Stretch(stripe.rectTransform);
            stripe.transform.SetAsFirstSibling();

            Text num = AddLabel(card, "RunNum", "", 18, FestivalUi.Ivory, 18f, 8f, 58f, 22f, festivalDisplayFont);
            Text pos = AddLabel(card, "Pos", "", 15, FestivalUi.MutedIvory, 78f, 8f, 72f, 22f);
            Text badge = AddLabel(card, "Badge", "", 12, FestivalUi.Success, 294f, 8f, 96f, 22f);
            badge.alignment = TextAnchor.MiddleRight;

            Text time = AddLabel(card, "Time", "", 28, FestivalUi.Ivory, 18f, 30f, 210f, 34f, festivalDisplayFont);
            var coinMark = FestivalUi.Mark(card, "CoinMark", FestivalMark.Shape.Coin, FestivalUi.Gold);
            Place(coinMark.rectTransform, 266f, 40f, 16f, 16f);
            Text coins = AddLabel(card, "Coins", "", 16, FestivalUi.Gold, 288f, 34f, 102f, 28f, festivalDisplayFont);
            coins.alignment = TextAnchor.MiddleRight;

            return new RecentRunTexts
            {
                root = card.gameObject,
                surface = stripe,
                runNumber = num,
                position = pos,
                time = time,
                badge = badge,
                coins = coins,
                coinMark = coinMark
            };
        }

        Text AddCareerColumn(RectTransform parent, string name, string caption, float left, float width, Color valueColor, bool showCoinMark)
        {
            var col = parent.Find(name) as RectTransform;
            if (col == null)
            {
                col = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                col.SetParent(parent, false);
            }
            Place(col, left, 0f, width, 66f);

            float labelLeft = showCoinMark ? 24f : 0f;
            if (showCoinMark)
            {
                var coinMark = FestivalUi.Mark(col, "CoinMark", FestivalMark.Shape.Coin, FestivalUi.Gold);
                Place(coinMark.rectTransform, 0f, 5f, 16f, 16f);
            }

            AddLabel(col, "Label", caption, 13, FestivalUi.MutedIvory, labelLeft, 0f, width - labelLeft, 24f);
            return AddLabel(col, "Value", "—", 30, valueColor, 0f, 24f, width, 40f, festivalDisplayFont);
        }

        void UpdateFinishRecords(CompetitiveProgressSnapshot snapshot)
        {
            if ((!_finishRecordValues.IsReady || !HasRecentRunSlots(_finishRecentCards)) && finishCardRect != null)
            {
                BuildFinishCareerStrip(finishCardRect);
            }
            ApplyRecordsToTexts(_finishRecordValues, snapshot);
            ApplyRecentRuns(_finishRecentCards, _finishRecentEmptyText, snapshot, includeCoinsWord: true, highlightLatest: true);
        }

        static bool HasRecentRunSlots(RecentRunTexts[] slots)
        {
            if (slots == null || slots.Length != VisibleRecentRunCount) return false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsReady) return false;
            }
            return true;
        }

        static void ApplyRecentRuns(
            RecentRunTexts[] slots,
            Text emptyText,
            CompetitiveProgressSnapshot snapshot,
            bool includeCoinsWord,
            bool highlightLatest)
        {
            if (slots == null) return;
            var runs = snapshot.RecentRuns;
            int count = runs != null ? runs.Count : 0;

            if (emptyText != null)
            {
                bool showEmpty = count == 0;
                emptyText.gameObject.SetActive(showEmpty);
                if (showEmpty)
                {
                    emptyText.text = snapshot.RacesCompleted > 0
                        ? "Previous runs saved totals only; new runs appear here"
                        : "No completed runs yet";
                }
            }

            for (int i = 0; i < slots.Length; i++)
            {
                RecentRunTexts slot = slots[i];
                if (slot.root == null) continue;
                bool visible = i < count && runs[i] != null;
                slot.root.SetActive(visible);
                if (!visible) continue;

                SavedRaceRunRecord run = runs[i];
                bool isCurrentBest = snapshot.HasBestTime
                    && Mathf.Abs(run.completionTimeSeconds - snapshot.BestTimeSeconds) < 0.001f;

                slot.runNumber.text = $"#{run.raceNumber}";
                slot.runNumber.color = isCurrentBest ? FestivalUi.Gold : FestivalUi.Ivory;
                slot.position.text = CompetitiveProgressSnapshot.FormatOrdinal(run.finishPosition);
                slot.position.color = isCurrentBest ? FestivalUi.Gold : FestivalUi.MutedIvory;
                slot.time.text = RaceManager.FormatRaceTime(run.completionTimeSeconds);
                slot.time.color = isCurrentBest ? FestivalUi.Gold : FestivalUi.Ivory;
                slot.coins.text = includeCoinsWord ? $"{run.coinsCollected} COINS" : run.coinsCollected.ToString();

                if (isCurrentBest)
                {
                    slot.badge.gameObject.SetActive(true);
                    slot.badge.text = "BEST";
                    slot.badge.color = FestivalUi.Success;
                }
                else if (run.wasNewBest)
                {
                    slot.badge.gameObject.SetActive(true);
                    slot.badge.text = "OLD BEST";
                    slot.badge.color = FestivalUi.MutedIvory;
                }
                else
                {
                    slot.badge.gameObject.SetActive(false);
                    slot.badge.text = string.Empty;
                }

                if (slot.surface != null)
                {
                    slot.surface.color = highlightLatest && i == 0 ? FestivalUi.PlayerRow : ResultsRowTint;
                }
            }
        }

        static void ApplyRecordsToTexts(PersonalRecordTexts texts, CompetitiveProgressSnapshot snapshot)
        {
            if (!texts.IsReady) return;
            texts.bestTime.text = snapshot.FormatBestTime();
            texts.lastTime.text = snapshot.FormatLastRaceTime();
            texts.lastPosition.text = snapshot.FormatLastPosition();
            texts.racesCompleted.text = snapshot.RacesCompleted.ToString();
            texts.totalCoins.text = snapshot.TotalCoins.ToString("N0");
        }

        static string FormatRecordsSummary(PersonalRecordTexts texts)
        {
            if (!texts.IsReady) return string.Empty;
            return $"BEST={texts.bestTime.text} | LAST={texts.lastTime.text} | POS={texts.lastPosition.text} | RACES={texts.racesCompleted.text} | COINS={texts.totalCoins.text}";
        }

        static string FormatRecentRunsSummary(RecentRunTexts[] slots)
        {
            if (slots == null || slots.Length == 0) return string.Empty;
            var parts = new System.Collections.Generic.List<string>(slots.Length);
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsReady || !slots[i].root.activeSelf) continue;
                parts.Add($"{slots[i].runNumber.text}:{slots[i].time.text}:{slots[i].position.text}:{slots[i].coins.text}");
            }
            return string.Join(" | ", parts);
        }

        void PlaceFinishResults(Transform panel)
        {
            if (panel == null) return;
            var rect = (RectTransform)panel;
            Place(rect, 600f, 186f, 680f, 340f);
            ClearSurface(panel);
            Restyle(rect, "ResultsHeading", "STANDINGS", 31, FestivalUi.Ivory, 0f, 0f, 680f, 56f, festivalDisplayFont);
            AddLabel(rect, "Place column", "POS", 15, FestivalUi.MutedIvory, 12f, 58f, 80f, 27f);
            AddLabel(rect, "Racer column", "RACER", 15, FestivalUi.MutedIvory, 124f, 58f, 220f, 27f);
            var time = AddLabel(rect, "Time column", "TIME", 15, FestivalUi.MutedIvory, 510f, 58f, 144f, 27f);
            time.alignment = TextAnchor.MiddleRight;
            for (int i = 0; i < finishResultRows.Length; i++)
            {
                FinishResultRow row = finishResultRows[i];
                var rowRect = (RectTransform)row.place.transform.parent;
                Place(rowRect, 0f, 95f + i * 57f, 680f, 54f);
                var stripe = FestivalUi.Mark(rowRect, "Row silhouette", FestivalMark.Shape.Instrument, ResultsRowTint);
                FestivalUi.Stretch(stripe.rectTransform);
                stripe.transform.SetAsFirstSibling();
                var rule = rowRect.Find("Row rule") as RectTransform;
                if (rule == null)
                    rule = CreateSolidBox("Row rule", rowRect, FestivalUi.WoodInset,
                        Vector2.up, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                Place(rule, 12f, 52f, 642f, 1f);

                row.place.alignment = row.racerName.alignment = TextAnchor.MiddleLeft;
                row.time.alignment = TextAnchor.MiddleRight;
                Place(row.place.rectTransform, 12f, 0f, 100f, 54f);
                Place(row.racerName.rectTransform, 124f, 0f, 310f, 54f);
                Place(row.time.rectTransform, 454f, 0f, 200f, 54f);
                FestivalUi.StyleLabel(row.place, 25, FestivalUi.Ivory, FontStyle.Bold, festivalDisplayFont);
                FestivalUi.StyleLabel(row.racerName, 23, FestivalUi.Ivory, FontStyle.Bold);
                FestivalUi.StyleLabel(row.time, 22, FestivalUi.Ivory, FontStyle.Bold, festivalDisplayFont);
            }
        }

        static void StyleResultsBackdrop(GameObject overlay) =>
            Backdrop(overlay, .89f, FestivalMark.Shape.FadeLeft, .25f, .70f);

        static void Backdrop(GameObject overlay, float opacity, FestivalMark.Shape shape, float strength, float width)
        {
            var fill = overlay.GetComponent<Image>();
            fill.sprite = null;
            var shade = FestivalUi.DarkWood;
            shade.a = opacity;
            fill.color = shade;

            shade.a = strength;
            var fade = FestivalUi.Mark(fill.rectTransform, "Contrast gradient", shape, shade);
            fade.rectTransform.anchorMin = new Vector2(shape == FestivalMark.Shape.FadeRight ? 1f - width : 0f, 0f);
            fade.rectTransform.anchorMax = new Vector2(shape == FestivalMark.Shape.FadeRight ? 1f : width, 1f);
            fade.rectTransform.offsetMin = fade.rectTransform.offsetMax = Vector2.zero;
            fade.transform.SetAsFirstSibling();
        }

        static void HideLegacyBacking(RectTransform parent)
        {
            var backing = parent.Find("GlassBacking");
            if (backing != null) backing.gameObject.SetActive(false);
        }

        static void ClearSurface(Transform surface)
        {
            if (surface.TryGetComponent(out Image fill))
            {
                fill.sprite = null;
                fill.color = Color.clear;
                fill.raycastTarget = false;
            }
            var border = surface.Find("Border");
            if (border != null) border.gameObject.SetActive(false);
        }

        static Text AddLabel(RectTransform parent, string name, string text, int size, Color color,
            float left, float top, float width, float height, Font font = null)
        {
            var label = parent.Find(name)?.GetComponent<Text>();
            if (label == null)
                label = CreateText(name, parent, text, size, FontStyle.Bold, color, TextAnchor.MiddleLeft,
                    Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
            Place(label.rectTransform, left, top, width, height);
            FestivalUi.StyleLabel(label, size, color, FontStyle.Bold, font);
            return label;
        }

        static void Restyle(RectTransform parent, string name, string text, int size, Color color,
            float left, float top, float width, float height, Font font = null)
        {
            Text label = parent.Find(name).GetComponent<Text>();
            if (text != null) label.text = text;
            label.alignment = TextAnchor.MiddleLeft;
            Place(label.rectTransform, left, top, width, height);
            FestivalUi.StyleLabel(label, size, color, FontStyle.Bold, font);
        }

        static void PlaceRule(RectTransform parent, string name, float left, float top, float width)
        {
            Image rule = FindImage(parent, name);
            Place(rule.rectTransform, left, top, width, 2f);
            rule.color = FestivalUi.GoldEdge;
        }

        static void PlaceCarvedButton(Button button, float left, float top) =>
            Place((RectTransform)button.transform, left, top, FestivalUi.CarvedButtonSize.x, FestivalUi.CarvedButtonSize.y);

        static void Place(RectTransform rect, float left, float top, float width, float height) =>
            SetFrame(rect, Vector2.up, Vector2.up, new Vector2(left, -top), new Vector2(width, height));

        static void SetFrame(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static Image FindImage(Transform parent, string path) => parent.Find(path)?.GetComponent<Image>();
    }
}
