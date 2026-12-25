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

        public static FestivalMark Mark(RectTransform parent, string name, FestivalMark.Shape shape, Color tint)
        {
            var mark = parent.Find(name)?.GetComponent<FestivalMark>();
            if (mark == null)
            {
                mark = new GameObject(name, typeof(RectTransform), typeof(FestivalMark)).GetComponent<FestivalMark>();
                mark.rectTransform.SetParent(parent, false);
            }

            mark.SetDesign(shape);
            mark.color = tint;
            mark.raycastTarget = false;
            mark.SetVerticesDirty();
            return mark;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static void AddReveal(GameObject root)
        {
            if (!root.TryGetComponent<FestivalReveal>(out _)) root.AddComponent<FestivalReveal>();
        }

        public static void StyleButton(Button button, bool primary)
        {
            var rect = (RectTransform)button.transform;
            var hitArea = button.GetComponent<Image>();
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;

            Transform border = rect.Find("Border");
            if (border != null) border.gameObject.SetActive(false);

            var face = Mark(rect, "Longboat silhouette", FestivalMark.Shape.Prow, Color.white);
            Stretch(face.rectTransform);
            face.rectTransform.SetAsFirstSibling();
            button.targetGraphic = face;

            var paddle = Mark(rect, "FocusBar", FestivalMark.Shape.Paddle, Focus);
            paddle.rectTransform.anchorMin = paddle.rectTransform.anchorMax = new Vector2(0f, .5f);
            paddle.rectTransform.sizeDelta = new Vector2(22f, 21f);
            paddle.rectTransform.anchoredPosition = new Vector2(29f, 0f);
            paddle.gameObject.SetActive(false);

            ColorBlock states = button.colors;
            states.normalColor = primary ? new Color32(131, 42, 37, 255) : new Color32(39, 27, 24, 82);
            states.highlightedColor = primary ? new Color32(157, 56, 46, 255) : new Color32(87, 57, 42, 235);
            states.selectedColor = primary ? new Color32(147, 49, 39, 255) : new Color32(77, 52, 39, 242);
            states.pressedColor = primary ? new Color32(102, 32, 29, 255) : DarkWood;
            states.disabledColor = new Color32(57, 51, 48, 225);
            states.colorMultiplier = 1f;
            states.fadeDuration = 0.14f;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = states;
            face.CrossFadeColor(states.normalColor, 0f, true, true);
        }

        public static void StyleLabel(Text label, int size, Color ink, FontStyle weight, Font font = null)
        {
            if (font != null) label.font = font;
            label.fontSize = size;
            label.color = ink;
            label.fontStyle = font == null ? weight : FontStyle.Normal;
            label.raycastTarget = false;
        }
    }
}
