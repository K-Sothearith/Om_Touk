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
        public static readonly Color HeritageRed = new Color32(131, 42, 37, 255);
        public static readonly Color DarkWood = new Color32(39, 27, 24, 255);
        public static readonly Color WoodInset = new Color32(61, 42, 34, 255);
        public static readonly Color Track = new Color32(13, 26, 26, 255);
        public static readonly Color PlayerRow = new Color32(70, 60, 37, 255);
        public static readonly Color Success = new Color32(146, 228, 186, 255);
        public static readonly Color Warning = new Color32(255, 162, 148, 255);

        public static readonly Color CarvedWood = new Color32(69, 51, 22, 255);

        public static readonly Vector2 CarvedButtonSize = new Vector2(318f, 56f) * 1.3f;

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

        public static void StyleButton(Button button)
        {
            var rect = (RectTransform)button.transform;
            var hitArea = button.GetComponent<Image>();
            hitArea.sprite = null;
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;

            Transform border = rect.Find("Border");
            if (border != null) border.gameObject.SetActive(false);

            var face = Mark(rect, "Longboat silhouette", FestivalMark.Shape.CarvedButtonFace, Color.white);
            Stretch(face.rectTransform);
            face.rectTransform.SetAsFirstSibling();
            button.targetGraphic = face;

            var trim = Mark(rect, "Carved trim", FestivalMark.Shape.CarvedButtonTrim, Color.white);
            Stretch(trim.rectTransform);
            trim.rectTransform.SetSiblingIndex(1);

            ColorBlock states = button.colors;
            states.normalColor = CarvedWood;
            states.highlightedColor = new Color32(104, 73, 29, 255);
            states.selectedColor = new Color32(89, 64, 26, 255);
            states.pressedColor = DarkWood;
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
