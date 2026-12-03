# Pure C# model checks with in-memory progress. Does not launch Unity or change saves.
$ErrorActionPreference = 'Stop'
$spinProject = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinSource = "using System;`nusing System.Collections.Generic;`nusing UnityEngine;`n"
foreach ($spinPath in @(
    'Assets/Scripts/Gameplay/RhythmTypes.cs',
    'Assets/Scripts/Progress/StageProgressRecord.cs',
    'Assets/Scripts/StageSelection/StageSelectionModel.cs',
    'Assets/Scripts/StageSelection/ChapterGalaxy.cs',
    'Assets/Scripts/StageSelection/StageCatalogBuilder.cs',
    'Assets/Scripts/StageSelection/StageSelectionNavigator.cs'
)) {
    $spinPart = Get-Content -Raw -LiteralPath (Join-Path $spinProject $spinPath)
    $spinSource += [regex]::Replace($spinPart, '(?m)^using .*;\r?\n', '')
}
$spinSource += @'
namespace UnityEngine
{
    public static class Debug
    {
        public static readonly List<string> Warnings = new List<string>();
        public static void LogWarning(string text, object context) => Warnings.Add(text);
    }
    public static class Mathf { public static int Clamp(int value, int minimum, int maximum) => Math.Max(minimum, Math.Min(maximum, value)); }
}
namespace Spin.Rhythm
{
    public sealed class SpinTrack
    {
        public string name, ProgressId;
        public bool Valid = true;
        public StageProgressRecord Save = new StageProgressRecord();
        public bool TryValidate(out string error) { error = Valid ? null : "Invalid fixture chart"; return Valid; }
    }
    public sealed class SpinLevel
    {
        public int Number;
        public List<SpinTrack> Tracks = new List<SpinTrack>();
    }
    public sealed class SpinChapter
    {
        public int Number;
        public string DisplayName = "Progression test";
        public List<SpinLevel> Levels = new List<SpinLevel>();
    }
    public sealed class SpinStageCatalog
    {
        public List<SpinChapter> Chapters = new List<SpinChapter>();
    }
    public static class StageProgressStore
    {
        public static StageProgressRecord Get(SpinTrack track) => track.Save;
    }
    public static class StageSystemProgressionChecks
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
        private static StageSelectionNavigator Navigate(List<StageSystem> systems)
        {
            var counts = new int[systems.Count];
            for (int index = 0; index < counts.Length; index++) counts[index] = systems[index].UnlockedStageCount;
            return new StageSelectionNavigator(counts);
        }
        public static string Execute()
        {
            CatalogValidation();
            var chapter = new SpinChapter();
            int[] lengths = { 4, 5, 6, 6, 5 };
            for (int system = 0; system < lengths.Length; system++)
            {
                var level = new SpinLevel { Number = system };
                for (int stage = 0; stage < lengths[system]; stage++)
                    level.Tracks.Add(new SpinTrack { name = system + "-" + stage, ProgressId = system + "-" + stage });
                chapter.Levels.Add(level);
            }
            List<StageSystem> systems = StageCatalogBuilder.BuildSystems(chapter, new HashSet<SpinTrack>(), new HashSet<string>());
            foreach (StageSystem system in systems)
                Check(system.UnlockedStageCount == 1 && system.Conquest == 0f && system.IsStageUnlocked(0)
                    && !system.IsStageUnlocked(1) && !system.IsStageUnlocked(-1), "Fresh systems must expose only one outer stage.");
            var fresh = Navigate(systems);
            fresh.Restore(0, 99, true);
            Check(fresh.StageIndex == 0 && !fresh.Move(1) && !fresh.Move(-1), "W/S must not select locked inner stages.");
            fresh.LeaveSystem();
            Check(fresh.Move(-1) && fresh.SystemIndex == 4, "System travel must remain independent of stage locks.");

            for (int systemIndex = 0; systemIndex < systems.Count; systemIndex++)
            {
                StageSystem system = systems[systemIndex];
                SpinTrack first = system.Planets[0].Track;
                first.Save = first.Save.WithCompletion(new RunResult { accuracy = 50f, good = 1, score = 50, totalNotes = 1 });
                Check(system.UnlockedStageCount == 1 && system.Conquest == 0f, "An uncleared result must not unlock or decorate the next orbit.");
                for (int stage = 0; stage < system.Planets.Count; stage++)
                {
                    SpinTrack track = system.Planets[stage].Track;
                    track.Save = track.Save.WithCompletion(new RunResult { accuracy = 100f, perfect = 1, score = 100, totalNotes = 1 });
                    int unlocked = Math.Min(system.Planets.Count, stage + 2);
                    Check(system.UnlockedStageCount == unlocked && system.IsStageUnlocked(stage), "Each clear must retain replay access and reveal exactly the next inner stage.");
                    Check(Math.Abs(system.Conquest - (stage + 1f) / system.Planets.Count) < .0001f, "Restoration must increase once per distinct clear.");
                    if (unlocked < system.Planets.Count) Check(!system.IsStageUnlocked(unlocked), "Stages beyond the frontier must remain locked.");
                    var returned = Navigate(systems);
                    returned.Restore(systemIndex, 999, true);
                    Check(returned.StageIndex == unlocked - 1, "Returning or stale selections must clamp to an open stage.");
                    Check(returned.Move(1) && returned.StageIndex == 0, "S must wrap within the open stages.");
                    Check(returned.Move(-1) && returned.StageIndex == unlocked - 1, "W must wrap within the open stages.");
                    float beforeReplay = system.Conquest;
                    track.Save = track.Save.WithCompletion(new RunResult { accuracy = 100f, perfect = 1, score = 100, totalNotes = 1 });
                    Check(system.Conquest == beforeReplay, "Replaying a clear must not add restoration twice.");
                }
                Check(system.Conquest == 1f && system.UnlockedStageCount == system.Planets.Count,
                    "The final clear must finish restoration.");
                if (systemIndex + 1 < systems.Count)
                    Check(systems[systemIndex + 1].UnlockedStageCount == 1 && systems[systemIndex + 1].Conquest == 0,
                        "Each system must retain its own progression.");
            }
            var legacy = new StageSystem(chapter.Levels[0]);
            for (int index = 0; index < 4; index++)
                legacy.Planets.Add(new StagePlanet(new SpinTrack(), index + 1, index == 3));
            legacy.Planets[2].Track.Save.conquered = true;
            Check(legacy.UnlockedStageCount == 4 && legacy.Conquest == .25f,
                "Existing inner clears must preserve access without pretending the whole system is complete.");
            legacy.PreviewClearedCount(0);
            Check(legacy.UnlockedStageCount == 1 && legacy.Conquest == 0f, "Preview can show a fresh system without changing saves.");
            legacy.PreviewClearedCount(4);
            Check(legacy.Conquest == 1f && legacy.FinaleConquered, "Completion preview must include the finale reward.");
            legacy.RestoreSavedProgress();
            Check(legacy.Conquest == .25f && !legacy.FinaleConquered && !legacy.HasDebugProgress,
                "Leaving a preview must restore the actual saved progression.");
            var empty = new StageSystem(new SpinLevel());
            Check(empty.UnlockedStageCount == 0 && empty.Conquest == 0 && !empty.IsStageUnlocked(0), "Empty systems must remain safe.");
            return "PASS: catalog validation/deduplication, five independent systems, unlocking, restoration, saved selections, navigation and legacy saves.";
        }

