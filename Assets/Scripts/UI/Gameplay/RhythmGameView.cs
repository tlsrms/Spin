using System;
using UnityEngine;
using UnityEngine.InputSystem.UI;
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
        [SerializeField] private Text trackLabel;
        [SerializeField] private Text tempoLabel;
        [Header("Gameplay HUD")]
        [SerializeField] private RectTransform progressBarRoot;
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private RectTransform statsRoot;
        [SerializeField] private Text scoreEcho;
        [SerializeField] private Text scoreLabel;
        [SerializeField] private Text comboLabel;
        [SerializeField] private Text[] scoreDeltaLabels;
        [SerializeField] private Text[] noteJudgementLabels;

        [Header("Timing Panels")]
        [SerializeField] private RectTransform timingHistoryRoot;
        [SerializeField] private RectTransform timingScrollThumb;
        [SerializeField] private Text timingRangeLabel;
        [SerializeField] private TimingHistoryPanel.Row[] timingHistoryRows;
        [SerializeField] private RectTransform timingOffsetRoot;
        [SerializeField] private Text timingOffsetLabel;
        [SerializeField] private Button decreaseOffset;
        [SerializeField] private Button resetOffset;
        [SerializeField] private Button increaseOffset;
        [SerializeField] private InputSystemUIInputModule pointerInput;

        [Header("Feedback")]
        [SerializeField, Range(0f, 2f)] private float effectIntensity = 1f;
        [Tooltip("Small board impulse in canvas units. Zero disables movement.")]
        [SerializeField, Range(0f, 3f)] private float boardKick = 1.4f;
        [Header("Timing debug")]
        [SerializeField] private bool showTimingDebug = true;
        [SerializeField, Min(0.1f)] private float timingDebugDuration = 1f;
        [SerializeField] private bool showTimingHistory = true;

        private static readonly Color Foreground = OrbitBoardGraphic.Cream;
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
        private RectTransform layout;
        private RectTransform canvasRect;

        private void Awake()
        {
            layout = (RectTransform)board.transform.parent;
            canvasRect = (RectTransform)centerLabel.canvas.rootCanvas.transform;
            FitLayout();
            centerBaseScale = centerLabel.rectTransform.localScale;
            feedbackBaseScale = feedbackLabel.rectTransform.localScale;
            feedbackBasePosition = feedbackLabel.rectTransform.anchoredPosition;
            timingDebug = new TimingDebugFeedback(feedbackLabel);
            board.Initialize(session);
            ApplyFeedbackSettings();
            noteJudgements = new NoteJudgementPool(board, noteJudgementLabels);
            timingHistory = new TimingHistoryPanel(session, keyboardInput, canvasRect, timingHistoryRoot,
                timingScrollThumb, timingRangeLabel, timingHistoryRows);
            timingOffset = new TimingOffsetControl(session, timingOffsetRoot, timingOffsetLabel,
                decreaseOffset, resetOffset, increaseOffset, pointerInput);
            progressBar = new StageProgressBar(session, progressBarRoot, progressFill);
            statsHud = new GameplayStatsHud(session, statsRoot, scoreEcho, scoreLabel, comboLabel, scoreDeltaLabels);
        }

        private void OnValidate() => ApplyFeedbackSettings();

        private void ApplyFeedbackSettings()
        {
            if (board != null) board.ConfigureFeedback(effectIntensity, boardKick);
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

        private void OnDestroy() => timingOffset?.Dispose();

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
            if (trackLabel != null) trackLabel.text = session.Track == null ? "" : session.Track.DisplayName;
            if (tempoLabel != null) tempoLabel.text = session.Track == null ? "" : $"{session.Track.Bpm:0.#} BPM";

            switch (session.State)
            {
                case SessionState.Paused:
                    centerLabel.text = "BROADCAST PAUSED";
                    centerLabel.fontSize = 18;
                    centerLabel.color = Muted;
                    break;
                case SessionState.Finished:
                    RunResult result = session.GetResult();
                    bool clear = StageProgressRecord.IsConquest(result);
                    centerLabel.text = clear ? "CLEAR" : "FAILED";
                    centerLabel.color = clear ? OrbitBoardGraphic.ChordTint(0) : OrbitBoardGraphic.ChordTint(1);
                    feedbackLabel.text = $"{(clear ? "SIGNAL DELIVERED" : "SIGNAL LOST")}    /    {result.accuracy:0.#}%    /    MAX COMBO  {result.maxCombo}";
                    feedbackLabel.color = Foreground;
                    break;
                case SessionState.Invalid:
                    centerLabel.text = "!";
                    break;
            }
        }

        private void Update()
        {
            FitLayout();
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

        private void FitLayout()
        {
            float fit = Mathf.Min(canvasRect.rect.width / layout.rect.width, canvasRect.rect.height / layout.rect.height);
            layout.localScale = Vector3.one * Mathf.Max(.01f, fit);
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
