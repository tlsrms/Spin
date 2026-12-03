using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // The fixed illustration and a small typographic information sheet share one page.
    public sealed class StarSystemSelectionScreen : MonoBehaviour
    {
        [SerializeField] private RectTransform host;
        [SerializeField] private RectTransform design;
        [SerializeField] private SolarSystemMapGraphic map;
        [SerializeField] private CanvasGroup stageDetails;
        [SerializeField] private StageSelectionRevealGraphic stageReveal;
        [SerializeField] private StageSelectionFlashGraphic selectionFlash;
        [SerializeField] private Text actionLabel;
        [SerializeField] private Text navLabel;
        [SerializeField] private Button previousTarget;
        [SerializeField] private Button nextTarget;
        [SerializeField] private Text stageBadge;
        [SerializeField] private Text stageNumber;
        [SerializeField] private Text stageTitle;
        [SerializeField] private Text stageDescription;
        [SerializeField] private Text stageMetadata;
        [SerializeField] private Text stageRecord;
        [SerializeField] private GameObject debugPanel;
        [SerializeField] private Text debugProgress;
        [SerializeField] private Button debugClearLess;
        [SerializeField] private Button debugClearMore;
        [SerializeField] private Button debugClearAll;
        [SerializeField] private Button debugRestoreSaved;
        private IReadOnlyList<StageSystem> systems;
        private StageSystem displayedSystem;
        private float statusUntil, revealStartedAt;
        private string selectedStageTitle;
        private bool hasSelection, restoreImmediately;
        private bool flashSelection, wasInside;
        private SpinTrack shownTrack;
        private bool initialized;
        public bool IsTransitioning => map != null && map.IsTransitioning;
        public event Action<int> DebugClearCountRequested;
        public event Action DebugRestoreRequested;

        public bool Initialize(IReadOnlyList<StageSystem> value, SpinChapter chapter)
        {
            if (host == null || design == null || map == null || stageDetails == null
                || stageReveal == null || selectionFlash == null || stageBadge == null || stageNumber == null || stageTitle == null
                || stageDescription == null || stageMetadata == null || stageRecord == null
                || debugProgress == null || debugClearLess == null || debugClearMore == null
                || debugClearAll == null || debugRestoreSaved == null)
            {
                Debug.LogError("SPIN: Assign the StageSelect scene's layout, map and information labels.", this);
                return false;
            }
            if (!map.Configure(value, chapter)) return false;
            systems = value;
            if (initialized) return true;
            initialized = true;
            debugClearLess.onClick.AddListener(RemoveDebugClear);
            debugClearMore.onClick.AddListener(AddDebugClear);
            debugClearAll.onClick.AddListener(CompleteDebugSystem);
            debugRestoreSaved.onClick.AddListener(RestoreDebugSystem);
            // Description text can wrap to more lines as the game view scales.
            // Keep it visible instead of letting legacy Text truncate its geometry.
            stageDescription.horizontalOverflow = HorizontalWrapMode.Wrap;
            stageDescription.verticalOverflow = VerticalWrapMode.Overflow;
            stageDescription.alignment = TextAnchor.UpperLeft;
            Fit();
            return true;
        }

        public void Display(int systemIndex, int stageIndex, bool insideSystem, bool immediate = false, int direction = 0)
        {
            statusUntil = 0f;
            hasSelection = systemIndex >= 0 && systemIndex < systems.Count;
            displayedSystem = hasSelection ? systems[systemIndex] : null;
            if (hasSelection)
                stageIndex = Mathf.Clamp(stageIndex, 0, systems[systemIndex].UnlockedStageCount - 1);
            restoreImmediately = immediate;
            revealStartedAt = Time.unscaledTime;
            map.Display(hasSelection ? systemIndex : -1, stageIndex, hasSelection && insideSystem, immediate, direction);
            if (hasSelection)
            {
                StageSystem system = systems[systemIndex];
                StagePlanet stage = system.Planets[stageIndex];
                SpinTrack track = stage.Track;
                actionLabel.text = insideSystem ? "PLAY" : "ENTER SYSTEM";
                navLabel.text = insideSystem ? "ORBIT NAV" : "SYSTEM NAV";
                previousTarget.interactable = nextTarget.interactable =
                    (insideSystem ? system.UnlockedStageCount : systems.Count) > 1;
                bool finale = insideSystem && stage.IsMainStage;
                flashSelection = !immediate && insideSystem && (!wasInside || shownTrack != track);
                if (flashSelection) map.PulseSelectedStage(finale);
                shownTrack = track;
                wasInside = insideSystem;
                stageNumber.text = insideSystem ? $"TRACK   {system.Level.Number}-{stage.Number}" : $"SYSTEM   /   {system.Level.Number:00}";
                stageNumber.fontSize = insideSystem ? 35 : 26;
                selectedStageTitle = insideSystem ? track.DisplayName : system.Level.DisplayName;
                stageTitle.text = selectedStageTitle;
                stageBadge.text = finale ? "MAIN BROADCAST" : insideSystem ? "PRACTICE BROADCAST" : "STAR SYSTEM";
                stageBadge.color = SelectionSpaceArt.Gold;
                stageReveal.Configure(track, stage.Number, finale);
                string description = insideSystem ? map.SelectedDescription : map.SelectedSystemDescription;
                stageDescription.text = description ?? string.Empty;
                stageDescription.gameObject.SetActive(!string.IsNullOrWhiteSpace(description));
                if (insideSystem)
                {
                    int duration = Mathf.CeilToInt(track.Music.length);
                    StageProgressRecord progress = stage.Progress;
                    stageMetadata.text = $"{duration / 60}:{duration % 60:00}  |  {progress.bestAccuracy:0.#}%";
                    stageRecord.text = "LENGTH  |  BEST ACCURACY";
                }
                else
                {
                    stageMetadata.text = $"{system.UnlockedStageCount}/{system.Planets.Count}  |  {system.Conquest * 100f:0}%";
                    stageRecord.text = "OPEN STAGES  |  RESTORED";
                }
            }
            else
            {
                flashSelection = wasInside = false;
                shownTrack = null;
                stageTitle.text = selectedStageTitle = "NO STAGES";
                stageDescription.text = stageMetadata.text = stageRecord.text = stageNumber.text = stageBadge.text = string.Empty;
            }
            RefreshDebugControls();
            PositionLabels();
        }

        private void RefreshDebugControls()
        {
            int cleared = displayedSystem == null ? 0 : displayedSystem.ConqueredCount;
            int total = displayedSystem == null ? 0 : displayedSystem.Planets.Count;
            string mode = displayedSystem != null && displayedSystem.HasDebugProgress ? "PREVIEW" : "SAVED";
            debugProgress.text = $"DEBUG  /  CLEAR {cleared} OF {total}  /  {mode}";
            debugClearLess.interactable = cleared > 0;
            debugClearMore.interactable = debugClearAll.interactable = cleared < total;
            debugRestoreSaved.interactable = displayedSystem != null && displayedSystem.HasDebugProgress;
        }

        public void ToggleDiagnostics() => debugPanel.SetActive(!debugPanel.activeSelf);

        private void RemoveDebugClear() => RequestDebugClears(-1);
        private void AddDebugClear() => RequestDebugClears(1);
        private void RequestDebugClears(int delta)
        {
            if (displayedSystem != null) DebugClearCountRequested?.Invoke(displayedSystem.ConqueredCount + delta);
        }
        private void CompleteDebugSystem()
        {
            if (displayedSystem != null) DebugClearCountRequested?.Invoke(displayedSystem.Planets.Count);
        }
        private void RestoreDebugSystem() => DebugRestoreRequested?.Invoke();

        private void OnDestroy()
        {
            if (debugClearLess != null) debugClearLess.onClick.RemoveListener(RemoveDebugClear);
            if (debugClearMore != null) debugClearMore.onClick.RemoveListener(AddDebugClear);
            if (debugClearAll != null) debugClearAll.onClick.RemoveListener(CompleteDebugSystem);
            if (debugRestoreSaved != null) debugRestoreSaved.onClick.RemoveListener(RestoreDebugSystem);
        }

        public void SetLaunchStatus(string message)
        {
            stageTitle.text = message;
            statusUntil = Time.unscaledTime + 3f;
        }

        private void LateUpdate()
        {
            if (systems == null) return;
            Fit();
            if (statusUntil > 0f && Time.unscaledTime >= statusUntil)
            {
                statusUntil = 0f;
                stageTitle.text = selectedStageTitle;
            }
            PositionLabels();
        }

        private void PositionLabels()
        {
            float age = restoreImmediately ? stageReveal.Duration : Mathf.Max(0f, Time.unscaledTime - revealStartedAt);
            stageReveal.Present(age, Time.unscaledTime);
            selectionFlash.Present(age, flashSelection, stageReveal.IsFinale, map.SelectedAccent);
            stageDetails.alpha = hasSelection ? Mathf.Clamp01(age / .06f) : 0f;
            stageMetadata.canvasRenderer.SetAlpha(Mathf.Clamp01((age - .04f) / .08f));
            stageRecord.canvasRenderer.SetAlpha(Mathf.Clamp01((age - .04f) / .08f));
            stageDescription.canvasRenderer.SetAlpha(Mathf.Clamp01((age - .08f) / .09f));
            float slide = Mathf.Pow(1f - Mathf.Clamp01(age / .16f), 3f) * 8f;
            var details = (RectTransform)stageDetails.transform;
            details.anchoredPosition = new Vector2(design.rect.width * .43f - 328f + slide, design.rect.height * .035f);
        }

        private void Fit()
        {
            float scale = Mathf.Max(.01f, Mathf.Min(host.rect.width / 1440f, host.rect.height / 900f));
            design.localScale = Vector3.one * scale;
            design.sizeDelta = host.rect.size / scale;
        }
    }
}
