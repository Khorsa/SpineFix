using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SpineApp
{
    internal static class UiFactory
    {
        public static RectTransform CreateRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = 5;
            var rectTransform = (RectTransform)gameObject.transform;
            rectTransform.SetParent(parent, false);
            rectTransform.localScale = Vector3.one;
            return rectTransform;
        }

        public static void Stretch(RectTransform rectTransform, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.offsetMin = new Vector2(left, bottom);
            rectTransform.offsetMax = new Vector2(-right, -top);
        }

        public static Text CreateText(
            string name,
            Transform parent,
            Font font,
            string text,
            int fontSize,
            Color color,
            TextAnchor alignment)
        {
            RectTransform rectTransform = CreateRect(name, parent);
            Stretch(rectTransform);

            var label = rectTransform.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.alignByGeometry = false;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        public static Button CreateSurfaceButton(
            string name,
            Transform parent,
            Sprite backgroundSprite,
            Color backgroundColor,
            UnityAction onClick)
        {
            RectTransform rectTransform = CreateRect(name, parent);
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var image = rectTransform.gameObject.AddComponent<Image>();
            image.sprite = backgroundSprite;
            image.type = Image.Type.Sliced;
            image.color = backgroundColor;
            image.raycastTarget = true;

            var button = rectTransform.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            SetButtonColors(button);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            return button;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Font font,
            Sprite backgroundSprite,
            Color backgroundColor,
            Color labelColor,
            Vector2 size,
            int fontSize,
            UnityAction onClick)
        {
            Button button = CreateSurfaceButton(name, parent, backgroundSprite, backgroundColor, onClick);
            RectTransform rectTransform = (RectTransform)button.transform;
            rectTransform.sizeDelta = size;

            Text text = CreateText("Label", rectTransform, font, label, fontSize, labelColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 18f, 18f, 8f, 8f);
            text.fontStyle = FontStyle.Normal;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return button;
        }

        public static void SetButtonColors(Button button)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.45f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        public static void FitLabel(Button button, int minFontSize, int maxFontSize)
        {
            Text label = button.GetComponentInChildren<Text>();
            if (label == null)
            {
                return;
            }

            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minFontSize;
            label.resizeTextMaxSize = maxFontSize;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }
    }
}
