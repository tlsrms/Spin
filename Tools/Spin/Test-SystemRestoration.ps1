# Exercises selection progression without Unity or the player's saved preferences.
$ErrorActionPreference = 'Stop'
$spinProject = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinModel = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $spinProject 'Assets/Scripts/StageSelection/StageSelectionModel.cs')
$spinNavigation = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $spinProject 'Assets/Scripts/StageSelection/StageSelectionNavigator.cs')
$spinStubs = @'
using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine
{
    public static class Mathf { public static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value)); }
    public static class Debug { public static void LogWarning(string message, object context) { } }
}
namespace Spin.Rhythm
{
    public sealed class StageProgressRecord { public bool conquered; public float bestAccuracy; }
    public sealed class SpinTrack
    {
        public string name = "test", ProgressId = Guid.NewGuid().ToString();
        public readonly StageProgressRecord Saved = new StageProgressRecord();
        public bool TryValidate(out string error) { error = null; return true; }
    }
    public sealed class SpinLevel
    {
        public int Number;
        public IReadOnlyList<SpinTrack> Tracks = new SpinTrack[0];
    }
    public sealed class SpinChapter
    {
        public string DisplayName = "Restoration test";
        public IReadOnlyList<SpinLevel> Levels = new SpinLevel[0];
    }
    public static class StageProgressStore { public static StageProgressRecord Get(SpinTrack track) => track.Saved; }
}
'@
$spinChecks = @'
namespace Spin.Rhythm
{
    public static class SystemRestorationChecks
    {
        private static void Check(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }
        private static StageSystem Create(int count)
        {
            var system = new StageSystem(new SpinLevel());
            for (int index = 0; index < count; index++)
                system.Planets.Add(new StagePlanet(new SpinTrack(), index + 1, index == count - 1));
            return system;
        }
        public static string Execute()
        {
            foreach (int total in new[] { 1, 4, 5, 6 })
            {
                var system = Create(total);
                Check(system.UnlockedStageCount == 1 && system.Conquest == 0f && !system.FinaleConquered,
                    "A fresh system must have one outer stage and no completion gas.");
                for (int cleared = 0; cleared < total; cleared++)
                {
                    Check(system.UnlockedStageCount == Math.Min(total, cleared + 1), "Wrong inward unlock frontier.");
                    Check(!system.FinaleConquered, "Gas appeared before clearing the finale.");
                    Check(system.ConqueredCount == cleared, "Clear count drifted.");
                    for (int stage = -1; stage <= total; stage++)
                        Check(system.IsStageUnlocked(stage) == (stage >= 0 && stage < Math.Min(total, cleared + 1)),
                            "A locked stage became selectable.");
                    system.Planets[cleared].Track.Saved.conquered = true;
                }
                Check(system.FinaleConquered && system.Conquest == 1f && system.UnlockedStageCount == total,
                    "The finale must finish the system and grant its gas.");
                system.Planets[0].Track.Saved.bestAccuracy = 93f;
                var saved = system.Planets[0].Progress;
                system.PreviewClearedCount(0);
                Check(system.HasDebugProgress && system.ConqueredCount == 0 && system.UnlockedStageCount == 1
                    && !system.FinaleConquered, "Debug reset did not relock the inner stages and gas.");
                for (int cleared = 0; cleared <= total; cleared++)
                {
                    system.PreviewClearedCount(cleared);
                    Check(system.ConqueredCount == cleared && system.UnlockedStageCount == Math.Min(total, cleared + 1),
                        "Debug clears must use the same progression rule.");
                    Check(system.FinaleConquered == (cleared == total), "Debug finale reward is incorrect.");
                }
                system.PreviewClearedCount(-50);
                Check(system.ConqueredCount == 0, "Negative preview was not clamped.");
                system.PreviewClearedCount(500);
                Check(system.ConqueredCount == total, "Oversized preview was not clamped.");
                Check(ReferenceEquals(saved, system.Planets[0].Progress) && saved.bestAccuracy == 93f && saved.conquered,
                    "Preview modified a saved record.");
                system.RestoreSavedProgress();
                Check(!system.HasDebugProgress && system.ConqueredCount == total && system.FinaleConquered,
                    "SAVED must restore the real progress.");
            }
            var legacy = Create(6);
            legacy.Planets[3].Track.Saved.conquered = true;
            Check(legacy.UnlockedStageCount == 5 && legacy.ConqueredCount == 1 && !legacy.FinaleConquered,
                "Out-of-order legacy clears must preserve earned access without granting finale gas.");
            var untouched = Create(4);
            legacy.PreviewClearedCount(6);
            Check(untouched.ConqueredCount == 0 && untouched.UnlockedStageCount == 1, "Debug leaked to another system.");

            var navigation = new StageSelectionNavigator(new[] { 1, 4 });
            navigation.Restore(1, 3, true);
            navigation.SetStageCount(0, 6);
            Check(navigation.StageIndex == 3 && navigation.SystemIndex == 1, "Updating another system moved selection.");
            navigation.SetStageCount(1, 1);
            Check(navigation.StageIndex == 0 && !navigation.Move(1) && !navigation.Move(-1),
                "Reducing clears must clamp selection and stop at the sole open stage.");
            navigation.SetStageCount(1, 3);
            Check(navigation.Move(-1) && navigation.StageIndex == 2 && navigation.Move(1) && navigation.StageIndex == 0,
                "W/S must wrap within the open stages.");
            var empty = Create(0);
            empty.PreviewClearedCount(9);
            Check(empty.UnlockedStageCount == 0 && empty.Conquest == 0f && !empty.FinaleConquered, "Empty systems must be safe.");
            return "PASS: inward unlocks, saved clears, finale-only gas, legacy access, isolated debug previews, saved-record preservation and navigation clamping/wrapping.";
        }
    }
}
'@
$spinSource = (($spinModel + "`n" + $spinNavigation) -replace '(?m)^using [^;]+;\r?\n', '')
Add-Type -TypeDefinition ($spinStubs + "`n" + $spinSource + "`n" + $spinChecks)
[Spin.Rhythm.SystemRestorationChecks]::Execute()
