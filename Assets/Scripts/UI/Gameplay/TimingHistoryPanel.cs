using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // Only visible after a completed run. Reuse a small window of rows even for long charts.
    internal sealed class TimingHistoryPanel : IDisposable
    {
        private const int MaxRows = 30;
        private const float Width = 280f;
        private const float RowHeight = 22f;
        private const float HeaderHeight = 44f;
        private const float FooterHeight = 12f;
        private static readonly Color Foreground = new Color(0.9f, 0.89f, 0.85f);
        private static readonly Color Muted = new Color(0.48f, 0.49f, 0.52f);

        private sealed class Row
        {
            public Text Number;
            public Text Key;
            public Text Error;
            public Text Grade;

            public void SetActive(bool active)
            {
                Number.gameObject.SetActive(active);
                Key.gameObject.SetActive(active);
                Error.gameObject.SetActive(active);
                Grade.gameObject.SetActive(active);
            }
        }

        private readonly RhythmSession session;
        private readonly RhythmKeyboardInput input;
        private readonly RectTransform canvas;
        private readonly RectTransform root;
        private readonly RectTransform scrollThumb;
        private readonly Text rangeLabel;
        private readonly Row[] rows = new Row[MaxRows];
        private readonly List<HitResult> results = new List<HitResult>();
        private int firstRow;
        private int visibleRows;
        private float canvasHeight = -1f;

        public TimingHistoryPanel(RhythmSession session, RhythmKeyboardInput input, RectTransform canvas, Font font)
        {
            this.session = session;
            this.input = input;
            this.canvas = canvas;
            root = NewRect("Timing history", canvas);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one;
            root.anchoredPosition = new Vector2(-24f, -24f);
            var background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.025f, 0.028f, 0.037f, 0.98f);
            background.raycastTarget = false;
            root.gameObject.SetActive(false);

            Text title = MakeText("Title", font, 14, 12f, 12f, 130f, Foreground);
            title.text = "TIMING";
            rangeLabel = MakeText("Range", font, 12, 150f, 12f, 114f, Muted);
            rangeLabel.alignment = TextAnchor.MiddleRight;
            for (int i = 0; i < rows.Length; i++)
            {
                float y = HeaderHeight + i * RowHeight;
                rows[i] = new Row
                {
                    Number = MakeText($"Number {i}", font, 12, 12f, y, 32f, Muted),
                    Key = MakeText($"Key {i}", font, 14, 48f, y, 22f, Foreground),
                    Error = MakeText($"Error {i}", font, 15, 72f, y, 102f, Foreground),
                    Grade = MakeText($"Grade {i}", font, 11, 186f, y, 78f, Muted)
                };
                rows[i].Error.alignment = TextAnchor.MiddleRight;
                rows[i].Grade.alignment = TextAnchor.MiddleRight;
            }
            scrollThumb = NewRect("Scroll position", root);
            scrollThumb.anchorMin = scrollThumb.anchorMax = scrollThumb.pivot = new Vector2(0f, 1f);
            var thumb = scrollThumb.gameObject.AddComponent<Image>();
            thumb.color = Muted;
            thumb.raycastTarget = false;
        }

        public void Update(bool visible)
        {
            if (!visible) { Hide(); return; }
            bool refresh = false;
            if (!root.gameObject.activeSelf)
            {
                results.Clear();
                results.AddRange(session.JudgementHistory);
                // Keep chart order; F precedes J for a chord.
                results.Sort((left, right) => left.FeedbackTime != right.FeedbackTime
                    ? left.FeedbackTime.CompareTo(right.FeedbackTime) : left.Lane.CompareTo(right.Lane));
                firstRow = 0;
                root.gameObject.SetActive(true);
                refresh = true;
            }
            if (canvasHeight != canvas.rect.height)
            {
                canvasHeight = canvas.rect.height;
                // Leave the bottom-right offset control visible below the scrolling results.
                float height = Mathf.Clamp(canvasHeight - 136f, HeaderHeight + FooterHeight + RowHeight,
                    HeaderHeight + FooterHeight + MaxRows * RowHeight);
                root.sizeDelta = new Vector2(Width, height);
                visibleRows = Mathf.Clamp(Mathf.FloorToInt((height - HeaderHeight - FooterHeight) / RowHeight), 1, MaxRows);
                refresh = true;
            }

            int requestedRow = firstRow;
            float wheel = Mouse.current == null ? 0f : Mouse.current.scroll.ReadValue().y;
            if (wheel != 0f) requestedRow += wheel > 0f ? -3 : 3;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame) requestedRow--;
                if (keyboard.downArrowKey.wasPressedThisFrame) requestedRow++;
                if (keyboard.pageUpKey.wasPressedThisFrame) requestedRow -= visibleRows;
                if (keyboard.pageDownKey.wasPressedThisFrame) requestedRow += visibleRows;
                if (keyboard.homeKey.wasPressedThisFrame) requestedRow = 0;
                if (keyboard.endKey.wasPressedThisFrame) requestedRow = results.Count;
            }
            requestedRow = Mathf.Clamp(requestedRow, 0, Mathf.Max(0, results.Count - visibleRows));
            if (requestedRow != firstRow) { firstRow = requestedRow; refresh = true; }
            if (refresh) RefreshRows();
        }

        private void RefreshRows()
        {
            int shown = Mathf.Min(visibleRows, results.Count - firstRow);
            rangeLabel.text = results.Count == 0 ? "0 / 0" : $"{firstRow + 1}-{firstRow + shown} / {results.Count}";
            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                row.SetActive(i < shown);
                if (i >= shown) continue;
                HitResult result = results[firstRow + i];
                bool missed = result.Grade == HitGrade.Miss;
                row.Number.text = (firstRow + i + 1).ToString("000", CultureInfo.InvariantCulture);
                row.Key.text = input.ResultLabel(result);
                row.Key.color = session.Track.Lanes[result.Lane].Color;
                row.Error.text = !result.HasTimingError ? "-- ms"
                    : (result.ErrorSeconds * 1000.0).ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture) + " ms";
                row.Error.color = missed ? Muted : Foreground;
                row.Grade.text = result.Grade.ToString().ToUpperInvariant();
                row.Grade.color = JudgementPalette.For(result);
            }

            bool scrollable = results.Count > visibleRows;
            scrollThumb.gameObject.SetActive(scrollable);
            if (!scrollable) return;
            float trackHeight = visibleRows * RowHeight;
            float thumbHeight = Mathf.Max(16f, trackHeight * visibleRows / results.Count);
            float progress = (float)firstRow / (results.Count - visibleRows);
            scrollThumb.sizeDelta = new Vector2(2f, thumbHeight);
            scrollThumb.anchoredPosition = new Vector2(Width - 5f, -HeaderHeight - progress * (trackHeight - thumbHeight));
        }

        public void Hide()
        {
            if (root != null && root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
        }

        private Text MakeText(string name, Font font, int size, float x, float y, float width, Color tint)
        {
            RectTransform rect = NewRect(name, root);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, RowHeight);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = tint;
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
    }
}
