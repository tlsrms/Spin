using System;
using System.Collections.Generic;

namespace Spin.Rhythm
{
    // Owns run results; chart timing, playback and presentation do not affect this state.
    internal sealed class RunStatistics
    {
        private readonly int[] gradeCounts = new int[4];
        private readonly List<HitResult> history = new List<HitResult>();

        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int ResolvedNotes => history.Count;
        public IReadOnlyList<HitResult> History => history;
        // Preserve the legacy Great accuracy weight independently of its score value.
        public float Accuracy => ResolvedNotes == 0 ? 100f
            : (float)((GradeCount(HitGrade.Perfect) * 100.0 + GradeCount(HitGrade.Great) * 70.0
                + GradeCount(HitGrade.Good) * 50.0) / ResolvedNotes);

        public int GradeCount(HitGrade grade) => gradeCounts[(int)grade];

        public void Reset(int capacity = 0)
        {
            Score = Combo = MaxCombo = 0;
            history.Clear();
            if (history.Capacity < capacity) history.Capacity = capacity;
            Array.Clear(gradeCounts, 0, gradeCounts.Length);
        }

        public HitResult Register(HitResult result)
        {
            float previousAccuracy = Accuracy;
            gradeCounts[(int)result.Grade]++;
            if (result.Grade == HitGrade.Miss) Combo = 0;
            else
            {
                Combo++;
                MaxCombo = Math.Max(MaxCombo, Combo);
                Score += result.ScoreDelta;
            }
            // Add the judgement before calculating its accuracy delta so it contributes to the denominator.
            history.Add(result);
            result = result.WithAccuracyDelta(Accuracy - previousAccuracy);
            history[history.Count - 1] = result;
            return result;
        }

        public RunResult Snapshot(string trackName, int totalNotes) => new RunResult
        {
            trackName = trackName,
            score = Score,
            totalNotes = totalNotes,
            maxCombo = MaxCombo,
            accuracy = Accuracy,
            perfect = GradeCount(HitGrade.Perfect),
            great = GradeCount(HitGrade.Great),
            good = GradeCount(HitGrade.Good),
            miss = GradeCount(HitGrade.Miss)
        };
    }
}
