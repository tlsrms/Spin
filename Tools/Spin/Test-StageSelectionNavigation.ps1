# Pure C# navigation checks. Does not launch Unity or access generated folders.
$ErrorActionPreference = 'Stop'
$spinProject = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinSource = foreach ($spinPath in @(
    'Assets/Scripts/StageSelection/StageSelectionNavigator.cs',
    'Assets/Scripts/UI/StageSelection/StageSelectView.cs',
    'Assets/Scripts/Input/SelectionInputBuffer.cs'
)) {
    (Get-Content -Raw -LiteralPath (Join-Path $spinProject $spinPath)) -replace '(?m)^using [^;]+;\r?\n', ''
}
$spinStubs = @'
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#pragma warning disable CS0649
namespace UnityEngine
{
    public class MonoBehaviour
    {
        public bool enabled = true;
        public bool isActiveAndEnabled => enabled;
        protected void StartCoroutine(IEnumerator routine) { }
        protected void StopAllCoroutines() { }
    }
    public sealed class SerializeField : Attribute { }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public sealed class Min : Attribute { public Min(float value) { } }
    public sealed class CanvasGroup { public float alpha; public bool interactable, blocksRaycasts; }
    public sealed class AudioSource { public bool isPlaying; public float volume; }
    public sealed class AsyncOperation { }
    public static class Application
    { public static bool isFocused = true; public static bool CanStreamedLevelBeLoaded(string name) => false; }
    public static class Debug
    { public static void LogError(string message, object context) { } public static void LogException(Exception error, object context) { } }
    public static class Time { public static float unscaledDeltaTime = 1f / 60f; }
    public static class Cursor { public static bool visible; }
}
namespace UnityEngine.EventSystems
{
    public sealed class EventSystem { public static EventSystem current; public bool sendNavigationEvents; }
}
namespace UnityEngine.SceneManagement
{
    public enum LoadSceneMode { Single }
    public static class SceneManager { public static AsyncOperation LoadSceneAsync(string name, LoadSceneMode mode) => null; }
}
namespace Spin.Rhythm
{
    public sealed class SpinTrack { }
    public sealed class SpinChapter { }
    public sealed class SpinStageCatalog { public string GameplayScene = "Game"; }
    public sealed class StageProgressRecord { public bool conquered; }
    public sealed class StagePlanet
    { public SpinTrack Track = new SpinTrack(); public bool IsMainStage; public StageProgressRecord Progress = new StageProgressRecord(); }
    public sealed class StageSystem
    {
        public readonly List<StagePlanet> Planets = new List<StagePlanet>();
        public int UnlockedStageCount => Planets.Count;
        public int DebugCount;
        public void PreviewClearedCount(int count) => DebugCount = count;
        public void RestoreSavedProgress() => DebugCount = 0;
        public bool IsStageUnlocked(int index) => index >= 0 && index < Planets.Count;
    }
    public sealed class ChapterGalaxy
    { public SpinChapter Chapter = new SpinChapter(); public List<StageSystem> Systems = new List<StageSystem>(); }
    public sealed class StarSystemSelectionScreen
    {
        public bool IsTransitioning;
        public int System = -1, Stage, Displays;
        public event Action<int> DebugClearCountRequested;
        public event Action DebugRestoreRequested;
        public bool Initialize(IReadOnlyList<StageSystem> systems, SpinChapter chapter) => true;
        public void Display(int system, int stage, bool inside, bool immediate, int direction)
        { IsTransitioning = !immediate && System != system; System = system; Stage = stage; Displays++; }
        public void SetLaunchStatus(string message) { }
        public void Preview(int count) => DebugClearCountRequested?.Invoke(count);
        public void Restore() => DebugRestoreRequested?.Invoke();
    }
    public sealed class StageMusicPreview
    {
        public StageMusicPreview(AudioSource source) { }
        public void SetFocused(bool focused, bool play) { }
        public void Stop() { }
        public void Select(SpinTrack track, float duration, float alpha) { }
        public void Update(float alpha, float volume) { }
    }
    public static class StageSelectionState
    {
        public static SpinTrack SelectedTrack;
        public static bool IsInsideSystem;
        public static void RememberView(bool inside) => IsInsideSystem = inside;
        public static void Select(SpinTrack track) => SelectedTrack = track;
        public static void QueuePlay(SpinTrack track) { }
        public static void CancelPlay() { }
    }
}
'@
$spinTests = @"
namespace Spin.Rhythm
{
    public static class StageNavigationChecks
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new System.Exception(message);
        }

        private static void CheckInputDuringMovement()
        {
            var screen = new StarSystemSelectionScreen();
            var view = new StageSelectView();
            foreach (var field in new Dictionary<string, object> {
                { "screen", screen }, { "content", new CanvasGroup() }, { "previewSource", new AudioSource() } })
                typeof(StageSelectView).GetField(field.Key, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, field.Value);
            typeof(StageSelectView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            var chapter = new ChapterGalaxy();
            foreach (int count in new[] { 3, 2 })
            {
                var system = new StageSystem();
                for (int index = 0; index < count; index++) system.Planets.Add(new StagePlanet { IsMainStage = index == count - 1 });
                chapter.Systems.Add(system);
            }
            Check(view.OpenChapter(chapter), "Authored level selection must initialize.");
            view.Present(1f, true);
            view.HandleInput(new SelectionInputFrame(0, -1, false, false, false));
            Check(screen.System == 1 && screen.IsTransitioning, "S must start the next level transition.");
            view.HandleInput(new SelectionInputFrame(0, 1, false, false, false));
            Check(screen.System == 0 && screen.IsTransitioning, "W must reverse an unfinished level transition.");
            view.HandleInput(new SelectionInputFrame(0, 0, true, false, false));
            Check(!view.IsInsideLevel, "Confirmation must still wait for level arrival.");
            int exits = 0; view.ExitChapterRequested += () => exits++;
            view.HandleInput(new SelectionInputFrame(0, 0, false, true, false));
            Check(exits == 0, "An unfinished level transition must not activate Back.");
            screen.Preview(2);
            Check(chapter.Systems[0].DebugCount == 0, "Debug edits must wait for level arrival.");
            screen.IsTransitioning = false;
            view.HandleInput(new SelectionInputFrame(0, 0, true, false, false));
            Check(view.IsInsideLevel, "Arriving must enable level confirmation.");
            screen.IsTransitioning = true;
            view.HandleInput(new SelectionInputFrame(0, 1, false, false, false));
            Check(screen.Stage == 2, "W must remain available during stage selection effects.");
            screen.IsTransitioning = true;
            view.HandleInput(new SelectionInputFrame(0, -1, false, false, false));
            Check(screen.Stage == 0, "S must immediately return from the last stage.");
            int displayed = screen.Displays;
            view.Present(1f, false);
            view.HandleInput(new SelectionInputFrame(0, 1, false, false, false));
            Check(screen.Displays == displayed, "Page entry must still disable navigation.");
            view.Present(1f, true);
            typeof(StageSelectView).GetField("loading", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, true);
            view.HandleInput(new SelectionInputFrame(0, 1, false, false, false));
            Check(screen.Displays == displayed, "Loading a game must still disable navigation.");
        }

        public static string Execute()
        {
            var navigation = new StageSelectionNavigator(new[] { 6, 6, 1 });
            Check(navigation.HasSelection && !navigation.IsInsideSystem, "Fresh selection must begin in the overview.");
            Check(navigation.Move(-1) && navigation.SystemIndex == 2, "W must wrap from the first system to the last.");
            Check(navigation.Move(1) && navigation.SystemIndex == 0, "S must wrap from the last system to the first.");
            Check(navigation.Move(1) && navigation.SystemIndex == 1 && navigation.StageIndex == 0,
                "Overview movement must select systems.");
            Check(navigation.EnterSystem() && !navigation.EnterSystem(), "Entering a system must happen once.");
            Check(navigation.Move(-1) && navigation.StageIndex == 5, "W must wrap from the first practice to the finale.");
            Check(navigation.Move(1) && navigation.StageIndex == 0, "S must wrap from the finale to the first practice.");
            for (int index = 0; index < 5; index++) Check(navigation.Move(1), "Each inward step must select the next stage.");
            Check(navigation.StageIndex == 5 && navigation.SystemIndex == 1, "The finale belongs to the current system.");
            Check(navigation.Move(1) && navigation.StageIndex == 0 && navigation.SystemIndex == 1,
                "Wrapping stages must stay inside the same system.");
            navigation.Move(-1);
            navigation.Move(-1);
            Check(navigation.StageIndex == 4 && !navigation.Move(0), "Zero movement must preserve selection.");
            Check(navigation.LeaveSystem() && !navigation.LeaveSystem(), "Back must exit only one level.");
            Check(navigation.SystemIndex == 1 && navigation.StageIndex == 4, "Back must preserve the selected stage.");
            navigation.Move(-1);
            navigation.EnterSystem();
            navigation.Move(1);
            navigation.LeaveSystem();
            navigation.Move(1);
            navigation.EnterSystem();
            Check(navigation.StageIndex == 4, "Each system must remember its stage.");
            navigation.LeaveSystem();
            navigation.Move(1);
            navigation.EnterSystem();
            Check(navigation.StageIndex == 0 && !navigation.Move(1) && !navigation.Move(-1),
                "A system with one stage must remain stable.");
            navigation.LeaveSystem();
            Check(navigation.Move(1) && navigation.SystemIndex == 0 && navigation.StageIndex == 1,
                "Overview wrapping must preserve per-system memory.");

            var restored = new StageSelectionNavigator(new[] { 6, 6 });
            restored.Restore(1, 5, true);
            Check(restored.IsInsideSystem && restored.SystemIndex == 1 && restored.StageIndex == 5,
                "Gameplay return must restore the selected finale.");
            restored.Restore(999, 999, false);
            Check(!restored.IsInsideSystem && restored.SystemIndex == 1 && restored.StageIndex == 5,
                "Stale save positions must still be clamped.");
            restored.Restore(-5, -5, false);
            Check(restored.SystemIndex == 0 && restored.StageIndex == 0, "Negative restore positions must be clamped.");

            var empty = new StageSelectionNavigator(new int[0]);
            empty.Restore(99, 99, true);
            Check(!empty.HasSelection && !empty.IsInsideSystem && !empty.EnterSystem()
                && !empty.LeaveSystem() && !empty.Move(1), "An empty catalog must remain safe.");
            int[] counts = { 2 };
            var isolated = new StageSelectionNavigator(counts);
            counts[0] = 0;
            Check(!isolated.Move(1) && !isolated.Move(-1), "A single-system overview cannot change its selection.");
            isolated.EnterSystem();
            Check(isolated.Move(17) && isolated.StageIndex == 1 && isolated.Move(1) && isolated.StageIndex == 0,
                "Movement must use one step and wrap after caller mutations.");

            var expanded = new StageSelectionNavigator(new[] { 4, 5, 6, 6, 5 });
            expanded.Restore(4, 4, true);
            Check(expanded.Move(1) && expanded.StageIndex == 0 && expanded.Move(-1) && expanded.StageIndex == 4,
                "Chapter 4 must wrap between its first practice and finale.");
            expanded.LeaveSystem();
            Check(expanded.Move(1) && expanded.SystemIndex == 0 && expanded.Move(-1) && expanded.SystemIndex == 4,
                "The five-system catalog must wrap in both directions.");
            expanded.Restore(1, 4, true);
            expanded.LeaveSystem();
            for (int index = 0; index < 5; index++) expanded.Move(-1);
            expanded.EnterSystem();
            Check(expanded.SystemIndex == 1 && expanded.StageIndex == 4, "A complete wrapped tour must retain stage memory.");
            CheckInputDuringMovement();
            return "PASS: mid-motion W/S retargeting, guarded confirmation/loading, wrapping, per-system memory and return restoration.";
        }
    }
}
"@
Add-Type -TypeDefinition ($spinStubs + [Environment]::NewLine + ($spinSource -join "`n") + [Environment]::NewLine + $spinTests)
[Spin.Rhythm.StageNavigationChecks]::Execute()
