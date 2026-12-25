using OmTouk.UI;
using UnityEngine;
using UnityEngine.UI;

namespace OmTouk.Gameplay
{
    public partial class RaceCountdownFinishUI
    {
        bool _festivalThemeApplied;

        void ApplyFestivalTheme(Canvas canvas)
        {
            if (_festivalThemeApplied) return;
            _festivalThemeApplied = true;

            // Expand preserves 1920 × 1080 layout space even at narrower or wider desktop ratios.
            if (canvas != null && canvas.TryGetComponent(out CanvasScaler scaler))
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            ApplyScrim(mainMenuPanelRoot, 0.16f);
            ApplyScrim(howToPlayPanelRoot, 0.67f);
            ApplyScrim(pausePanelRoot, 0.67f);
            ApplyScrim(finishPanelRoot, 0.67f);

            StyleMainMenu();
            StylePauseMenu();
            StyleFinishPanel();
            StyleTutorial();

            foreach (Button button in new[]
            {
                playButton, howToPlayButton, quitButton, howToPlayBackButton, howToPlayPlayButton,
                resumeButton, pauseRestartButton, pauseHowToPlayButton, pauseMainMenuButton,
                restartButton, finishMainMenuButton
            })
            {
                if (button == null) continue;
                DisableGlass(button.transform);
                FestivalUi.StyleButton(button, FindImage(button.transform, "Border"), IsPrimaryButton(button));
                Text label = button.GetComponentInChildren<Text>(true);
                FestivalUi.StyleLabel(label, FestivalUi.Action, FestivalUi.Ivory, FontStyle.Bold);
            }
        }

        void StyleMainMenu()
        {
            var card = mainMenuCardRect;
            var leftCenter = new Vector2(0f, .5f);
            SetFrame(card, leftCenter, leftCenter, new Vector2(84f, 0f), new Vector2(532f, 510f));
            StyleCardBacking(card);
            if (card.Find("FestivalName") == null)
            {
                CreateText("FestivalName", card, "BON OM TOUK", FestivalUi.Caption, FontStyle.Bold,
                    FestivalUi.Gold, TextAnchor.MiddleCenter, new Vector2(0f, 1f), Vector2.one,
                    new Vector2(42f, -76f), new Vector2(-42f, -42f));
            }
            PlaceTitle(card, "MainMenuTitleText", 70f, 96f, FestivalUi.Display);
            Text subtitle = PlaceTitle(card, "MainMenuSubtitleText", 164f, 37f, FestivalUi.Body);
            subtitle.text = "Khmer longboat racing";
            subtitle.color = FestivalUi.MutedIvory;
            PlaceRule(card, "MainMenuDivider", 224f, 378f);
            PlaceButton(playButton, 258f, 60f, 356f);
            PlaceButton(howToPlayButton, 332f, 53f, 356f);
            PlaceButton(quitButton, 399f, 53f, 356f);
        }

        void StylePauseMenu()
        {
            var card = pauseCardRect;
            var center = new Vector2(.5f, .5f);
            SetFrame(card, center, center, Vector2.zero, new Vector2(504f, 500f));
            StyleCardBacking(card);
            PlaceTitle(card, "PauseTitleText", 36f, 68f, FestivalUi.Heading);
            PlaceTitle(card, "PauseStatusText", 108f, 30f, FestivalUi.Body).color = FestivalUi.MutedIvory;
            PlaceRule(card, "PauseDivider", 162f, 378f);
            PlaceButton(resumeButton, 192f, 58f, 356f);
            PlaceButton(pauseRestartButton, 264f, 51f, 356f);
            PlaceButton(pauseHowToPlayButton, 328f, 51f, 356f);
            PlaceButton(pauseMainMenuButton, 392f, 51f, 356f);
        }

        void StyleFinishPanel()
        {
            var card = finishCardRect;
            var center = new Vector2(.5f, .5f);
            SetFrame(card, center, center, Vector2.zero, new Vector2(756f, 642f));
            StyleCardBacking(card);
            PlaceTitle(card, "FinishTitleText", 24f, 64f, FestivalUi.Heading);
            PlaceTitle(card, "FinishRecordText", 87f, 26f, FestivalUi.Caption).color = FestivalUi.Success;
            PlaceRule(card, "FinishDivider", 134f, 640f);

            Transform time = card.Find("CompletionTimeCard");
            PlaceAtTop((RectTransform)time, 154f, 134f, 640f);
            StyleSurface(time, FestivalUi.WoodInset);
            PlaceFinishResults(card.Find("RaceResults"));

            PlaceButton(restartButton, 554f, 56f, 264f, -146f);
            PlaceButton(finishMainMenuButton, 554f, 56f, 264f, 146f);
        }

        static void PlaceFinishResults(Transform panel)
        {
            if (panel == null) return;
            PlaceAtTop((RectTransform)panel, 307f, 220f, 640f);
            StyleSurface(panel, FestivalUi.WoodInset);
            SetLabelColor(panel, "ResultsHeading", FestivalUi.Gold);
        }

