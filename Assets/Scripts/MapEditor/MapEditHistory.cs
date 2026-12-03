using System;
using System.Collections.Generic;

namespace Spin.Rhythm
{
    // Each edit is an atomic document snapshot; selection never depends on mutable note references.
    public sealed class MapEditHistory
    {
        private const int HistoryLimit = 80;
        private readonly List<SpinMapDocument> history = new List<SpinMapDocument>();
        private int position;
        private SpinMapDocument saved;
        private readonly List<SpinTrack.Note> clipboard = new List<SpinTrack.Note>();
        public SpinMapDocument Document => history[position];
        public HashSet<int> Selection { get; } = new HashSet<int>();
        public bool IsDirty => !ReferenceEquals(Document, saved);
        public bool CanUndo => position > 0;
        public bool CanRedo => position + 1 < history.Count;

        public MapEditHistory(SpinMapDocument document, bool isSaved = false)
        {
            if (document == null || !document.TryValidate(out _)) throw new ArgumentException("Invalid map.", nameof(document));
            history.Add(document.Copy());
            if (isSaved) saved = Document;
        }

        public void MarkSaved() => saved = Document;

        public bool Commit(SpinMapDocument next, out string error)
        {
            if (next == null) { error = "No map to edit."; return false; }
            if (!next.TryValidate(out error)) return false;
            if (CanRedo) history.RemoveRange(position + 1, history.Count - position - 1);
            history.Add(next.Copy());
            if (history.Count > HistoryLimit) history.RemoveAt(0);
            position = history.Count - 1;
            Selection.Clear();
            return true;
        }

        public void Undo() { if (CanUndo) { position--; Selection.Clear(); } }
        public void Redo() { if (CanRedo) { position++; Selection.Clear(); } }

        public static float Snap(float beat, int division)
        {
            if (float.IsNaN(beat) || float.IsInfinity(beat) || division < 1) return 0;
            return Math.Max(0, (float)(Math.Round((double)beat * division, MidpointRounding.AwayFromZero) / division));
        }

        public bool Add(float beat, int lane, float duration, out string error, bool chord = false)
        {
            var next = Document.Copy();
            next.notes.Add(new SpinTrack.Note(beat, lane, duration > 0 ? NoteKind.Hold : chord ? NoteKind.Chord : NoteKind.Tap,
                LaneKey.First, duration));
            bool changed = Commit(next, out error);
            if (changed) Selection.Add(Document.notes.Count - 1);
            return changed;
        }

        public bool Delete(out string error)
        {
            error = null;
            if (Selection.Count == 0) return false;
            var next = Document.Copy();
            for (int i = next.notes.Count - 1; i >= 0; i--)
                if (Selection.Contains(i)) next.notes.RemoveAt(i);
            return Commit(next, out error);
        }

        public bool ResizeHold(int index, float endBeat, out string error)
        {
            error = null;
            if (index < 0 || index >= Document.notes.Count) return false;
            SpinTrack.Note note = Document.notes[index];
            if (note.Kind != NoteKind.Hold || endBeat <= note.Beat)
            {
                error = "The hold must end after it starts.";
                return false;
            }
            float duration = endBeat - note.Beat;
            if (duration == note.DurationBeats) return true;
            var next = Document.Copy();
            next.notes[index] = new SpinTrack.Note(note.Beat, note.Lane, note.Kind, note.Key, duration);
            if (!Commit(next, out error)) return false;
            Selection.Add(index);
            return true;
        }

        public void SelectBeatRange(float start, float end)
        {
            float first = Math.Min(start, end), last = Math.Max(start, end);
            Selection.Clear();
            for (int index = 0; index < Document.notes.Count; index++)
            {
                SpinTrack.Note note = Document.notes[index];
                if (note.Beat <= last && note.Beat + note.DurationBeats >= first) Selection.Add(index);
            }
        }

        public bool Move(float delta, int laneDelta, out string error)
        {
            error = null;
            if (Selection.Count == 0 || (delta == 0 && laneDelta == 0)) return false;
            var selected = new List<int>(Selection);
            var next = Document.Copy();
            foreach (int index in selected)
            {
                SpinTrack.Note note = next.notes[index];
                next.notes[index] = new SpinTrack.Note(note.Beat + delta, note.Lane + laneDelta,
                    note.Kind, note.Key, note.DurationBeats);
            }
            if (!Commit(next, out error)) return false;
            foreach (int index in selected) Selection.Add(index);
            return true;
        }

        public void CopySelection()
        {
            if (Selection.Count == 0) return;
            clipboard.Clear();
            float first = float.PositiveInfinity;
            foreach (int index in Selection) first = Math.Min(first, Document.notes[index].Beat);
            foreach (int index in Selection)
            {
                SpinTrack.Note note = Document.notes[index];
                clipboard.Add(new SpinTrack.Note(note.Beat - first, note.Lane, note.Kind, note.Key, note.DurationBeats));
            }
        }

        public bool Paste(float beat, out string error)
        {
            error = null;
            if (clipboard.Count == 0) return false;
            var next = Document.Copy();
            int start = next.notes.Count;
            foreach (SpinTrack.Note note in clipboard)
                next.notes.Add(new SpinTrack.Note(note.Beat + beat, note.Lane, note.Kind, note.Key, note.DurationBeats));
            if (!Commit(next, out error)) return false;
            for (int i = start; i < Document.notes.Count; i++) Selection.Add(i);
            return true;
        }
    }
}
