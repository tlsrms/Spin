using System;
using System.Collections.Generic;

namespace Spin.Rhythm
{
    // Resolves chart notes using song timestamps; it owns no Unity clock, audio or input devices.
    internal sealed class RhythmJudgement
    {
        private const double TimingEpsilon = 0.0000001;
        private readonly List<ScheduledNote> notes = new List<ScheduledNote>();
        private List<int>[] laneNotes = Array.Empty<List<int>>();
        private int[] laneCursors = Array.Empty<int>();
        private ScheduledNote[,] activeNotes = new ScheduledNote[0, 2];
        private ScheduledNote[] armedChords = Array.Empty<ScheduledNote>();
        private readonly OrbitKeyState keys = new OrbitKeyState();
        private int autoplayCursor;
        private bool publishHits = true;

        public event Action<HitResult> Judged;
        public RunStatistics Statistics { get; } = new RunStatistics();
        public IReadOnlyList<ScheduledNote> Notes => notes;
        public int LaneCount => laneNotes.Length;
        public bool IsResolved => Statistics.ResolvedNotes == notes.Count;

        // The session validates content before passing it to the judgement engine.
        public void LoadTrack(SpinTrack track, double firstNoteTime = double.NegativeInfinity)
        {
            Clear();
            laneNotes = new List<int>[track.Lanes.Count];
            laneCursors = new int[track.Lanes.Count];
            activeNotes = new ScheduledNote[track.Lanes.Count, 2];
            armedChords = new ScheduledNote[track.Lanes.Count];
            keys.Load(track.Lanes.Count);
            for (int lane = 0; lane < laneNotes.Length; lane++) laneNotes[lane] = new List<int>();
            foreach (SpinTrack.Note note in track.Notes)
            {
                double time = track.TimeAtBeat(note.Beat);
                if (time >= firstNoteTime) notes.Add(new ScheduledNote(note.Lane, time, note.Kind, note.Key,
                    track.TimeAtBeat(note.Beat + note.DurationBeats)));
            }
            notes.Sort((left, right) => left.Time.CompareTo(right.Time));
            for (int index = 0; index < notes.Count; index++) laneNotes[notes[index].Lane].Add(index);
            Statistics.Reset(notes.Count);
        }

        public void Clear()
        {
            notes.Clear();
            laneNotes = Array.Empty<List<int>>();
            laneCursors = Array.Empty<int>();
            activeNotes = new ScheduledNote[0, 2];
            armedChords = Array.Empty<ScheduledNote>();
            keys.Load(0);
            autoplayCursor = 0;
            Statistics.Reset();
        }

        public void ResetRun()
        {
            Statistics.Reset();
            foreach (ScheduledNote note in notes)
            {
                note.State = NoteState.Pending;
                note.NeedsResumePress = false;
            }
            Array.Clear(laneCursors, 0, laneCursors.Length);
            Array.Clear(activeNotes, 0, activeNotes.Length);
            Array.Clear(armedChords, 0, armedChords.Length);
            keys.Reset();
            autoplayCursor = 0;
        }

        public void AdvanceAutoplay(double time, Action<int> lanePressed, bool silent = false)
        {
            // Scrubbing reconstructs the note and hold state without replaying past sound or effects.
            publishHits = !silent;
            try
            {
                while (autoplayCursor < notes.Count && notes[autoplayCursor].Time <= time)
                {
                    ScheduledNote note = notes[autoplayCursor++];
                    ReleaseAutoplayKeys(note.Time);
                    lanePressed?.Invoke(note.Lane);
                    if (note.Kind == NoteKind.Chord)
                    {
                        PressKey(note.Lane, LaneKey.First, note.Time);
                        PressKey(note.Lane, LaneKey.Second, note.Time);
                        ReleaseKey(note.Lane, LaneKey.First, note.Time);
                        ReleaseKey(note.Lane, LaneKey.Second, note.Time);
                        continue;
                    }
                    LaneKey key = note.Key;
                    if (keys.IsPressed(note.Lane, key)) key = OrbitKeyState.Other(key);
                    PressKey(note.Lane, key, note.Time);
                    if (note.Kind == NoteKind.Tap) ReleaseKey(note.Lane, key, note.Time);
                }
                ReleaseAutoplayKeys(time);
            }
            finally { publishHits = true; }
        }

        private void ReleaseAutoplayKeys(double time)
        {
            ExpireNotes(time);
            for (int lane = 0; lane < LaneCount; lane++)
                for (int key = 0; key < 2; key++)
                    if (activeNotes[lane, key] == null) keys.Release(lane, (LaneKey)key);
        }

        // Compatibility for callers that generate a complete first-key tap rather than device edges.
        public bool PressLane(int lane, double inputTime)
        {
            if (lane < 0 || lane >= LaneCount) return false;
            LaneKey key = LaneKey.First;
            bool accepted = PressKey(lane, key, inputTime);
            ReleaseKey(lane, key, inputTime);
            return accepted;
        }

