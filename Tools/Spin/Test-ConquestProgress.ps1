# Pure C# progress tests. Does not start Unity or read Unity's generated folders.
$ErrorActionPreference = 'Stop'
$spinProject = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinTypes = Get-Content -Raw -LiteralPath (Join-Path $spinProject 'Assets/Scripts/Gameplay/RhythmTypes.cs')
$spinProgress = Get-Content -Raw -LiteralPath (Join-Path $spinProject 'Assets/Scripts/Progress/StageProgressRecord.cs')
$spinSource = "using System;`n" + (($spinTypes + "`n" + $spinProgress) -replace '(?m)^using System;\r?\n', '')
$spinTests = @'
namespace Spin.Rhythm
{
    public static class ConquestProgressChecks
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new System.Exception(message);
        }

        private static RunResult Run(int perfect, int good = 0, int miss = 0, int combo = 0) => new RunResult
        {
            accuracy = (perfect * 100f + good * 50f) / (perfect + good + miss),
            score = perfect * 100 + good * 50, totalNotes = perfect + good + miss,
            maxCombo = combo, perfect = perfect, good = good, miss = miss
        };

        public static string Execute()
        {
            var fresh = new StageProgressRecord();
            Check(!fresh.conquered && fresh.completedRuns == 0, "A new planet must be uncharted.");
            var failed = fresh.WithCompletion(Run(69, miss: 31));
            Check(!failed.conquered && failed.completedRuns == 1, "Sub-70 completion must not conquer.");
            var boundary = failed.WithCompletion(Run(70, miss: 30));
            Check(!boundary.conquered && boundary.completedRuns == 2, "Exactly 70 percent must not conquer.");
            var clear = boundary.WithCompletion(Run(71, miss: 29));
            Check(clear.conquered && clear.completedRuns == 3, "A score above 70 percent must conquer.");
            Check(!failed.conquered && fresh.completedRuns == 0, "Snapshots must not be mutated.");
            var best = clear.WithCompletion(Run(96, miss: 4, combo: 91));
            var replay = best.WithCompletion(Run(10, miss: 90, combo: 4));
            Check(replay.conquered && replay.bestAccuracy == 96f && replay.bestScore == 9600
                && replay.bestCombo == 91 && replay.completedRuns == 5, "A poor replay must preserve conquest and bests.");
            Check(!StageProgressRecord.IsConquest(Run(0, miss: 100)), "An unattended run must not conquer.");
            Check(!StageProgressRecord.IsConquest(Run(0, good: 100)), "All Good must score only 50 percent.");
            Check(!StageProgressRecord.IsConquest(Run(45, good: 50, miss: 5)), "Mixed exact-70 result conquered.");
            Check(StageProgressRecord.IsConquest(Run(46, good: 49, miss: 5)), "A half-step above 70 percent did not conquer.");
            var scoreOnly = Run(71, miss: 29);
            scoreOnly.accuracy = 1;
            Check(StageProgressRecord.IsConquest(scoreOnly), "Clear still depends on accuracy instead of score.");
            var accuracyOnly = Run(69, miss: 31);
            accuracyOnly.accuracy = 100;
            Check(!StageProgressRecord.IsConquest(accuracyOnly), "Accuracy incorrectly granted a clear.");
            Check(!StageProgressRecord.IsConquest(new RunResult { accuracy = 100 }), "A zero-note result must not conquer.");
            var partial = Run(1);
            partial.totalNotes = 100;
            Check(partial.MaximumScore == 10000 && !StageProgressRecord.IsConquest(partial),
                "Partial progress changed the chart maximum or granted an early clear.");
            foreach (float accuracy in new[] { float.NaN, float.PositiveInfinity, -1f, 101f })
            {
                var invalid = Run(100);
                invalid.accuracy = accuracy;
                Check(!StageProgressRecord.IsConquest(invalid), "Invalid accuracy passed the clear rule.");
                Check(object.ReferenceEquals(fresh, fresh.WithCompletion(invalid)), "Invalid runs must not update progress.");
            }
            foreach (int score in new[] { -1, 10001 })
            {
                var invalid = Run(100);
                invalid.score = score;
                Check(object.ReferenceEquals(fresh, fresh.WithCompletion(invalid)), "An out-of-range score was saved.");
            }
            var legacy = new StageProgressRecord { version = 1, conquered = true, bestScore = 96000,
                bestAccuracy = 96, bestCombo = 91, completedRuns = 4 };
            var migrated = legacy.WithCurrentScoreScale();
            Check(legacy.IsValidSave && migrated.version == StageProgressRecord.CurrentVersion && migrated.bestScore == 0
                && migrated.conquered && migrated.bestAccuracy == 96 && migrated.bestCombo == 91 && migrated.completedRuns == 4,
                "Score migration lost earned access, accuracy or run history.");
            Check(legacy.bestScore == 96000 && object.ReferenceEquals(migrated, migrated.WithCurrentScoreScale()),
                "Score migration mutated an old snapshot or repeated.");
            Check(legacy.WithCompletion(Run(1)).bestScore == 100, "Legacy score leaked into the new scale.");
            Check(!new StageProgressRecord { version = 3 }.IsValidSave, "Unknown save version accepted.");
            Check(!new StageProgressRecord { bestAccuracy = float.NaN }.IsValidSave, "Corrupt accuracy accepted.");
            Check(new StageProgressRecord { completedRuns = int.MaxValue }.WithCompletion(Run(80, miss: 20)).completedRuns == int.MaxValue,
                "Run count overflowed.");
            return "PASS: strict score threshold, mixed grades, full-chart denominator, independent accuracy, legacy migration, immutable snapshots, permanent conquest, invalid data and counter overflow.";
        }
    }
}
'@
Add-Type -TypeDefinition ($spinSource + "`n" + $spinTests)
[Spin.Rhythm.ConquestProgressChecks]::Execute()
