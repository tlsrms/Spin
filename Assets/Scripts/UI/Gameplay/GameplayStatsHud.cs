using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // Always visible for a valid track, including pause and results. No scene wiring is required.
    internal sealed class GameplayStatsHud : IDisposable
    {
        private static readonly Color RestColor = OrbitBoardGraphic.Cream;
        private readonly RhythmSession session;
        private readonly RectTransform root;
        private readonly Text scoreEcho;
        private readonly Text scoreLabel;
        private readonly Text comboLabel;
        private readonly ScoreDeltaPopupPool deltas;
        private int displayedScore = -1;
        private int displayedCombo = -1;
        private float comboPunchedAt = float.NegativeInfinity;
        private float scorePunchedAt = float.NegativeInfinity;
        private Color judgementTint;
        private bool missed;

        public GameplayStatsHud(RhythmSession session, RectTransform canvas, Font font)
        {
            this.session = session;
            var element = new GameObject("Score and combo", typeof(RectTransform));
            element.layer = canvas.gameObject.layer;
            root = (RectTransform)element.transform;
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = root.sizeDelta = Vector2.zero;
            scoreEcho = CreateLabel("Score afterglow", font, 32, -44f, 42f, Color.clear);
            scoreLabel = CreateLabel("Score", font, 32, -44f, 42f, RestColor);
            comboLabel = CreateLabel("Combo", font, 38, 0f, 64f, RestColor);
            comboLabel.fontStyle = FontStyle.BoldAndItalic;
            comboLabel.supportRichText = true;
            scoreLabel.fontStyle = scoreEcho.fontStyle = FontStyle.Bold;
            comboLabel.rectTransform.anchorMin = comboLabel.rectTransform.anchorMax =
                comboLabel.rectTransform.pivot = new Vector2(.5f, .5f);
            deltas = new ScoreDeltaPopupPool(root, font);
            Update();
        }

        public void ShowJudgement(HitResult result)
        {
            // Use the event's own delta: chords and expiry can emit several results in one frame.
            float now = Time.unscaledTime;
            scorePunchedAt = now;
            judgementTint = JudgementPalette.For(result);
            missed = result.Grade == HitGrade.Miss;
            deltas.Show(result.ScoreDelta, judgementTint);
            Update();
        }

        public void Update()
        {
            bool visible = session.Track != null && session.State != SessionState.Invalid;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            int score = session.Score;
            if (displayedScore != score)
            {
                scoreLabel.text = score.ToString("N0", CultureInfo.InvariantCulture);
                scoreEcho.text = scoreLabel.text;
                displayedScore = score;
            }
            // The centered countdown gets the playfield to itself before the song starts.
            bool showCombo = session.State != SessionState.CountIn && session.State != SessionState.Finished;
            if (comboLabel.gameObject.activeSelf != showCombo) comboLabel.gameObject.SetActive(showCombo);
            int combo = session.Combo;
            if (displayedCombo != combo)
            {
                if (combo > displayedCombo && displayedCombo >= 0) comboPunchedAt = Time.unscaledTime;
                else comboPunchedAt = float.NegativeInfinity;
                comboLabel.text = combo.ToString(CultureInfo.InvariantCulture) + " <size=14>COMBO</size>";
                displayedCombo = combo;
            }
            float age = Time.unscaledTime - comboPunchedAt;
            float punch = session.IsRunning && age >= 0f && age < .25f
                ? Mathf.Exp(-18f * age) * Mathf.Cos(24f * age) * .1f : 0f;
            comboLabel.rectTransform.localScale = Vector3.one * (1f + punch);
            AnimateScore();
            deltas.Update(Mathf.Max(scoreLabel.preferredWidth, 60f) * .5f + 10f);
        }

        private void AnimateScore()
        {
            float age = Time.unscaledTime - scorePunchedAt;
            float spring = age >= 0f && age < .45f ? Mathf.Exp(-13f * age) * Mathf.Cos(27f * age) : 0f;
            float flash = age >= 0f ? Mathf.Clamp01(1f - age / .5f) : 0f;
            scoreLabel.color = Color.Lerp(RestColor, judgementTint, flash);
            scoreLabel.rectTransform.localScale = new Vector3(1f + spring * .11f, 1f + spring * .17f, 1f);
            float shake = missed && age < .3f ? Mathf.Sin(age * 75f) * Mathf.Exp(-17f * age) * 3f : 0f;
            scoreLabel.rectTransform.anchoredPosition = new Vector2(shake, -44f + spring * 2f);
            float glow = age >= 0f ? Mathf.Clamp01(1f - age / .3f) : 0f;
            Color echoTint = judgementTint;
            echoTint.a = glow * glow * .24f;
            scoreEcho.color = echoTint;
            scoreEcho.rectTransform.localScale = Vector3.one * (1.06f + (1f - glow) * .12f);
        }

        public void ResetFeedback()
        {
            scorePunchedAt = comboPunchedAt = float.NegativeInfinity;
            scoreLabel.color = RestColor;
            scoreLabel.rectTransform.localScale = Vector3.one;
            scoreLabel.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            scoreEcho.color = Color.clear;
            comboLabel.rectTransform.localScale = Vector3.one;
            deltas.Clear();
        }

        private Text CreateLabel(string name, Font font, int size, float y, float height, Color tint)
        {
            var element = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            element.layer = root.gameObject.layer;
            var rect = (RectTransform)element.transform;
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(320f, height);
            Text label = element.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = tint;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        public void Hide()
        {
            ResetFeedback();
            if (root != null) root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