        public bool PressKey(int lane, LaneKey key, double inputTime)
        {
            if (!IsValidInput(lane, key, inputTime)) return false;
            ExpireNotes(inputTime);
            if (!keys.Press(lane, key)) return false;
            ScheduledNote active = activeNotes[lane, (int)key];
            if (active != null)
            {
                if (active.State == NoteState.Holding && active.NeedsResumePress && active.InputKey == key)
                {
                    active.NeedsResumePress = false;
                    return true;
                }
                return false;
            }
            ScheduledNote target = null;
            ScheduledNote armed = armedChords[lane];
            bool completesChord = armed != null && armed.InputKey != key && keys.IsPressed(lane, armed.InputKey)
                && Math.Abs(inputTime - armed.Time - armed.StartError) <= SpinTrack.GoodWindowSeconds + TimingEpsilon
                && Math.Abs(inputTime - armed.Time) <= SpinTrack.GoodWindowSeconds + TimingEpsilon;
            double bestError = double.PositiveInfinity;
            if (completesChord)
            {
                double secondError = inputTime - armed.Time;
                double error = Math.Abs(secondError) > Math.Abs(armed.StartError) ? secondError : armed.StartError;
                Resolve(armed, Grade(error), error, armed.Time);
                return true;
            }
            for (int cursor = laneCursors[lane]; cursor < laneNotes[lane].Count; cursor++)
            {
                ScheduledNote note = notes[laneNotes[lane][cursor]];
                if (note.Time - inputTime > SpinTrack.GoodWindowSeconds + TimingEpsilon) break;
                if (note.State != NoteState.Pending) continue;
                double error = Math.Abs(inputTime - note.Time);
                if (error <= SpinTrack.GoodWindowSeconds + TimingEpsilon && error < bestError)
                {
                    target = note;
                    bestError = error;
                }
            }
            if (target == null) return false;
            target.InputKey = key;
            target.StartError = inputTime - target.Time;
            if (target.Kind == NoteKind.Tap) Resolve(target, Grade(target.StartError), target.StartError, target.Time);
            else if (target.Kind == NoteKind.Chord) armedChords[lane] = target;
            else
            {
                target.State = NoteState.Holding;
                activeNotes[lane, (int)key] = target;
            }
            return true;
        }

        public void ReleaseKey(int lane, LaneKey key, double inputTime)
        {
            if (!IsValidInput(lane, key, inputTime)) return;
            ExpireNotes(inputTime);
            bool wasPressed = keys.IsPressed(lane, key);
            keys.Release(lane, key);
            if (armedChords[lane]?.InputKey == key) armedChords[lane] = null;
            ScheduledNote active = activeNotes[lane, (int)key];
            if (wasPressed && active != null && active.State == NoteState.Holding && active.InputKey == key)
                Resolve(active, HitGrade.Miss, double.NaN, inputTime);
        }

        public void SuspendInputs()
        {
            keys.ClearPressed();
            Array.Clear(armedChords, 0, armedChords.Length);
            foreach (ScheduledNote note in activeNotes)
                if (note != null && note.State == NoteState.Holding) note.NeedsResumePress = true;
        }

        public void ExpireNotes(double time)
        {
            if (double.IsNaN(time) || double.IsInfinity(time)) return;
            for (int lane = 0; lane < LaneCount; lane++)
            {
                for (int key = 0; key < 2; key++)
                {
                    ScheduledNote active = activeNotes[lane, key];
                    if (active != null && time >= active.EndTime)
                    {
                        bool held = !active.NeedsResumePress && keys.IsPressed(lane, active.InputKey);
                        Resolve(active, held ? Grade(active.StartError) : HitGrade.Miss,
                            held ? active.StartError : double.NaN, active.EndTime);
                    }
                }
                for (int cursor = laneCursors[lane]; cursor < laneNotes[lane].Count; cursor++)
                {
                    ScheduledNote note = notes[laneNotes[lane][cursor]];
                    if (note.State != NoteState.Pending) continue;
                    if (time - note.Time <= SpinTrack.GoodWindowSeconds + TimingEpsilon) break;
                    note.InputKey = note.Key;
                    Resolve(note, HitGrade.Miss, double.NaN, note.Time);
                }
                while (laneCursors[lane] < laneNotes[lane].Count)
                {
                    NoteState state = notes[laneNotes[lane][laneCursors[lane]]].State;
                    if (state != NoteState.Hit && state != NoteState.Missed) break;
                    laneCursors[lane]++;
                }
            }
        }

        private bool IsValidInput(int lane, LaneKey key, double time) => lane >= 0 && lane < LaneCount
            && (key == LaneKey.First || key == LaneKey.Second) && !double.IsNaN(time) && !double.IsInfinity(time);

        private HitGrade Grade(double error) => Math.Abs(error) <= SpinTrack.PerfectWindowSeconds + TimingEpsilon
            ? HitGrade.Perfect : HitGrade.Good;

        private void Resolve(ScheduledNote note, HitGrade grade, double error, double feedbackTime)
        {
            note.State = grade == HitGrade.Miss ? NoteState.Missed : NoteState.Hit;
            if (armedChords[note.Lane] == note) armedChords[note.Lane] = null;
            if (activeNotes[note.Lane, (int)note.InputKey] == note) activeNotes[note.Lane, (int)note.InputKey] = null;
            HitResult result = Statistics.Register(new HitResult(note.Lane, grade, error, note.Time,
                note.Kind, note.InputKey, feedbackTime));
            if (publishHits) Judged?.Invoke(result);
        }
    }
}
