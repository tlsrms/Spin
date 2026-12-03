using System;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [DefaultExecutionOrder(100)]
    public sealed class RhythmGameView : MonoBehaviour
    {
        [SerializeField] private RhythmSession session;
        [SerializeField] private RhythmKeyboardInput keyboardInput;
        [SerializeField] private OrbitBoardGraphic board;
        [SerializeField] private Text centerLabel;
        [SerializeField] private Text feedbackLabel;
        [Header("Feedback")]
        [SerializeField, Range(0f, 2f)] private float effectIntensity = 1f;
        [Tooltip("Small board impulse in canvas units. Zero disables movement.")]
        [SerializeField, Range(0f, 3f)] private float boardKick = 1.4f;
        [SerializeField, Range(0f, 1f)] private float handTrail = 0.45f;
        [Header("Timing debug")]
        [SerializeField] private bool showTimingDebug = true;
        [SerializeField, Min(0.1f)] private float timingDebugDuration = 1f;
        [SerializeField] private bool showTimingHistory = true;

        private static readonly Color Foreground = new Color(0.9f, 0.89f, 0.85f);
        private static readonly Color Muted = new Color(0.45f, 0.45f, 0.44f);
        private int displayedValue = -1;
        private float centerPunchedAt = float.NegativeInfinity;
        private NoteJudgementPool noteJudgements;
        private TimingHistoryPanel timingHistory;
        private TimingOffsetControl timingOffset;
        private StageProgressBar progressBar;
        private GameplayStatsHud statsHud;
        private TimingDebugFeedback timingDebug;
        private Vector3 centerBaseScale;
        private Vector3 feedbackBaseScale;
        private Vector2 feedbackBasePosition;

        private void Awake()
        {
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (Text label in GetComponentsInChildren<Text>(true))
                if (label.font == null) label.font = fallback;
            centerBaseScale = centerLabel.rectTransform.localScale;
            feedbackBaseScale = feedbackLabel.rectTransform.localScale;
            feedbackBasePosition = feedbackLabel.rectTransform.anchoredPosition;
            timingDebug = new TimingDebugFeedback(feedbackLabel);
            board.Initialize(session);
            ApplyFeedbackSettings();
            noteJudgements = new NoteJudgementPool(board, feedbackLabel);
            timingHistory = new TimingHistoryPanel(session, keyboardInput,
                (RectTransform)centerLabel.canvas.rootCanvas.transform, feedbackLabel.font);
            timingOffset = new TimingOffsetControl(session,
                (RectTransform)centerLabel.canvas.rootCanvas.transform, feedbackLabel.font);
            progressBar = new StageProgressBar(session, (RectTransform)centerLabel.canvas.rootCanvas.transform);
            statsHud = new GameplayStatsHud(session,
                (RectTransform)centerLabel.canvas.rootCanvas.transform, feedbackLabel.font);
        }

        private void OnValidate() => ApplyFeedbackSettings();

        private void ApplyFeedbackSettings()
        {
            if (board != null) board.ConfigureFeedback(effectIntensity, boardKick, handTrail);
        }

        private void OnEnable()
        {
            session.TrackChanged += RefreshState;
            session.StateChanged += RefreshState;
            session.Judged += ShowJudgement;
            RefreshState();
        }

        private void OnDisable()
        {
            session.TrackChanged -= RefreshState;
            session.StateChanged -= RefreshState;
            session.Judged -= ShowJudgement;
            ResetMotion();
            noteJudgements.Clear();
            timingHistory.Hide();
            timingOffset.Hide();
            progressBar.Hide();
            statsHud.Hide();
        }

        private void OnDestroy()
        {
            noteJudgements?.Dispose();
            timingHistory?.Dispose();
            timingOffset?.Dispose();
            progressBar?.Dispose();
            statsHud?.Dispose();
        }

        private void RefreshState()
        {
            if (session.State == SessionState.Paused || session.State == SessionState.Invalid
                || session.JudgementHistory.Count == 0) statsHud.ResetFeedback();
            // An early first hit can happen during the count-in; keep it when the song reaches zero.
            bool keepHitFeedback = session.State == SessionState.Playing && timingDebug.IsVisible;
            displayedValue = -1;
            if (!keepHitFeedback) timingDebug.Clear();
            if (session.State != SessionState.Playing && session.State != SessionState.Finished)
                noteJudgements.Clear();
            ResetMotion();
            centerLabel.text = string.Empty;
            centerLabel.rectTransform.anchoredPosition = new Vector2(0f, session.State == SessionState.Paused ? 56f : 0f);
            centerLabel.fontSize = 32;
            centerLabel.color = Foreground;

            switch (session.State)
            {
                case SessionState.Paused:
                    centerLabel.text = "PAUSED";
                    centerLabel.fontSize = 18;
                    centerLabel.color = Muted;
                    break;
                case SessionState.Finished:
                    feedbackLabel.text = StageProgressRecord.IsConquest(session.GetResult()) ? "CLEAR" : "FAILED";
                    feedbackLabel.color = Muted;
                    break;
                case SessionState.Invalid:
                    centerLabel.text = "!";
                    break;
            }
        }

        private void Update()
        {
            timingHistory.Update(showTimingHistory && session.State == SessionState.Finished);
            timingOffset.Update();
            progressBar.Update();
            statsHud.Update();
            int value;
            if (session.State == SessionState.CountIn)
            {
                value = Math.Max(1, session.CountInRemaining);
                if (displayedValue != value)
                {
                    centerLabel.text = value.ToString();
                    centerPunchedAt = Time.unscaledTime;
                }
                displayedValue = value;
            }

            UpdateMotion();
            noteJudgements.Update();
            timingDebug.Update(showTimingDebug, timingDebugDuration);
        }

        private void ShowJudgement(HitResult result)
        {
            Color tint = JudgementPalette.For(result);
            noteJudgements.Show(result, tint);
            statsHud.ShowJudgement(result);
            if (showTimingDebug) timingDebug.Show(result, keyboardInput.ResultLabel(result));
        }

        private void ResetMotion()
        {
            centerPunchedAt = float.NegativeInfinity;
            centerLabel.rectTransform.localScale = centerBaseScale;
            feedbackLabel.rectTransform.localScale = feedbackBaseScale;
            feedbackLabel.rectTransform.anchoredPosition = feedbackBasePosition;
        }

        private void UpdateMotion()
        {
            float now = Time.unscaledTime;
            centerLabel.rectTransform.localScale = centerBaseScale * (1f + Punch(now - centerPunchedAt) * 0.18f);
        }

        private static float Punch(float age)
        {
            if (age < 0f || age > 0.3f) return 0f;
            return Mathf.Exp(-18f * age) * Mathf.Cos(24f * age);
        }

    }
}