        void StyleTutorial()
        {
            var card = howToPlayCardRect;
            card.sizeDelta = new Vector2(960f, 720f);
            StyleSurface(card, FestivalUi.DarkWood);
            SetLabelColor(card, "TutorialHeaderRibbon/TutorialBannerText", FestivalUi.Gold);
            card.Find("TutorialHeaderRibbon/TutorialBannerText").GetComponent<Text>().text = "QUICK GUIDE";
            SetLabelColor(card, "TutorialTitleText", FestivalUi.Ivory);
            SetLabelColor(card, "ControlsSectionLabel", FestivalUi.Gold);
            StyleSurface(card.Find("ObjectiveCard"), FestivalUi.WoodInset);
            StyleSurface(card.Find("TipsCard"), FestivalUi.WoodInset);

            foreach (string control in new[] { "Ctrl_Steer", "Ctrl_Paddle", "Ctrl_Pause", "Ctrl_Restart" })
            {
                Transform row = card.Find(control);
                StyleSurface(row, FestivalUi.WoodInset);
                StyleSurface(row.Find("KeyBadge"), FestivalUi.DarkWood);
                SetLabelColor(row, "TitleText", FestivalUi.Ivory);
                SetLabelColor(row, "DetailText", FestivalUi.MutedIvory);
                SetLabelColor(row, "KeyBadge/KeyText", FestivalUi.Gold);
            }
            foreach (string grade in new[] { "Pill_Perfect", "Pill_Good", "Pill_Miss" })
                StyleSurface(card.Find("TipsCard/" + grade), FestivalUi.DarkWood);
            SetLabelColor(card, "TipsCard/Pill_Perfect/PillText", FestivalUi.Success);
            SetLabelColor(card, "TipsCard/Pill_Good/PillText", FestivalUi.Gold);
            SetLabelColor(card, "TipsCard/Pill_Miss/PillText", FestivalUi.Warning);
            SetLabelColor(card, "ObjectiveCard/ObjectiveText", FestivalUi.Ivory);
            SetLabelColor(card, "ObjectiveCard/ObjectiveLabel", FestivalUi.Gold);
            SetLabelColor(card, "TipsCard/TipsLabel", FestivalUi.Gold);
            SetLabelColor(card, "TipsCard/TipsText", FestivalUi.MutedIvory);
        }

        void StyleCardBacking(RectTransform parent)
        {
            var backing = parent.Find("GlassBacking") as RectTransform;
            if (backing == null)
            {
                backing = CreateBox("GlassBacking", parent, Vector2.zero, Vector2.one,
                    new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, FestivalUi.DarkWood, FestivalUi.GoldEdge);
                backing.SetAsFirstSibling();
            }
            backing.anchorMin = Vector2.zero;
            backing.anchorMax = Vector2.one;
            backing.offsetMin = backing.offsetMax = Vector2.zero;
            StyleSurface(backing, FestivalUi.DarkWood);
        }

        static void ApplyScrim(GameObject root, float opacity)
        {
            Image image = root.GetComponent<Image>();
            image.sprite = null;
            image.color = new Color(0.06f, 0.043f, 0.035f, opacity);
        }

        static void StyleSurface(Transform surface, Color fill)
        {
            DisableGlass(surface);
            FestivalUi.StylePanel(surface.GetComponent<Image>(), FindImage(surface, "Border"), fill, FestivalUi.GoldEdge);
        }

        static void DisableGlass(Transform surface)
        {
            if (surface.TryGetComponent(out HudGlassGradient glass)) glass.enabled = false;
        }

        static Text PlaceTitle(RectTransform card, string name, float top, float height, int size)
        {
            Text label = card.Find(name).GetComponent<Text>();
            PlaceAtTop(label.rectTransform, top, height, card.sizeDelta.x - 72f);
            FestivalUi.StyleLabel(label, size, FestivalUi.Ivory, FontStyle.Bold);
            return label;
        }

        static void PlaceRule(RectTransform card, string name, float top, float width)
        {
            Image rule = FindImage(card, name);
            PlaceAtTop(rule.rectTransform, top, 2f, width);
            FestivalUi.AddHeadingRule(rule);
        }

        static void PlaceButton(Button button, float top, float height, float width, float x = 0f) =>
            PlaceAtTop((RectTransform)button.transform, top, height, width, x);

        static void PlaceAtTop(RectTransform rect, float top, float height, float width, float x = 0f)
        {
            var topCenter = new Vector2(.5f, 1f);
            SetFrame(rect, topCenter, topCenter, new Vector2(x, -top), new Vector2(width, height));
        }

        static void SetFrame(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        bool IsPrimaryButton(Button button) =>
            button == playButton || button == howToPlayPlayButton || button == resumeButton || button == restartButton;

        Color GetButtonBorder(Button button) => IsPrimaryButton(button) ? FestivalUi.Gold : FestivalUi.GoldEdge;

        static Image FindImage(Transform parent, string path) => parent.Find(path)?.GetComponent<Image>();

        static void SetLabelColor(Transform parent, string path, Color color) =>
            parent.Find(path).GetComponent<Text>().color = color;
    }
}
