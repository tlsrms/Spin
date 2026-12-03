using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // Small local layout vocabulary for the runtime editor; no scene or prefab dependencies.
    internal static class MapEditorUI
    {
        public static readonly Color Background = new Color(.065f, .065f, .065f);
        public static readonly Color Panel = new Color(.105f, .105f, .105f);
        public static readonly Color Foreground = new Color(.93f, .93f, .93f);
        public static readonly Color Muted = new Color(.66f, .66f, .66f);
        public static readonly Color Divider = new Color(.23f, .23f, .23f);
        public static readonly Color Inner = new Color(.16f, .76f, 1f);
        public static readonly Color Outer = new Color(1f, .52f, .22f);
        public static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var result = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            result.SetParent(parent, false);
            result.anchorMin = result.anchorMax = new Vector2(0, 1);
            result.pivot = new Vector2(0, 1);
            result.anchoredPosition = new Vector2(x, -y);
            result.sizeDelta = new Vector2(width, height);
            return result;
        }

        public static Image Box(Transform parent, string name, float x, float y, float width, float height, Color tint)
        {
            var image = Rect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = tint;
            return image;
        }

        public static Text Label(Transform parent, string text, float x, float y, float width, float height, int size = 16)
        {
            var label = Rect(parent, "Label", x, y, width, height).gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.color = Foreground;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        public static Button Button(Transform parent, string text, float x, float y, float width, UnityAction action, bool primary = false)
        {
            var image = Box(parent, text, x, y, width, 32,
                primary ? new Color(.30f, .30f, .30f) : new Color(.17f, .17f, .17f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = new Color(.88f, .88f, .88f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(.7f, .7f, .7f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(.6f, .6f, .6f, .5f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            button.onClick.AddListener(action);
            var label = Label(image.transform, text, 6, 0, width - 12, 32, 15);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        public static void Select(Button button, bool selected)
        {
            button.image.color = selected ? new Color(.31f, .31f, .31f) : Panel;
            Text label = button.GetComponentInChildren<Text>();
            label.color = selected ? Foreground : Muted;
            label.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }

        public static InputField Field(Transform parent, string label, float x, float y, float width, string value,
            UnityAction<string> changed = null)
        {
            Label(parent, label, x, y, width, 20, 14).color = Muted;
            var image = Box(parent, label + " input", x, y + 24, width, 34, new Color(.15f, .15f, .15f));
            var field = image.gameObject.AddComponent<InputField>();
            var text = Label(image.transform, "", 10, 2, width - 20, 30, 16);
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            field.textComponent = text;
            field.targetGraphic = image;
            field.customCaretColor = true;
            field.caretColor = Foreground;
            field.selectionColor = new Color(.65f, .65f, .65f, .4f);
            field.characterLimit = 4000;
            field.text = value;
            if (changed != null) field.onEndEdit.AddListener(changed);
            return field;
        }
    }
}
