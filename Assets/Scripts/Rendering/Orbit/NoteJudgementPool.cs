using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // Prewarm once so chords and rapid notes keep independent labels without per-hit object creation.
    internal sealed class NoteJudgementPool
    {
        private const int Capacity = 12;
        private const float Duration = 0.55f;

        private sealed class Entry
        {
            public Text Label;
            public bool Active;
            public int Lane;
            public double FeedbackTime;
            public float ShownAt;
            public float Punch;
            public Color Tint;
        }

        private readonly Entry[] entries = new Entry[Capacity];
        private readonly OrbitBoardGraphic board;
        private int next;

        public NoteJudgementPool(OrbitBoardGraphic owner, Text styleSource)
        {
            board = owner;
            for (int i = 0; i < entries.Length; i++)
            {
                Text label = Object.Instantiate(styleSource, board.rectTransform, false);
                label.name = $"Note judgement {i + 1}";
                label.text = string.Empty;
                label.raycastTarget = false;
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = false;
                label.fontSize = 16;
                label.fontStyle = FontStyle.Bold;
                label.supportRichText = false;
                RectTransform rect = label.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(112f, 26f);
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
                label.gameObject.SetActive(false);
                entries[i] = new Entry { Label = label };
            }
        }

        public void Show(HitResult result, Color tint)
        {
            Entry entry = entries[next];
            next = (next + 1) % entries.Length;
            entry.Active = true;
            entry.Lane = result.Lane;
            entry.FeedbackTime = result.FeedbackTime;
            entry.ShownAt = Time.unscaledTime;
            entry.Punch = result.Grade == HitGrade.Perfect ? 0.2f : 0.1f;
            entry.Tint = tint;
            entry.Label.text = result.Grade.ToString().ToUpperInvariant();
            entry.Label.gameObject.SetActive(true);
            UpdateEntry(entry);
        }

        public void Update()
        {
            foreach (Entry entry in entries)
                if (entry.Active) UpdateEntry(entry);
        }

        private void UpdateEntry(Entry entry)
        {
            float age = Time.unscaledTime - entry.ShownAt;
            if (age >= Duration || !board.TryGetNoteGeometry(entry.Lane, entry.FeedbackTime,
                    out Vector2 position, out float radius))
            {
                entry.Active = false;
                entry.Label.gameObject.SetActive(false);
                return;
            }

            float rise = 14f * (1f - Mathf.Exp(-5f * age));
            position += Vector2.up * (radius + 16f + rise);
            RectTransform rect = entry.Label.rectTransform;
            // Position is in the board's local space, including its current visual kick.
            rect.localPosition = new Vector3(position.x, position.y, 0f);
            rect.localScale = Vector3.one * (1f + entry.Punch * Mathf.Exp(-18f * age) * Mathf.Cos(24f * age));
            Color tint = entry.Tint;
            tint.a *= Mathf.Clamp01((Duration - age) / 0.22f);
            entry.Label.color = tint;
        }

        public void Clear()
        {
            next = 0;
            foreach (Entry entry in entries)
            {
                entry.Active = false;
                if (entry.Label != null) entry.Label.gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            foreach (Entry entry in entries)
                if (entry.Label != null) Object.Destroy(entry.Label.gameObject);
        }
    }
}
