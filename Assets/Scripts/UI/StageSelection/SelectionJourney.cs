using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // The title and frequency map share the cockpit art and its selection transitions.
    public sealed class SelectionJourney : MonoBehaviour
    {
        private enum Page { Title, Chapters, Stages }
        [SerializeField] private SpinStageCatalog catalog;
        [SerializeField] private SelectionMenuInput menuInput;
        [SerializeField] private TitleScreenView title;
        [SerializeField] private GalaxyMapGraphic space;
        [SerializeField] private StageSelectView stages;
        [SerializeField] private SolarSystemMapGraphic levelMap;
        [SerializeField] private CanvasGroup chapterInfo;
        [SerializeField] private Text chapterNumber;
        [SerializeField] private Text chapterName;
        [SerializeField] private Text chapterDescription;
        [SerializeField] private Button previousGalaxy;
        [SerializeField] private Button nextGalaxy;
        [SerializeField, Min(.1f)] private float clusterDuration = .65f;
        [SerializeField, Min(.1f)] private float chapterDuration = .5f;
        private List<ChapterGalaxy> galaxies;
        private Page page;
        private int chapterIndex;
        private float depth, fromDepth, toDepth, travel = 1f;
        private bool IsTransitioning => travel < 1f;
        private MapEditorController editor;
        private bool loadingHub;

        private void Start()
        {
            if (catalog == null || menuInput == null || title == null || space == null || stages == null || levelMap == null
                || chapterInfo == null || chapterNumber == null || chapterName == null
                || chapterDescription == null)
            {
                Debug.LogError("SPIN: Assign the selection journey's title, galaxy map and information labels.", this);
                enabled = false;
                return;
            }
            InitializeText();
            if (!title.Initialize()) { enabled = false; return; }
            galaxies = StageCatalogBuilder.Build(catalog);
            galaxies.Sort((left, right) => left.Chapter.Number.CompareTo(right.Chapter.Number));
            chapterIndex = galaxies.Count == 0 ? space.FirstIndex : 0;
            space.Configure(galaxies);
            space.GalaxyClicked += PickGalaxy;
            stages.ExitChapterRequested += LeaveChapter;
            Cursor.visible = false;

            bool showFrequencies = StageSelectionState.ConsumeFrequencies();
            if (showFrequencies)
            {
                int remembered = galaxies.FindIndex(galaxy => galaxy.Contains(StageSelectionState.SelectedTrack));
                if (remembered >= 0) chapterIndex = remembered;
            }
            page = showFrequencies ? Page.Chapters : Page.Title;
            depth = fromDepth = toDepth = (float)page;
            RefreshChapterInfo();
            Apply();
        }

        private void Update()
        {
            if (galaxies == null || loadingHub) return;
            if (editor != null) { menuInput.Consume(); return; }
            SelectionInputFrame frame = menuInput.Consume();
            if (IsTransitioning)
            {
                float duration = fromDepth > 1f || toDepth > 1f ? chapterDuration : clusterDuration;
                travel = Mathf.MoveTowards(travel, 1f, Time.unscaledDeltaTime / duration);
                depth = Mathf.Lerp(fromDepth, toDepth, Mathf.SmoothStep(0f, 1f, travel));
                Apply();
                // The first galaxy accepts input while its remaining fade finishes.
                if (page != Page.Chapters || fromDepth >= 1f || space.RevealProgress <= 0f) return;
            }
            else Apply();
            if (page == Page.Stages) { stages.HandleInput(frame); return; }

            if (page == Page.Title)
            {
                if (frame.Started)
                {
                    LoadHub();
                }
                return;
            }

            if (frame.Cancelled) BackFromGalaxies();
            else if (frame.Horizontal != 0) MoveGalaxy(frame.Horizontal);
            else if (frame.Confirmed) OpenGalaxy();
        }

        private bool CanPickGalaxy => !loadingHub && editor == null && galaxies != null && page == Page.Chapters
            && (!IsTransitioning || (fromDepth < 1f && space.RevealProgress > 0f));

        public void BackFromGalaxies()
        {
            if (CanPickGalaxy) LoadHub();
        }

        private void LoadHub()
        {
            if (loadingHub || !Application.CanStreamedLevelBeLoaded(catalog.HubScene)) return;
            loadingHub = SceneManager.LoadSceneAsync(catalog.HubScene, LoadSceneMode.Single) != null;
        }

        public void PreviousGalaxy() => MoveGalaxy(-1);
        public void NextGalaxy() => MoveGalaxy(1);

        private void MoveGalaxy(int direction)
        {
            if (!CanPickGalaxy) return;
            int next = Mathf.Clamp(chapterIndex + direction, space.FirstIndex, Mathf.Max(space.FirstIndex, galaxies.Count - 1));
            if (next == chapterIndex) return;
            chapterIndex = next;
            RefreshChapterInfo();
            Apply();
        }

        private void PickGalaxy(int index)
        {
            if (index == chapterIndex) OpenGalaxy();
            else MoveGalaxy(index - chapterIndex);
        }

        public void OpenGalaxy()
        {
            if (!CanPickGalaxy || space.IsTravelling) return;
            if (chapterIndex == GalaxyMapGraphic.MapEditorIndex)
            {
                stages.Present(0f, false);
                editor = MapEditorController.Open(catalog, galaxies, () =>
                {
                    editor = null;
                    menuInput.Consume();
                    Apply();
                });
            }
            else if (galaxies.Count > 0 && stages.OpenChapter(galaxies[chapterIndex])) GoTo(Page.Stages);
            else chapterDescription.text = "CHAPTER UNAVAILABLE";
        }

        private void GoTo(Page destination)
        {
            page = destination;
            fromDepth = depth;
            toDepth = (float)destination;
            travel = 0f;
            Apply();
        }

        private void LeaveChapter()
        {
            if (!IsTransitioning && page == Page.Stages) GoTo(Page.Chapters);
        }

        private void RefreshChapterInfo()
        {
            previousGalaxy.interactable = chapterIndex > space.FirstIndex && galaxies.Count > 0;
            nextGalaxy.interactable = chapterIndex < galaxies.Count - 1;
            if (chapterIndex == GalaxyMapGraphic.MapEditorIndex)
            {
                chapterNumber.text = "BLACK HOLE";
                chapterName.text = "MAP EDITOR";
                chapterDescription.text = "Create a rhythm of your own.\nCompose, preview and play custom maps.";
                return;
            }
            if (galaxies.Count == 0)
            {
                chapterNumber.text = chapterDescription.text = string.Empty;
                chapterName.text = "NO FREQUENCIES";
                return;
            }
            ChapterGalaxy galaxy = galaxies[chapterIndex];
            chapterNumber.text = $"RELAY   /   {galaxy.Chapter.Number:00}";
            chapterName.text = galaxy.Chapter.DisplayName;
            chapterDescription.text = galaxy.Chapter.Description;
        }

        private void InitializeText()
        {
            // Include hidden labels so every selection depth uses a valid font.
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (Text label in GetComponentsInChildren<Text>(true))
            {
                label.font = font;
                label.material = null;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.raycastTarget = false;
            }
        }

        private void Apply()
        {
            float cluster = Mathf.Clamp01(depth), chapter = Mathf.Clamp01(depth - 1f);
            // Clear the layout, coast out of warp, then reveal the galaxies.
            title.Present(1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cluster / .05f)));
            Cursor.visible = page != Page.Title && !IsTransitioning;
            float stageAlpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, 1f, chapter));
            levelMap.SetEntryProgress(chapter);
            stages.Present(stageAlpha, !IsTransitioning && page == Page.Stages);
            float warp = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.05f, .65f, cluster));
            space.Present(depth, chapterIndex, levelMap.DestinationCenter, levelMap.DestinationRadius, warp);
            bool observing = page == Page.Chapters && depth <= 1f;
            chapterInfo.alpha = observing ? space.RevealProgress : 0f;
            chapterInfo.gameObject.SetActive(chapterInfo.alpha > .001f);
            chapterInfo.interactable = chapterInfo.blocksRaycasts = observing && !IsTransitioning;
            float lockAmount = space.LockAmount;
            chapterNumber.canvasRenderer.SetAlpha(lockAmount);
            chapterName.canvasRenderer.SetAlpha(lockAmount);
            chapterDescription.canvasRenderer.SetAlpha(lockAmount);
        }

        private void OnDestroy()
        {
            if (space != null) space.GalaxyClicked -= PickGalaxy;
            if (stages != null) stages.ExitChapterRequested -= LeaveChapter;
        }
    }
}
