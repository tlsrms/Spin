using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // Combines simultaneous lane errors into one label and controls its visible lifetime.
    internal sealed class TimingDebugFeedback
    {
        private readonly Text label;
        private readonly string[] samples = new string[SpinTrack.MaxLanes];
        private readonly StringBuilder text = new StringBuilder(128);
        private double feedbackTime = double.NaN;
        private float shownAt = -1f;

        public bool IsVisible => shownAt >= 0f;

        public TimingDebugFeedback(Text label) => this.label = label;

        public void Show(HitResult result, string keyLabel)
        {
            if (result.FeedbackTime != feedbackTime) Array.Clear(samples, 0, samples.Length);
            feedbackTime = result.FeedbackTime;
            shownAt = Time.unscaledTime;
            string milliseconds = !result.HasTimingError ? "--" :
                (result.ErrorSeconds * 1000.0).ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture);
            samples[result.Lane] = $"{keyLabel} {milliseconds} ms";
            text.Clear();
            foreach (string sample in samples)
            {
                if (sample == null) continue;
                if (text.Length > 0) text.Append("   ");
                text.Append(sample);
            }
            label.text = text.ToString();
            label.color = JudgementPalette.For(result);
        }

        public void Update(bool enabled, float duration)
        {
            if (!IsVisible) return;
            if (!enabled) { Hide(); return; }
            float elapsed = Time.unscaledTime - shownAt;
            Color tint = label.color;
            tint.a = Mathf.Clamp01((duration - elapsed) / .2f);
            label.color = tint;
            if (elapsed >= duration) Hide();
        }

        public void Clear()
        {
            Hide();
            feedbackTime = double.NaN;
            Array.Clear(samples, 0, samples.Length);
        }

        private void Hide()
        {
            label.text = string.Empty;
            shownAt = -1f;
        }
    }
}