        private static void CatalogValidation()
        {
            Check(StageCatalogBuilder.Build(null).Count == 0, "A missing catalog must remain safe.");
            var shared = new SpinTrack { name = "shared", ProgressId = "shared" };
            var finale = new SpinTrack { name = "finale", ProgressId = "finale" };
            var later = new SpinTrack { name = "later", ProgressId = "later" };
            var chapter = new SpinChapter { Number = 1 };
            var level = new SpinLevel { Number = 0 };
            level.Tracks.AddRange(new[] { null, shared, new SpinTrack { name = "invalid", ProgressId = "bad", Valid = false },
                shared, new SpinTrack { name = "copied ID", ProgressId = "shared" }, finale });
            chapter.Levels.AddRange(new[] { null, level, new SpinLevel { Number = 0 }, new SpinLevel { Number = 1 } });
            var second = new SpinChapter { Number = 2 };
            var secondLevel = new SpinLevel { Number = 0 };
            secondLevel.Tracks.AddRange(new[] { shared, new SpinTrack { name = "copied across chapters", ProgressId = "finale" }, later });
            second.Levels.Add(secondLevel);
            var catalog = new SpinStageCatalog();
            catalog.Chapters.AddRange(new[] { null, chapter, new SpinChapter { Number = 1 }, second, new SpinChapter { Number = 3 } });
            Debug.Warnings.Clear();
            List<ChapterGalaxy> galaxies = StageCatalogBuilder.Build(catalog);
            Check(galaxies.Count == 2 && galaxies[0].Systems.Count == 1 && galaxies[1].Systems.Count == 1,
                "Invalid, duplicate or empty entries changed catalog structure.");
            StageSystem first = galaxies[0].Systems[0];
            Check(first.Planets.Count == 2 && first.Planets[0].Track == shared && first.Planets[1].Track == finale,
                "Catalog validation lost valid tracks or retained invalid/duplicate tracks.");
            Check(first.Planets[0].Number == 2 && first.Planets[1].Number == 6 && first.Planets[1].IsMainStage,
                "Filtered entries changed authored stage numbers or finale identity.");
            Check(galaxies[1].StageCount == 1 && galaxies[1].Contains(later) && !galaxies[1].Contains(shared),
                "Track/ID deduplication did not span chapters.");
            Check(Debug.Warnings.Count == 5, "Catalog validation lost its warnings.");
        }
    }
}
'@
Add-Type -TypeDefinition $spinSource
[Spin.Rhythm.StageSystemProgressionChecks]::Execute()
