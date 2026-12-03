using System;

namespace Spin.Rhythm
{
    public enum SessionState { Ready, CountIn, Playing, Paused, Finished, Invalid }
    public enum HitGrade { Perfect, Great, Good, Miss }
    public enum NoteState { Pending, Hit, Missed, Holding }
    // Keep the retired Flick value (2) invalid in serialized charts.
    public enum NoteKind { Tap, Hold, Chord = 3 }
    // Fixed key slots: F/E inside (blue), J/I outside (orange).
    public enum LaneKey { First, Second }

    public static class RhythmScoring
    {
        public const int PerfectPoints = 100;
        public const int GoodPoints = 50;

        public static int For(HitGrade grade)
        {
            switch (grade)
            {
                case HitGrade.Perfect: return PerfectPoints;
                case HitGrade.Great:
                case HitGrade.Good: return GoodPoints;
                default: return 0;
            }
        }
    }

    public sealed class ScheduledNote
    {
        public int Lane { get; }
        public double Time { get; }
        public double EndTime { get; }
        public NoteKind Kind { get; }
        public LaneKey Key { get; }
        public NoteState State { get; internal set; }
        public LaneKey InputKey { get; internal set; }
        internal double StartError { get; set; }
        internal bool NeedsResumePress { get; set; }

        internal ScheduledNote(int lane, double time, NoteKind kind, LaneKey key, double endTime)
        {
            Lane = lane;
            Time = time;
            EndTime = endTime;
            Kind = kind;
            Key = key;
        }
    }

    public readonly struct HitResult
    {
        public int Lane { get; }
        public HitGrade Grade { get; }
        public double ErrorSeconds { get; }
        // Every judgement belongs to a chart note. Misses have no input timing error.
        public double NoteTime { get; }
        public double FeedbackTime { get; }
        public NoteKind Kind { get; }
        public LaneKey Key { get; }
        public bool HasTimingError => !double.IsNaN(ErrorSeconds);
        // Percentage points from this one judgement, including simultaneous inputs and note expiry.
        public float AccuracyDelta { get; }
        public int ScoreDelta => RhythmScoring.For(Grade);

        public HitResult(int lane, HitGrade grade, double errorSeconds, double noteTime)
            : this(lane, grade, errorSeconds, noteTime, NoteKind.Tap, LaneKey.First, noteTime) { }

        public HitResult(int lane, HitGrade grade, double errorSeconds, double noteTime,
            NoteKind kind, LaneKey key, double feedbackTime)
            : this(lane, grade, errorSeconds, noteTime, kind, key, feedbackTime, 0f) { }

        private HitResult(int lane, HitGrade grade, double errorSeconds, double time,
            NoteKind kind, LaneKey key, double feedbackTime, float accuracyDelta)
        {
            Lane = lane;
            Grade = grade;
            ErrorSeconds = errorSeconds;
            NoteTime = time;
            FeedbackTime = feedbackTime;
            Kind = kind;
            Key = key;
            AccuracyDelta = accuracyDelta;
        }

        internal HitResult WithAccuracyDelta(float delta)
            => new HitResult(Lane, Grade, ErrorSeconds, NoteTime, Kind, Key, FeedbackTime, delta);
    }

    // A snapshot can be passed to a results scene without keeping the gameplay scene alive.
    [Serializable]
    public struct RunResult
    {
        public string trackName;
        public int score;
        public int totalNotes;
        public int maxCombo;
        public int perfect;
        public int great;
        public int good;
        public int miss;
        public float accuracy;

        public long MaximumScore => (long)totalNotes * RhythmScoring.PerfectPoints;
    }
}
