using UnityEngine;
using UnityEngine.UI;

namespace OmTouk.Gameplay
{
    public partial class RaceCountdownFinishUI
    {
        void ApplyOverlayGlassTheme()
        {
            ApplyGlassScrim(mainMenuPanelRoot);
            ApplyGlassScrim(howToPlayPanelRoot);
            ApplyGlassScrim(pausePanelRoot);
            ApplyGlassScrim(finishPanelRoot);

            AddGlassBacking(mainMenuCardRect, 600f, 0.300f);
            AddGlassBacking(pauseCardRect, 600f, 0.242f);
            AddGlassBacking(finishCardRect, 720f, 0.072f);

            SetLabelColor(mainMenuCardRect, "MainMenuTitleText", HudText);
            SetLabelColor(pauseCardRect, "PauseTitleText", HudText);
            finishTitleText.color = HudText;
            mainMenuCardRect.Find("MainMenuDivider").GetComponent<Image>().color = HudStroke;
            pauseCardRect.Find("PauseDivider").GetComponent<Image>().color = HudStroke;
            finishCardRect.Find("FinishDivider").GetComponent<Image>().color = HudStroke;
            ApplyGlassSurface(finishCardRect.Find("CompletionTimeCard"));
            ApplyGlassSurface(finishCardRect.Find("RaceResults"));
            SetLabelColor(finishCardRect, "RaceResults/ResultsHeading", HudMuted);

            ApplyGlassSurface(howToPlayCardRect);
            howToPlayCardRect.Find("TutorialHeaderRibbon").GetComponent<Image>().color = Color.clear;
            SetLabelColor(howToPlayCardRect, "TutorialHeaderRibbon/TutorialBannerText", HudMuted);
            ApplyGlassSurface(howToPlayCardRect.Find("ObjectiveCard"));
            SetLabelColor(howToPlayCardRect, "ObjectiveCard/ObjectiveLabel", HudMuted);
            SetLabelColor(howToPlayCardRect, "ControlsSectionLabel", HudMuted);
            ApplyGlassSurface(howToPlayCardRect.Find("TipsCard"));
            SetLabelColor(howToPlayCardRect, "TipsCard/TipsLabel", HudMuted);

            foreach (string control in new[] { "Ctrl_Steer", "Ctrl_Paddle", "Ctrl_Pause", "Ctrl_Restart" })
            {
                Transform row = howToPlayCardRect.Find(control);
                ApplyGlassSurface(row);
                ApplyGlassInset(row.Find("KeyBadge"));
                SetLabelColor(row, "KeyBadge/KeyText", HudText);
            }

            foreach (string grade in new[] { "Pill_Perfect", "Pill_Good", "Pill_Miss" })
            {
                ApplyGlassInset(howToPlayCardRect.Find("TipsCard/" + grade));
            }

            foreach (Button button in new[]
            {
                playButton, howToPlayButton, quitButton, howToPlayBackButton, howToPlayPlayButton,
                resumeButton, pauseRestartButton, pauseHowToPlayButton, pauseMainMenuButton,
                restartButton, finishMainMenuButton
            })
            {
                ApplyGlassButton(button);
            }
        }

        void ApplyGlassScrim(GameObject root)
        {
            Image image = root.GetComponent<Image>();
            image.sprite = null;
            image.color = new Color(0.035f, 0.062f, 0.097f, Mathf.Clamp01(menuGlassTintAlpha + 0.12f));
        }

        void AddGlassBacking(RectTransform parent, float width, float bottom)
        {
            var backing = parent.Find("GlassBacking") as RectTransform;
            if (backing == null)
            {
                backing = CreateBox("GlassBacking", parent, new Vector2(0.5f, bottom), new Vector2(0.5f, 0.84f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 0f), Color.white, HudStroke);
                backing.SetAsFirstSibling();
            }
            ApplyGlassSurface(backing);
        }

        static void ApplyGlassSurface(Transform surface, bool raycastTarget = false)
        {
            Image image = surface.GetComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = raycastTarget;
            if (!surface.TryGetComponent<HudGlassGradient>(out _))
            {
                surface.gameObject.AddComponent<HudGlassGradient>();
            }
            surface.Find("Border").GetComponent<Image>().color = HudStroke;
        }

        static void ApplyGlassInset(Transform inset)
        {
            inset.GetComponent<Image>().color = HudSurface;
            inset.Find("Border").GetComponent<Image>().color = HudStroke;
        }

        bool IsPrimaryGlassButton(Button button) =>
            button == playButton || button == howToPlayPlayButton || button == resumeButton || button == restartButton;

        Color GetButtonBorder(Button button) => IsPrimaryGlassButton(button) ? PrimaryGlassEdge : HudStroke;

        void ApplyGlassButton(Button button)
        {
            ApplyGlassSurface(button.transform, raycastTarget: true);
            button.transform.Find("Border").GetComponent<Image>().color = GetButtonBorder(button);
            button.GetComponentInChildren<Text>(true).color = HudText;

            ColorBlock colors = button.colors;
            colors.normalColor = IsPrimaryGlassButton(button) ? Color.white : new Color(0.76f, 0.83f, 0.88f, 0.94f);
            colors.highlightedColor = new Color(0.85f, 0.95f, 1f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.64f, 0.78f, 0.9f, 1f);
            colors.disabledColor = new Color(0.65f, 0.7f, 0.75f, 0.48f);
            button.colors = colors;
        }

        static void SetLabelColor(Transform parent, string path, Color color) =>
            parent.Find(path).GetComponent<Text>().color = color;
    }
}
