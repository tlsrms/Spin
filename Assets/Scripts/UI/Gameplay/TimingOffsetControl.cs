using System;
using System.Globalization;
using UnityEngine;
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
        private int displayedOffset = int.MinValue;
        private bool wasEditable;
        private bool initialized;

        public TimingOffsetControl(RhythmSession session, RectTransform root, Text valueLabel,
            Button decrease, Button reset, Button increase, InputSystemUIInputModule pointerInput)
        {
            this.session = session;
            this.root = root;
            this.valueLabel = valueLabel;
            this.decrease = decrease;
            this.reset = reset;
            this.increase = increase;
            decrease.onClick.AddListener(Decrease);
            reset.onClick.AddListener(Reset);
            increase.onClick.AddListener(Increase);

            if (EventSystem.current == null)
            {
                if (pointerInput.actionsAsset == null) pointerInput.AssignDefaultActions();
                pointerInput.gameObject.SetActive(true);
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

        private void Decrease() => Adjust(-1);
        private void Increase() => Adjust(1);
        private void Reset() => session.SetTimingOffset(0);

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (decrease != null) decrease.onClick.RemoveListener(Decrease);
            if (reset != null) reset.onClick.RemoveListener(Reset);
            if (increase != null) increase.onClick.RemoveListener(Increase);
        }
    }
}
