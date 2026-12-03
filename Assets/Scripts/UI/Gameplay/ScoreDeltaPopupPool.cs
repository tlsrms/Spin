using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // Reuses a bounded set of score labels and stacks chords without allocating on each hit.
    internal sealed class ScoreDeltaPopupPool
    {
        private const float Duration = .65f;
        private sealed class Popup
        {
            public Text Label;
            public float ShownAt = float.NegativeInfinity;
            public Color Tint;
            public int Row;
        }

        private readonly Popup[] popups = new Popup[8];
        private int next;

        public ScoreDeltaPopupPool(RectTransform parent, Font font)
        {
            for (int index = 0; index < popups.Length; index++)
            {
                var element = new GameObject("Score change " + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                element.layer = parent.gameObject.layer;
                var rect = (RectTransform)element.transform;
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(0f, -32f);
                rect.sizeDelta = new Vector2(100f, 22f);
                Text label = element.GetComponent<Text>();
                label.font = font;
                label.fontSize = 14;
                label.alignment = TextAnchor.MiddleLeft;
                label.color = Color.clear;
                label.supportRichText = false;
                label.raycastTarget = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                element.SetActive(false);
                popups[index] = new Popup { Label = label };
            }
        }

        public void Show(int points, Color tint)
        {
            float now = Time.unscaledTime;
            foreach (Popup popup in popups)
                if (now - popup.ShownAt < Duration) popup.Row++;
            Popup current = popups[next];
            next = (next + 1) % popups.Length;
            current.ShownAt = now;
            current.Row = 0;
            current.Tint = tint;
            current.Label.text = points.ToString("+0;-0;0", CultureInfo.InvariantCulture);
            current.Label.gameObject.SetActive(true);
        }

        public void Update(float rightEdge)
        {
            foreach (Popup popup in popups)
            {
                float elapsed = Time.unscaledTime - popup.ShownAt;
                bool active = elapsed >= 0f && elapsed < Duration;
                if (popup.Label.gameObject.activeSelf != active) popup.Label.gameObject.SetActive(active);
                if (!active) continue;
                float travel = 1f - Mathf.Exp(-6f * elapsed);
                Color tint = popup.Tint;
                tint.a = Mathf.Clamp01((Duration - elapsed) / .28f);
                popup.Label.color = tint;
                popup.Label.rectTransform.anchoredPosition =
                    new Vector2(rightEdge + travel * 9f, -75f - popup.Row * 16f - travel * 9f);
                popup.Label.rectTransform.localScale = Vector3.one *
                    (1f + .22f * Mathf.Exp(-18f * elapsed) * Mathf.Cos(24f * elapsed));
            }
        }

        public void Clear()
        {
            next = 0;
            foreach (Popup popup in popups)
            {
                popup.ShownAt = float.NegativeInfinity;
                popup.Label.gameObject.SetActive(false);
            }
        }
    }
}
