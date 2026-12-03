using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapTimelineGraphic : Graphic, IPointerDownHandler, IPointerUpHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        public MapEditorController Owner { get; set; }
        private const float Gutter = 92f, Header = 88f;
        private const float SectionTop = 27f, SectionHeight = 16f;
        private float LaneHeight => (rectTransform.rect.height - Header) * .5f;
        private Text[] beatLabels, laneLabels;
        private readonly List<Text> sectionLabels = new List<Text>();
        private Text densityLabel;
        private bool renderingLimited;
        private bool dragging, moving, boxing, seeking, panning, crossedDragThreshold, grabbingHoldEnd;
        private Vector2 panPosition;
        private float startBeat, endBeat, boxStartBeat, boxEndBeat;
        private int startLane, endLane;
        private SpinMapDocument pendingHoldDocument;
        private float pendingHoldBeat;
        private int pendingHoldLane, pendingHoldIndex = -1;
        private bool HasPendingHold => Owner.HoldTool && ReferenceEquals(pendingHoldDocument, Owner.History.Document);
        private static bool Shift => Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        private static bool Control => Keyboard.current != null && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed);

        public void Initialize(MapEditorController owner)
        {
            Owner = owner;
            raycastTarget = true;
            beatLabels = new Text[65];
            for (int i = 0; i < beatLabels.Length; i++) beatLabels[i] = MapEditorUI.Label(transform, "", 0, 3, 44, 24, 13);
            MapEditorUI.Label(transform, "Sections", 12, SectionTop, 72, SectionHeight, 12).color = MapEditorUI.Muted;
            MapEditorUI.Label(transform, "Audio", 12, 51, 72, 24, 14).color = MapEditorUI.Muted;
            laneLabels = new[]
            {
                MapEditorUI.Label(transform, "Inner\nF / E", 12, 0, 72, 40, 14),
                MapEditorUI.Label(transform, "Outer\nJ / I", 12, 0, 72, 40, 14)
            };
            laneLabels[0].color = MapEditorUI.Inner;
            laneLabels[1].color = MapEditorUI.Outer;
            densityLabel = MapEditorUI.Label(transform, "", 0, 65, 200, 22, 13);
        }

        public float X(float beat) => rectTransform.rect.xMin + Gutter
            + (beat - Owner.FirstVisibleBeat) / Owner.VisibleBeats * (rectTransform.rect.width - Gutter);
        private float Y(int lane) => rectTransform.rect.yMax - Header - LaneHeight * (lane + .5f);
        private float ReadBeat(Vector2 local) => Owner.FirstVisibleBeat
            + (local.x - rectTransform.rect.xMin - Gutter) / (rectTransform.rect.width - Gutter) * Owner.VisibleBeats;
        private Vector2 Local(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position, data.pressEventCamera, out Vector2 local);
            return local;
        }
        private int ReadLane(Vector2 local) => Mathf.Clamp(Mathf.FloorToInt((rectTransform.rect.yMax - local.y - Header) / LaneHeight), 0, 1);

        public void Refresh()
        {
            if (Owner == null || beatLabels == null) return;
            if (pendingHoldDocument != null && !HasPendingHold) CancelHoldPlacement();
            densityLabel.text = renderingLimited ? "Dense view: zoom in" : "";
            densityLabel.rectTransform.anchoredPosition = new Vector2(rectTransform.rect.width - 214, -64);
            for (int lane = 0; lane < laneLabels.Length; lane++)
                laneLabels[lane].rectTransform.anchoredPosition = new Vector2(12, -Header - LaneHeight * (lane + .5f) + 20);
            int first = Mathf.CeilToInt(Owner.FirstVisibleBeat);
            float pixelsPerBeat = (rectTransform.rect.width - Gutter) / Owner.VisibleBeats;
            int labelStride = pixelsPerBeat >= 56 ? 1 : pixelsPerBeat >= 14 ? 4 : 16;
            Debug.Assert(pixelsPerBeat * labelStride >= 48, "SPIN: Timeline labels need enough space at every zoom level.", this);
            for (int i = 0; i < beatLabels.Length; i++)
            {
                float beat = first + i;
                bool visible = X(beat) + 48 <= rectTransform.rect.xMax && (first + i) % labelStride == 0;
                beatLabels[i].gameObject.SetActive(visible);
                if (!visible) continue;
                beatLabels[i].text = beat < 0 ? beat.ToString("0") : $"{(int)beat / 4 + 1}:{(int)beat % 4 + 1}";
                beatLabels[i].rectTransform.anchoredPosition = new Vector2(X(beat) - rectTransform.rect.xMin + 4, -3);
            }
            RefreshSections();
            SetVerticesDirty();
        }

        private void RefreshSections()
        {
            Rect bounds = rectTransform.rect;
            int visible = 0;
            var sections = Owner.History.Document.sections;
            for (int index = 0; index < sections.Count; index++)
            {
                SectionBounds(index, bounds, out float left, out float right);
                if (right - left < 36) continue;
                if (visible == sectionLabels.Count)
                    sectionLabels.Add(MapEditorUI.Label(transform, "", 0, SectionTop, 0, SectionHeight, 12));
                Text label = sectionLabels[visible++];
                label.gameObject.SetActive(true);
                label.text = sections[index].name;
                label.rectTransform.anchoredPosition = new Vector2(left - bounds.xMin + 4, -SectionTop);
                label.rectTransform.sizeDelta = new Vector2(right - left - 8, SectionHeight);
            }
            for (int index = visible; index < sectionLabels.Count; index++)
                sectionLabels[index].gameObject.SetActive(false);
        }

        private void SectionBounds(int index, Rect bounds, out float left, out float right)
        {
            var map = Owner.History.Document;
            left = Mathf.Max(bounds.xMin + Gutter, X(map.sections[index].beat));
            right = Owner.AudioLength > 0 ? Mathf.Min(bounds.xMax, X(map.BeatAtTime(Owner.AudioLength))) : bounds.xMax;
            if (index + 1 < map.sections.Count) right = Mathf.Min(right, X(map.sections[index + 1].beat));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Owner == null || Owner.History == null) return;
            Rect r = rectTransform.rect;
            float left = r.xMin + Gutter, right = r.xMax;
            for (int lane = 0; lane < 2; lane++)
            {
                Color tint = lane == 0 ? MapEditorUI.Inner : MapEditorUI.Outer;
                Line(mesh, new Vector2(left, Y(lane)), new Vector2(right, Y(lane)), LaneHeight - 2, Alpha(tint, .09f));
                Line(mesh, new Vector2(r.xMin + 2, Y(lane) - 24), new Vector2(r.xMin + 2, Y(lane) + 24), 3, tint);
            }
            Line(mesh, new Vector2(r.xMin, r.yMax - Header), new Vector2(right, r.yMax - Header), 1, MapEditorUI.Divider);
            int division = Owner.Division;
            float step = 1f / division;
            float first = Mathf.Ceil(Owner.FirstVisibleBeat * division) * step;
            for (float beat = first; beat <= Owner.FirstVisibleBeat + Owner.VisibleBeats + .001f; beat += step)
            {
                bool whole = Mathf.Abs(beat - Mathf.Round(beat)) < .001f;
                bool bar = whole && Mathf.RoundToInt(beat) % 4 == 0;
                if (!whole && (right - left) / Owner.VisibleBeats / division < 8) continue;
                Line(mesh, new Vector2(X(beat), r.yMax - 28), new Vector2(X(beat), r.yMin), bar ? 1.5f : 1,
                    new Color(.72f, .72f, .72f, bar ? .48f : whole ? .25f : .12f));
            }
            DrawWave(mesh, r, left, right);
            float sectionY = r.yMax - SectionTop - SectionHeight * .5f;
            for (int index = 0; index < Owner.History.Document.sections.Count; index++)
            {
                SectionBounds(index, r, out float sectionLeft, out float sectionRight);
                if (sectionRight > sectionLeft)
                    Line(mesh, new Vector2(sectionLeft, sectionY), new Vector2(sectionRight, sectionY), SectionHeight,
                        index % 2 == 0 ? new Color(.22f, .22f, .22f) : new Color(.30f, .30f, .30f));
            }
            renderingLimited = false;
            for (int index = 0; index < Owner.History.Document.notes.Count; index++)
            {
                // shortcut: dense views cap geometry, use pixel aggregation when dense charts need full overview.
                if (mesh.currentVertCount > 58000) { renderingLimited = true; break; }
                SpinTrack.Note note = Owner.History.Document.notes[index];
                DrawNote(mesh, note.Beat, note.Lane, note.DurationBeats,
                    Owner.History.Selection.Contains(index) ? Color.white : note.Lane == 0 ? MapEditorUI.Inner : MapEditorUI.Outer,
                    1f, note.Kind == NoteKind.Chord);
            }
            if (HasPendingHold && mesh.currentVertCount < 60000)
            {
                float length = pendingHoldIndex < 0 ? 1f / Owner.Division : Owner.History.Document.notes[pendingHoldIndex].DurationBeats;
                if (dragging && !boxing && !seeking && (!grabbingHoldEnd || crossedDragThreshold))
                    length = Mathf.Max(1f / Owner.Division, endBeat - pendingHoldBeat);
                DrawNote(mesh, pendingHoldBeat, pendingHoldLane, length, Color.white, .6f);
            }
            else if (dragging && !moving && !boxing && !seeking && Owner.ActiveTool.HasValue)
                DrawNote(mesh, Mathf.Min(startBeat, endBeat), startLane,
                    Owner.HoldTool ? Mathf.Max(1f / Owner.Division, Mathf.Abs(endBeat - startBeat)) : 0,
                    Color.white, .45f, Owner.ActiveTool == NoteKind.Chord);
            if (dragging && moving)
                foreach (int index in Owner.History.Selection)
                {
                    if (mesh.currentVertCount > 60000) break;
                    SpinTrack.Note note = Owner.History.Document.notes[index];
                    int lane = note.Lane + endLane - startLane;
                    if (lane >= 0 && lane < 2) DrawNote(mesh, note.Beat + endBeat - startBeat, lane, note.DurationBeats,
                        Color.white, .4f, note.Kind == NoteKind.Chord);
                }
            if (boxing && crossedDragThreshold)
            {
                float firstX = Mathf.Clamp(X(Mathf.Min(boxStartBeat, boxEndBeat)), left, right);
                float lastX = Mathf.Clamp(X(Mathf.Max(boxStartBeat, boxEndBeat)), left, right);
                float centerY = r.yMin + LaneHeight;
                if (firstX < lastX)
                    Line(mesh, new Vector2(firstX, centerY), new Vector2(lastX, centerY), LaneHeight * 2, new Color(1, 1, 1, .18f));
            }
            float cursorX = X(Owner.CursorBeat);
            if (cursorX >= left && cursorX <= right)
            {
                Line(mesh, new Vector2(cursorX, r.yMin), new Vector2(cursorX, r.yMax), 2, Color.white);
                int start = mesh.currentVertCount;
                mesh.AddVert(new Vector2(cursorX - 5, r.yMax), Color.white, Vector2.zero);
                mesh.AddVert(new Vector2(cursorX + 5, r.yMax), Color.white, Vector2.zero);
                mesh.AddVert(new Vector2(cursorX, r.yMax - 7), Color.white, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
            }
        }

        private void DrawWave(VertexHelper mesh, Rect r, float left, float right)
        {
            if (Owner.Waveform == null || Owner.AudioLength <= 0) return;
            SpinMapDocument map = Owner.History.Document;
            for (int x = 0; x < (int)(right - left); x += 3)
            {
                float beat = Owner.FirstVisibleBeat + x / (right - left) * Owner.VisibleBeats;
                double time = map.TimeAtBeat(beat);
                if (time < 0 || time >= Owner.AudioLength) continue;
                int index = Mathf.Clamp((int)(time / Owner.AudioLength * Owner.Waveform.Length), 0, Owner.Waveform.Length - 1);
                float peak = Owner.Waveform[index] * 18f;
                float centerY = r.yMax - 63;
                Line(mesh, new Vector2(left + x, centerY - peak), new Vector2(left + x, centerY + peak + 1), 2,
                    new Color(.72f, .72f, .72f, .9f));
            }
        }

        private void DrawNote(VertexHelper mesh, float beat, int lane, float duration, Color tint, float opacity, bool chord = false)
        {
            float left = rectTransform.rect.xMin + Gutter + 6, right = rectTransform.rect.xMax - 6;
            float x = X(beat), tail = X(beat + duration), y = Y(lane);
            if (tail < left - 6 || x > right + 6) return;
            if (duration > 0)
            {
                Line(mesh, new Vector2(Mathf.Clamp(x, left, right), y), new Vector2(Mathf.Clamp(tail, left, right), y),
                    12, Alpha(tint, opacity * .8f));
                if (tail >= left && tail <= right) Ring(mesh, new Vector2(tail, y), 6, 2, Alpha(tint, opacity), 12);
            }
            if (x >= left - 6 && x <= right + 6)
            {
                var center = new Vector2(x, y);
                Color stroke = chord ? OrbitBoardGraphic.ChordTint(lane) : tint;
                Disc(mesh, center, 10, Alpha(tint, opacity * .16f), 20);
                Ring(mesh, center, 11, 3, Alpha(stroke, opacity), 20);
                if (chord) Ring(mesh, center, 6, 2, Alpha(stroke, opacity), 20);
            }
        }

        private int Hit(float beat, int lane)
        {
            float tolerance = Owner.VisibleBeats * 13 / (rectTransform.rect.width - Gutter);
            for (int i = Owner.History.Document.notes.Count - 1; i >= 0; i--)
            {
                SpinTrack.Note note = Owner.History.Document.notes[i];
                if (note.Lane == lane && beat >= note.Beat - tolerance && beat <= note.Beat + note.DurationBeats + tolerance) return i;
            }
            return -1;
        }

        private int HitHoldEnd(float beat, int lane)
        {
            float closest = Owner.VisibleBeats * 13 / (rectTransform.rect.width - Gutter);
            int hit = -1;
            for (int index = 0; index < Owner.History.Document.notes.Count; index++)
            {
                SpinTrack.Note note = Owner.History.Document.notes[index];
                if (note.Kind != NoteKind.Hold || note.Lane != lane) continue;
                float distance = Mathf.Abs(beat - note.Beat - note.DurationBeats);
                if (distance > closest || distance > Mathf.Abs(beat - note.Beat)) continue;
                closest = distance;
                hit = index;
            }
            return hit;
        }

        public bool CancelHoldPlacement()
        {
            bool wasPending = HasPendingHold;
            pendingHoldDocument = null;
            pendingHoldIndex = -1;
            SetVerticesDirty();
            return wasPending;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (Owner == null || Owner.Busy || dragging || panning) return;
            if (data.button != PointerEventData.InputButton.Left && data.button != PointerEventData.InputButton.Right) return;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Vector2 local = Local(data);
            if (data.button == PointerEventData.InputButton.Right)
            {
                panning = true;
                panPosition = local;
                return;
            }
            if (local.x < rectTransform.rect.xMin + Gutter) return;
            Owner.PausePreview();
            float rawBeat = ReadBeat(local);
            crossedDragThreshold = grabbingHoldEnd = false;
            startBeat = endBeat = MapEditHistory.Snap(rawBeat, Owner.Division);
            startLane = endLane = ReadLane(local);
            if (Shift)
            {
                CancelHoldPlacement();
                boxStartBeat = boxEndBeat = rawBeat;
                boxing = dragging = true;
                return;
            }
            seeking = local.y > rectTransform.rect.yMax - Header;
            if (seeking) { Owner.Seek(rawBeat); dragging = true; return; }
            if (HasPendingHold)
            {
                dragging = true;
                return;
            }
            int hit = Hit(rawBeat, startLane);
            if (hit >= 0 && Control)
            {
                if (!Owner.History.Selection.Add(hit)) Owner.History.Selection.Remove(hit);
                Owner.RefreshSelection();
                return;
            }
            int holdEnd = Owner.HoldTool && !Control ? HitHoldEnd(rawBeat, startLane) : -1;
            if (holdEnd >= 0)
            {
                var note = Owner.History.Document.notes[holdEnd];
                BeginHoldPlacement(note.Beat, note.Lane, holdEnd);
                Owner.History.Selection.Clear();
                Owner.History.Selection.Add(holdEnd);
                Owner.RefreshSelection();
                Owner.SetStatus("Drag the hold end or click its new beat. Esc cancels.");
                grabbingHoldEnd = true;
                dragging = true;
                return;
            }
            moving = hit >= 0;
            if (moving)
            {
                if (!Owner.History.Selection.Contains(hit)) { Owner.History.Selection.Clear(); Owner.History.Selection.Add(hit); }
            }
            else Owner.History.Selection.Clear();
            Owner.Seek(startBeat);
            dragging = moving || Owner.ActiveTool.HasValue;
            Debug.Assert(!dragging || moving || Owner.ActiveTool.HasValue,
                "SPIN: With both input tools off, a blank lane must not begin note placement.", this);
            Owner.RefreshSelection();
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (dragging && data.button == PointerEventData.InputButton.Left) crossedDragThreshold = true;
        }
        public void OnDrag(PointerEventData data)
        {
            if (Owner == null || Owner.Busy) return;
            if (panning && data.button == PointerEventData.InputButton.Right)
            {
                Vector2 position = Local(data);
                var document = Owner.History.Document;
                Owner.Scroll((panPosition.x - position.x) / (rectTransform.rect.width - Gutter) * Owner.VisibleBeats);
                panPosition = position;
                Debug.Assert(ReferenceEquals(document, Owner.History.Document), "SPIN: Panning must not edit notes or history.", this);
                return;
            }
            if (!dragging || data.button != PointerEventData.InputButton.Left) return;
            Vector2 local = Local(data);
            float beat = ReadBeat(local);
            endBeat = MapEditHistory.Snap(beat, Owner.Division);
            endLane = ReadLane(local);
            if (boxing) boxEndBeat = beat;
            if (seeking) Owner.Seek(beat);
            SetVerticesDirty();
        }

        private void Finish(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Right) { panning = false; return; }
            if (!dragging || data.button != PointerEventData.InputButton.Left) return;
            if (crossedDragThreshold) OnDrag(data);
            dragging = false;
            if (seeking) { seeking = false; return; }
            if (moving) Owner.MoveSelection(endBeat - startBeat, endLane - startLane);
            else if (boxing)
            {
                if (crossedDragThreshold) Owner.History.SelectBeatRange(boxStartBeat, boxEndBeat);
                else if (Local(data).y <= rectTransform.rect.yMax - Header)
                {
                    int hit = Hit(boxStartBeat, startLane);
                    if (hit >= 0 && !Owner.History.Selection.Add(hit)) Owner.History.Selection.Remove(hit);
                }
                Owner.RefreshSelection();
            }
            else if (Owner.HoldTool) FinishHoldPlacement();
            else if (Owner.ActiveTool.HasValue) Owner.AddNote(Mathf.Min(startBeat, endBeat), startLane, 0);
            moving = boxing = false;
            SetVerticesDirty();
        }

        private void BeginHoldPlacement(float beat, int lane, int index = -1)
        {
            pendingHoldDocument = Owner.History.Document;
            pendingHoldBeat = beat;
            pendingHoldLane = lane;
            pendingHoldIndex = index;
        }

        private void FinishHoldPlacement()
        {
            if (HasPendingHold)
            {
                if (grabbingHoldEnd && !crossedDragThreshold) return;
                if (endBeat <= pendingHoldBeat)
                {
                    Owner.SetStatus("Click a beat after the start of the hold.", true);
                    return;
                }
                bool saved = pendingHoldIndex < 0
                    ? Owner.AddNote(pendingHoldBeat, pendingHoldLane, endBeat - pendingHoldBeat)
                    : Owner.SetHoldEnd(pendingHoldIndex, endBeat);
                if (saved) CancelHoldPlacement();
            }
            else if (startBeat != endBeat)
                Owner.AddNote(Mathf.Min(startBeat, endBeat), startLane, Mathf.Abs(endBeat - startBeat));
            else
            {
                BeginHoldPlacement(startBeat, startLane);
                Owner.SetStatus("Click the end beat for the hold. Esc cancels.");
            }
        }

        public void OnPointerUp(PointerEventData data) => Finish(data);
        public void OnEndDrag(PointerEventData data) => Finish(data);
        public void OnScroll(PointerEventData data)
        {
            if (Owner == null || Owner.Busy || dragging || panning || data.scrollDelta.y == 0) return;
            Owner.Zoom(data.scrollDelta.y > 0 ? .8f : 1.25f, ReadBeat(Local(data)));
        }

        protected override void OnDisable()
        {
            dragging = moving = boxing = seeking = panning = false;
            pendingHoldDocument = null;
            base.OnDisable();
        }
    }
}
