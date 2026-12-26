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
        static readonly Color TitleDarkBrown = new Color32(56, 26, 12, 255);
        static readonly Color TitleGoldBorder = new Color32(252, 207, 25, 128);
        static readonly Color ResultsRowTint = new Color(0.24f, 0.165f, 0.133f, .23f);

        void ApplyFestivalTheme(Canvas canvas)
        {
            if (_festivalThemeApplied) return;
            _festivalThemeApplied = true;

            // Expand keeps the authored minimum canvas area across desktop aspect ratios.
            if (canvas != null && canvas.TryGetComponent(out CanvasScaler scaler))
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            StyleMainMenu();
            StylePauseMenu();
            StyleFinishPanel();

            foreach (var (button, caption) in new[]
            {
                (playButton, "Play"), (practiceButton, "Practice"), (quitButton, "Quit"),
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
                new Vector2(152f, 34f), new Vector2(610f, 536f));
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

            PlaceCarvedButton(playButton, 24f, 334f);
            PlaceCarvedButton(practiceButton, 24f, 417f);
            PlaceCarvedButton(quitButton, 24f, 500f);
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
            SetFrame(content, center, center, Vector2.zero, new Vector2(1280f, 665f));
            HideLegacyBacking(content);
            Backdrop(finishPanelRoot, .89f, FestivalMark.Shape.FadeLeft, .25f, .70f);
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
