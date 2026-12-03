using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // A small persistent control, independent of whether either timing-debug display is enabled.
    internal sealed class TimingOffsetControl : IDisposable
    {
        private static readonly Color Foreground = new Color(0.9f, 0.89f, 0.85f);
        private static readonly Color Muted = new Color(0.48f, 0.49f, 0.52f);
        private readonly RhythmSession session;
        private readonly RectTransform root;
        private readonly Text valueLabel;
        private readonly Button decrease;
        private readonly Button reset;
        private readonly Button increase;
        private readonly GraphicRaycaster ownedRaycaster;
        private int displayedOffset = int.MinValue;
        private bool wasEditable;
        private bool initialized;

        public TimingOffsetControl(RhythmSession session, RectTransform canvas, Font font)
        {
            this.session = session;
            root = NewRect("Timing offset control", canvas);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 0f);
            root.anchoredPosition = new Vector2(-24f, 24f);
            root.sizeDelta = new Vector2(280f, 40f);
            var background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.025f, 0.028f, 0.037f, 0.96f);
            background.raycastTarget = false;

            valueLabel = MakeLabel(root, "Offset value", font, 14, 12f, 6f, 140f, 28f);
            decrease = MakeButton("Decrease offset", "-", font, 158f, () => Adjust(-1));
            reset = MakeButton("Reset offset", "0", font, 192f, () => session.SetTimingOffset(0));
            increase = MakeButton("Increase offset", "+", font, 226f, () => Adjust(1));

            if (canvas.GetComponent<GraphicRaycaster>() == null)
                ownedRaycaster = canvas.gameObject.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null)
            {
                var pointerInput = new GameObject("Gameplay pointer input", typeof(EventSystem));
                pointerInput.transform.SetParent(root, false);
                pointerInput.GetComponent<EventSystem>().sendNavigationEvents = false;
                pointerInput.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            Update();
        }

        public void Update()
        {
            bool visible = session.State != SessionState.Invalid;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            bool editable = session.CanAdjustTimingOffset;
            if (initialized && displayedOffset == session.TimingOffsetMs && wasEditable == editable) return;
            initialized = true;
            displayedOffset = session.TimingOffsetMs;
            wasEditable = editable;
            valueLabel.text = "OFFSET " + displayedOffset.ToString("+0;-0;0", CultureInfo.InvariantCulture) + " ms";
            valueLabel.color = editable ? Foreground : Muted;
            decrease.interactable = editable && displayedOffset > -250;
            reset.interactable = editable && displayedOffset != 0;
            increase.interactable = editable && displayedOffset < 250;
        }

        private void Adjust(int direction)
        {
            Keyboard keyboard = Keyboard.current;
            bool shift = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            session.SetTimingOffset(session.TimingOffsetMs + direction * (shift ? 25 : 5));
            Update();
        }

        private Button MakeButton(string name, string text, Font font, float x, UnityAction onClick)
        {
            RectTransform rect = NewRect(name, root);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -6f);
            rect.sizeDelta = new Vector2(28f, 28f);
            var background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(0.14f, 0.16f, 0.2f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(onClick);
            Text label = MakeLabel(rect, "Label", font, 16, 0f, 0f, 28f, 28f);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private static Text MakeLabel(RectTransform parent, string name, Font font, int size,
            float x, float y, float width, float height)
        {
            RectTransform rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = Foreground;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.supportRichText = false;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var element = new GameObject(name, typeof(RectTransform));
            element.layer = parent.gameObject.layer;
            var rect = (RectTransform)element.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            if (ownedRaycaster != null) UnityEngine.Object.Destroy(ownedRaycaster);
        }
    }
}
