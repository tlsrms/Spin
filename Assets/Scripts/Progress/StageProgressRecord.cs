using System;

namespace Spin.Rhythm
{
    [Serializable]
    public sealed class StageProgressRecord
    {
        public const int CurrentVersion = 2;
        public const int ClearScorePercent = 70;
        public int version = CurrentVersion;
        public int completedRuns;
        public bool conquered;
        public float bestAccuracy;
        public int bestScore;
        public int bestCombo;

        public static bool IsConquest(RunResult result) => IsValid(result)
            && result.score * 100L > result.MaximumScore * ClearScorePercent;

        // The former 1000/700/300 scale cannot be compared to 100/50/0.
        // Keep earned access and accuracy records when opening an older save.
        internal StageProgressRecord WithCurrentScoreScale() => version == CurrentVersion ? this : new StageProgressRecord
        {
            completedRuns = completedRuns,
            conquered = conquered,
            bestAccuracy = bestAccuracy,
            bestCombo = bestCombo
        };

        public StageProgressRecord WithCompletion(RunResult result)
        {
            if (!IsValid(result)) return this;
            return new StageProgressRecord
            {
                completedRuns = completedRuns < int.MaxValue ? completedRuns + 1 : int.MaxValue,
                conquered = conquered || IsConquest(result),
                bestAccuracy = Math.Max(bestAccuracy, result.accuracy),
                bestScore = Math.Max(version == CurrentVersion ? bestScore : 0, result.score),
                bestCombo = Math.Max(bestCombo, Math.Max(0, result.maxCombo))
            };
        }

        public bool IsValidSave => (version == 1 || version == CurrentVersion)
            && completedRuns >= 0 && bestScore >= 0 && bestCombo >= 0
            && !float.IsNaN(bestAccuracy) && !float.IsInfinity(bestAccuracy) && bestAccuracy >= 0f && bestAccuracy <= 100f;

        private static bool IsValid(RunResult result) => !float.IsNaN(result.accuracy)
            && !float.IsInfinity(result.accuracy) && result.accuracy >= 0f && result.accuracy <= 100f
            && result.perfect >= 0 && result.great >= 0 && result.good >= 0 && result.miss >= 0
            && result.score >= 0 && result.score <= result.MaximumScore
            && result.totalNotes > 0
            && (long)result.perfect + result.great + result.good + result.miss == result.totalNotes;
    }
}
