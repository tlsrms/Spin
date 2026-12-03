using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SelectionSystemGraphic : Graphic
    {
        [SerializeField, FormerlySerializedAs("chapter")] private SpinLevel level;
        [SerializeField] private SpinTrack mainStage;
        [SerializeField] private RectTransform orbitPlane;
        [SerializeField] private CanvasGroup visibility;
        [SerializeField] private SelectionStarGraphic[] stars;
        [SerializeField, Min(1f)] private float radius = 208f;
        [SerializeField, TextArea(2, 5)] private string summary;
        [SerializeField, Range(0f, 1f)] private float decorationStrength = .85f;
        private StageSystem system;
        private int[] boundStageIndices;
        private int shownUnlockedCount = -1;
        private Vector3 authoredPlaneScale, overviewPlaneScale;
        private Quaternion authoredPlaneRotation, overviewPlaneRotation;
        private StageBackdropStyle selectionStyle;
        private int chapterTwoLevel;
        private float clock, emphasis = 1f;
        private float restoration, completionCloud;
        public SpinLevel Level => level;
        public float Radius => radius;
        public string Summary => summary;
        private SpinStageShow Show => mainStage == null ? null : mainStage.StageShow;
        public Color Accent => SelectionSystemArt.ChapterTwoPalette(chapterTwoLevel)?.Secondary
            ?? (Show == null ? SelectionSpaceArt.Gold : Show.Sample(Show.Style == StageBackdropStyle.LunarCurrent ? 0 : 66).Secondary);

        public bool Bind(StageSystem value, int chapterNumber)
        {
            if (orbitPlane == null || orbitPlane.parent != transform || visibility == null
                || stars == null || stars.Length != value.Planets.Count)
                return Invalid("orbit plane, visibility or stage count");
            if (system == null)
            {
                authoredPlaneScale = orbitPlane.localScale;
                authoredPlaneRotation = orbitPlane.localRotation;
            }
            system = value;
            boundStageIndices = new int[stars.Length];
            shownUnlockedCount = -1;
            bool hasMain = false;
            for (int index = 0; index < stars.Length; index++)
            {
                SelectionStarGraphic star = stars[index];
                if (star == null) return Invalid("stage star");
                for (int previous = 0; previous < index; previous++)
                    if (stars[previous].Track == star.Track) return Invalid("unique stage bindings");
                StagePlanet stage = value.Planets.Find(item => item.Track == star.Track);
                if (stage == null || stage.IsMainStage != star.IsMainStage || (!star.IsMainStage && !star.HasOrbit))
                    return Invalid($"track or orbit for {star.name}");
                boundStageIndices[index] = value.Planets.IndexOf(stage);
                if (stage.IsMainStage)
                {
                    if (star.Track != mainStage) return Invalid("main stage art binding");
                    hasMain = true;
                }
            }
            if (!hasMain) return Invalid("main stage");
            chapterTwoLevel = chapterNumber == 2 && value.Level.Number <= 4 ? value.Level.Number : 0;
            var (style, tilt, flattening) = Design(chapterNumber, value.Level.Number,
                Show == null ? StageBackdropStyle.Orbit : Show.Style);
            selectionStyle = style;
            overviewPlaneScale = authoredPlaneScale;
            overviewPlaneRotation = authoredPlaneRotation;
            if (flattening > 0f)
            {
                overviewPlaneScale.y = overviewPlaneScale.x * flattening;
                overviewPlaneRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            foreach (SelectionStarGraphic star in stars) star.InitializeOrbit();
            restoration = value.Conquest;
            completionCloud = value.FinaleConquered ? 1f : 0f;
            UpdateAvailability();
            SetVerticesDirty();
            return true;
        }

        private static (StageBackdropStyle Style, float Tilt, float Flattening) Design(int chapter, int level, StageBackdropStyle fallback)
        {
            return (chapter, level) switch
            {
                (1, 1) => (StageBackdropStyle.DawnNebula, 23f, .64f),
                (1, 2) => (StageBackdropStyle.LunarCurrent, -12f, .41f),
                (1, 3) => (StageBackdropStyle.Orbit, 32f, .71f),
                (1, 4) => (StageBackdropStyle.PrismCity, -33f, .60f),
                (1, 5) => (StageBackdropStyle.GravityDrive, 18f, .43f),
                (2, 1) => (StageBackdropStyle.Orbit, -25f, .54f),
                (2, 2) => (StageBackdropStyle.LunarCurrent, 35f, .57f),
                (2, 3) => (StageBackdropStyle.DawnNebula, -26f, .71f),
                (2, 4) => (StageBackdropStyle.PrismCity, 14f, .52f),
                (2, 5) => (StageBackdropStyle.PulsarRift, -20f, .42f),
                (3, 1) => (StageBackdropStyle.DawnNebula, 22f, .69f),
                (3, 2) => (StageBackdropStyle.LunarCurrent, -18f, .54f),
                (3, 3) => (StageBackdropStyle.Orbit, 32f, .63f),
                (3, 4) => (StageBackdropStyle.PrismCity, -29f, .57f),
                (3, 5) => (StageBackdropStyle.PulsarRift, 24f, .76f),
                _ => (fallback, 0f, 0f)
            };
        }

        private bool Invalid(string field)
        {
            Debug.LogError($"SPIN: Check {field} in the authored system {name}.", this);
            return false;
        }

        public string DescriptionFor(int stageIndex)
        {
            if (system == null || stageIndex < 0 || stageIndex >= system.Planets.Count) return string.Empty;
            SpinTrack track = system.Planets[stageIndex].Track;
            foreach (SelectionStarGraphic star in stars)
                if (star.Track == track) return star.Description;
            return string.Empty;
        }

        public void PulseStage(int stageIndex, float time, bool finale)
        {
            if (system == null || stageIndex < 0 || stageIndex >= system.Planets.Count) return;
            SpinTrack track = system.Planets[stageIndex].Track;
            foreach (SelectionStarGraphic star in stars)
                if (star.Track == track) { star.PulseSelection(time, finale); return; }
        }

        public void Present(bool selected, int selectedStage, float zoom, float time, float opacity)
        {
            UpdateAvailability();
            visibility.alpha = opacity;
            visibility.interactable = visibility.blocksRaycasts = selected && opacity > .98f;
            if (opacity <= .001f) return;
            float delta = Mathf.Max(0f, time - clock);
            clock = time;
            restoration = Mathf.MoveTowards(restoration, system.Conquest, delta * 1.8f);
            completionCloud = Mathf.MoveTowards(completionCloud, system.FinaleConquered ? 1f : 0f, delta * 2f);
            emphasis = selected ? 1f : .55f;
            float detail = selected ? zoom : 0f;
            Vector3 scale = overviewPlaneScale;
            orbitPlane.localScale = scale;
            orbitPlane.localRotation = overviewPlaneRotation;
            foreach (SelectionStarGraphic star in stars)
                if (star.gameObject.activeSelf) star.AdvanceOrbit(time);
            SpinTrack activeTrack = selected && selectedStage >= 0 && selectedStage < system.Planets.Count
                ? system.Planets[selectedStage].Track : null;
            Color accent = Accent;
            for (int index = 0; index < stars.Length; index++)
                stars[index].Present(stars[index].Track == activeTrack, system.IsStageConquered(boundStageIndices[index]),
                    detail, time, accent, selectionStyle, scale);
            SetVerticesDirty();
        }

        private void UpdateAvailability()
        {
            int unlocked = system.UnlockedStageCount;
            if (shownUnlockedCount == unlocked) return;
            shownUnlockedCount = unlocked;
            for (int index = 0; index < stars.Length; index++)
                stars[index].SetUnlocked(boundStageIndices[index] < unlocked);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (orbitPlane == null || Show == null) return;
            Matrix4x4 plane = Matrix4x4.TRS(orbitPlane.localPosition, orbitPlane.localRotation, orbitPlane.localScale);
            StageBackdropStyle style = system == null ? Show.Style : selectionStyle;
            float motion = chapterTwoLevel > 0 ? 1f : Show.Motion;
            SelectionSystemArt.Ambient(mesh, plane, radius, style, Show.Sample(66), clock * motion,
                decorationStrength * emphasis * Show.Intensity * .22f, restoration, completionCloud, chapterTwoLevel);
        }
    }
}
