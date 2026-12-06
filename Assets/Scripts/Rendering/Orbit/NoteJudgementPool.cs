using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // Reuse scene labels so chords and rapid notes keep independent feedback.
    internal sealed class NoteJudgementPool
    {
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

        private readonly Entry[] entries;
        private readonly OrbitBoardGraphic board;
        private int next;

        public NoteJudgementPool(OrbitBoardGraphic owner, Text[] labels)
        {
            board = owner;
            entries = new Entry[labels.Length];
            for (int index = 0; index < entries.Length; index++)
                entries[index] = new Entry { Label = labels[index] };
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
    }
}
