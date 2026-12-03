using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Spin.Rhythm
{
    public sealed class StageSelectView : MonoBehaviour
    {
        [SerializeField] private SpinStageCatalog catalog;
        [SerializeField] private StarSystemSelectionScreen screen;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private AudioSource previewSource;
        [SerializeField, Range(0f, 1f)] private float previewVolume = .25f;
        [SerializeField, Min(1f)] private float previewDuration = 12f;

        private List<StageSystem> systems;
        private StageSelectionNavigator navigation;
        private StageMusicPreview preview;
        private bool loading;
        private bool inputEnabled;
        public bool IsReady { get; private set; }
        public bool IsInsideLevel => navigation != null && navigation.IsInsideSystem;
        public event Action ExitChapterRequested;
        private bool HasSelection => navigation != null && navigation.HasSelection;
        private SpinTrack SelectedTrack => HasSelection ? systems[navigation.SystemIndex].Planets[navigation.StageIndex].Track : null;
        private bool CanNavigate => inputEnabled && !loading && HasSelection;

        private void Awake()
        {
            if (content == null || screen == null || previewSource == null)
            {
                Debug.LogError("SPIN: StageSelect requires its authored screen, content and preview source.", this);
                enabled = false;
                return;
            }
            screen.DebugClearCountRequested += PreviewClearedCount;
            screen.DebugRestoreRequested += RestoreSavedProgress;
            preview = new StageMusicPreview(previewSource);
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
            content.alpha = 0f;
            content.interactable = content.blocksRaycasts = false;
            IsReady = true;
        }

        public bool OpenChapter(ChapterGalaxy galaxy, bool resume = false)
        {
            if (!IsReady || galaxy == null || !screen.Initialize(galaxy.Systems, galaxy.Chapter)) return false;
            systems = galaxy.Systems;
            var counts = new int[systems.Count];
            for (int index = 0; index < systems.Count; index++) counts[index] = systems[index].UnlockedStageCount;
            navigation = new StageSelectionNavigator(counts);
            RestoreSelection(resume);
            RefreshSelection(true);
            return true;
        }

        public void Present(float opacity, bool acceptInput)
        {
            if (!IsReady || loading) return;
            content.alpha = opacity;
            content.interactable = acceptInput;
            content.blocksRaycasts = acceptInput;
            inputEnabled = acceptInput;
            if (opacity <= .001f && previewSource.isPlaying) preview.Stop();
        }

        private void RestoreSelection(bool resume)
        {
            for (int system = 0; system < systems.Count; system++)
            {
                int index = systems[system].Planets.FindIndex(planet => planet.Track == StageSelectionState.SelectedTrack);
                if (index < 0) continue;
                navigation.Restore(system, index, resume && StageSelectionState.IsInsideSystem);
                return;
            }
            for (int system = 0; system < systems.Count; system++)
            {
                int index = systems[system].Planets.FindIndex(planet => !planet.Progress.conquered);
                if (index < 0) continue;
                navigation.Restore(system, index, false);
                return;
            }
            navigation.Restore(0, 0, false);
        }

        private void OnEnable()
        {
            loading = false;
            preview?.SetFocused(Application.isFocused, false);
        }

        private void OnDisable()
        {
            preview?.Stop();
            StopAllCoroutines();
        }

        private void OnDestroy()
        {
            if (screen == null) return;
            screen.DebugClearCountRequested -= PreviewClearedCount;
            screen.DebugRestoreRequested -= RestoreSavedProgress;
        }

        private void PreviewClearedCount(int count)
        {
            if (!CanNavigate || screen.IsTransitioning) return;
            systems[navigation.SystemIndex].PreviewClearedCount(count);
            RefreshUnlockedStages();
        }

        private void RestoreSavedProgress()
        {
            if (!CanNavigate || screen.IsTransitioning) return;
            systems[navigation.SystemIndex].RestoreSavedProgress();
            RefreshUnlockedStages();
        }

        private void RefreshUnlockedStages()
        {
            navigation.SetStageCount(navigation.SystemIndex, systems[navigation.SystemIndex].UnlockedStageCount);
            RefreshSelection();
        }

        private void Update()
        {
            if (loading) return;
            preview.Update(content.alpha, previewVolume);
        }

        internal void HandleInput(SelectionInputFrame frame)
        {
            if (!CanNavigate) return;
            if (frame.Cancelled) Back();
            else if (frame.Confirmed) ConfirmSelection();
            else if (frame.Direction != 0) Move(frame.Direction);
        }

        public void Back()
        {
            if (!CanNavigate || screen.IsTransitioning) return;
            if (navigation.LeaveSystem()) RefreshSelection();
            else ExitChapterRequested?.Invoke();
        }

        public void ConfirmSelection()
        {
            if (!CanNavigate || screen.IsTransitioning) return;
            if (navigation.EnterSystem()) RefreshSelection();
            else PlaySelected();
        }

        public void SelectPlanet(SpinTrack track)
        {
            if (!CanNavigate || screen.IsTransitioning) return;
            StageSystem system = systems[navigation.SystemIndex];
            int index = system.Planets.FindIndex(planet => planet.Track == track);
            if (!system.IsStageUnlocked(index) || (navigation.IsInsideSystem && navigation.StageIndex == index)) return;
            navigation.Restore(navigation.SystemIndex, index, true);
            RefreshSelection();
        }

        public void Previous() => Move(-1);
        public void Next() => Move(1);

        private void Move(int direction)
        {
            if (CanNavigate && navigation.Move(direction)) RefreshSelection(false, direction);
        }

        private void RefreshSelection(bool immediate = false, int direction = 0)
        {
            content.blocksRaycasts = inputEnabled;
            screen.Display(HasSelection ? navigation.SystemIndex : -1, navigation.StageIndex, navigation.IsInsideSystem, immediate, direction);
            StageSelectionState.RememberView(navigation.IsInsideSystem);
            SpinTrack track = SelectedTrack;
            if (track == null) { preview.Select(null, previewDuration, content.alpha); return; }
            StageSelectionState.Select(track);
            // A system introduces its main song; entering an orbit previews that practice phrase.
            if (!navigation.IsInsideSystem)
            {
                foreach (StagePlanet stage in systems[navigation.SystemIndex].Planets)
                    if (stage.IsMainStage) { track = stage.Track; break; }
            }
            preview.Select(track, previewDuration, content.alpha);
        }

        private void OnApplicationFocus(bool value)
        {
            preview?.SetFocused(value, !loading && HasSelection && isActiveAndEnabled && content.alpha > .001f);
        }

        public void PlaySelected()
        {
            if (!CanNavigate || screen.IsTransitioning || !navigation.IsInsideSystem) return;
            if (!systems[navigation.SystemIndex].IsStageUnlocked(navigation.StageIndex)) return;
            if (catalog == null || !Application.CanStreamedLevelBeLoaded(catalog.GameplayScene))
            {
                screen.SetLaunchStatus("STAGE UNAVAILABLE");
                Debug.LogError("SPIN: Add the catalog's gameplay scene to the active Build Profile scene list.", this);
                return;
            }
            loading = true;
            content.interactable = content.blocksRaycasts = false;
            Cursor.visible = false;
            StartCoroutine(EnterStage());
        }

        private IEnumerator EnterStage()
        {
            float alpha = content.alpha;
            float volume = previewSource.volume;
            for (float elapsed = 0; elapsed < .25f; elapsed += Time.unscaledDeltaTime)
            {
                float remaining = 1f - elapsed / .25f;
                content.alpha = alpha * remaining;
                previewSource.volume = volume * remaining;
                yield return null;
            }
            content.alpha = 0f;
            preview.Stop();
            StageSelectionState.QueuePlay(SelectedTrack);
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(catalog.GameplayScene, LoadSceneMode.Single); }
            catch (Exception error) { Debug.LogException(error, this); }
            if (operation != null) yield break;
            StageSelectionState.CancelPlay();
            loading = false;
            RefreshSelection();
            screen.SetLaunchStatus("COULD NOT START STAGE");
        }
    }
}
