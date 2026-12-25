using UnityEngine;
using UnityEngine.UI;

namespace OmTouk.UI
{
    /// <summary>Shared uGUI styling for Om Touk menus, overlays, and in-race readouts.</summary>
    public static class FestivalUi
    {
        public static readonly Color Ivory = new Color32(255, 246, 226, 255);
        public static readonly Color MutedIvory = new Color32(213, 198, 176, 255);
        public static readonly Color Gold = new Color32(243, 197, 111, 255);
        public static readonly Color GoldEdge = new Color32(164, 119, 64, 255);
        public static readonly Color Focus = new Color32(255, 224, 148, 255);
        public static readonly Color DarkWood = new Color32(39, 27, 24, 255);
        public static readonly Color WoodInset = new Color32(61, 42, 34, 255);
        public static readonly Color Track = new Color32(13, 26, 26, 255);
        public static readonly Color River = new Color32(23, 47, 46, 255);
        public static readonly Color RiverInset = new Color32(33, 62, 59, 255);
        public static readonly Color RiverPressed = new Color32(56, 78, 62, 255);
        public static readonly Color PlayerRow = new Color32(70, 60, 37, 255);
        public static readonly Color Success = new Color32(146, 228, 186, 255);
        public static readonly Color Warning = new Color32(255, 162, 148, 255);

        public const int Caption = 15;
        public const int Body = 19;
        public const int Action = 21;
        public const int Heading = 48;
        public const int Display = 76;

        public static void StylePanel(Image fill, Image border, Color surface, Color edge, bool interactive = false)
        {
            fill.color = surface;
            fill.raycastTarget = interactive;
            if (border != null)
            {
                border.color = edge;
                border.raycastTarget = false;
            }
        }

        public static void StyleButton(Button button, Image border, bool primary)
        {
            ColorBlock states = button.colors;
            states.normalColor = primary ? new Color32(131, 42, 37, 255) : WoodInset;
            states.highlightedColor = primary ? new Color32(157, 56, 46, 255) : new Color32(87, 57, 42, 255);
            states.selectedColor = primary ? new Color32(147, 49, 39, 255) : new Color32(77, 52, 39, 255);
            states.pressedColor = primary ? new Color32(102, 32, 29, 255) : DarkWood;
            states.disabledColor = new Color32(57, 51, 48, 255);
            states.colorMultiplier = 1f;
            states.fadeDuration = 0.12f;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = states;
            StylePanel((Image)button.targetGraphic, border, Color.white, primary ? Gold : GoldEdge, interactive: true);
            button.targetGraphic.CrossFadeColor(states.normalColor, 0f, true, true);
        }

        public static void StyleLabel(Text label, int size, Color ink, FontStyle weight)
        {
            label.fontSize = size;
            label.color = ink;
            label.fontStyle = weight;
            label.raycastTarget = false;
        }

        /// <summary>Adds the same gold rule and woven diamond to any menu heading.</summary>
        public static void AddHeadingRule(Image rule)
        {
            rule.color = GoldEdge;
            rule.raycastTarget = false;
            RectTransform parent = rule.rectTransform;
            if (parent.Find("Woven Diamond") != null) return;

            AddDiamond(parent, "Woven Diamond", 13f, Gold);
            AddDiamond(parent, "Diamond Center", 6f, DarkWood);
        }

        static void AddDiamond(RectTransform parent, string name, float size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            RectTransform rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = Vector2.one * size;
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
