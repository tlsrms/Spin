using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SolarSystemMapGraphic : Graphic
    {
        [SerializeField] private RectTransform systemSpace;
        [SerializeField] private SelectionSystemGraphic[] systemViews;
        [SerializeField] private Vector2 focus = new Vector2(-.17f, .035f);
        [SerializeField, Range(.1f, .6f)] private float radiusFraction = .3f;
        [SerializeField, Min(100f)] private float systemSpacing = 360f;
        [SerializeField, Min(.1f)] private float scrollDuration = .28f;
        private SelectionSystemGraphic[] boundSystems;
        private SpinChapter chapter;
        private int selectedSystem = -1, selectedStage;
        private bool inside;
        private float detail;
        private float clock;
        private float scrollPosition, scrollFrom, scrollTarget, scrollProgress = 1f;
        private float entryProgress = 1f;
        public bool IsTransitioning => scrollProgress < 1f;
        public float Zoom => Mathf.SmoothStep(0f, 1f, detail);
        private SelectionSystemGraphic Selected => boundSystems != null && selectedSystem >= 0
            && selectedSystem < boundSystems.Length ? boundSystems[selectedSystem] : null;
        public string SelectedDescription => Selected == null ? string.Empty : Selected.DescriptionFor(selectedStage);
        public string SelectedSystemDescription => Selected == null ? string.Empty : Selected.Summary;
        public Color SelectedAccent => Selected == null ? SelectionSpaceArt.Gold : Selected.Accent;
        private float Radius => Mathf.Min(rectTransform.rect.width * radiusFraction, rectTransform.rect.height * .48f);
        public Vector2 DestinationCenter => rectTransform.rect.center + Vector2.Scale(rectTransform.rect.size, focus);
        public float DestinationRadius => Radius * 1.25f;
        public Vector2 GalaxyCenter => GalaxyArt.EntryCenter(rectTransform.rect, DestinationCenter, entryProgress);
        public float GalaxyRadius => GalaxyArt.EntryRadius(rectTransform.rect, DestinationRadius, entryProgress);
        private float MapScale => Selected == null ? 1f : Mathf.Max(.01f, Radius / Selected.Radius) * Mathf.Lerp(.91f, 1f, Zoom)
            * GalaxyRadius / Mathf.Max(1f, DestinationRadius);

        public void SetEntryProgress(float progress)
        {
            if (Mathf.Approximately(entryProgress, progress)) return;
            entryProgress = Mathf.Clamp01(progress);
            Present();
            SetVerticesDirty();
        }

        public bool Configure(IReadOnlyList<StageSystem> systems, SpinChapter value)
        {
            if (systemSpace == null || systemViews == null) return Missing("system space or level views");
            var bindings = new SelectionSystemGraphic[systems.Count];
            for (int index = 0; index < systems.Count; index++)
            {
                foreach (SelectionSystemGraphic view in systemViews)
                {
                    if (view == null || view.Level != systems[index].Level) continue;
                    if (bindings[index] != null) return Missing($"unique view for {systems[index].Level.name}");
                    bindings[index] = view;
                }
                if (bindings[index] == null) return Missing($"authored view for {systems[index].Level.name}");
                if (!bindings[index].Bind(systems[index], value == null ? 0 : value.Number)) return false;
            }
            chapter = value;
            boundSystems = bindings;
            selectedSystem = -1;
            foreach (SelectionSystemGraphic view in systemViews)
                if (view != null) view.gameObject.SetActive(System.Array.IndexOf(boundSystems, view) >= 0);
            raycastTarget = false;
            return true;
        }

        private bool Missing(string binding)
        {
            Debug.LogError($"SPIN: StageSelect is missing {binding}. Place and bind it in the scene.", this);
            return false;
        }

        public void Display(int system, int stage, bool insideSystem, bool immediate, int direction = 0)
        {
            int previous = selectedSystem;
            selectedSystem = system;
            selectedStage = stage;
            inside = insideSystem;
            if (immediate) detail = inside ? 1f : 0f;
            if (immediate || previous < 0)
            {
                scrollPosition = scrollFrom = scrollTarget = Mathf.Max(0, system);
                scrollProgress = 1f;
            }
            else if (system >= 0 && system != previous)
            {
                int count = boundSystems.Length;
                int step = system - previous;
                if (direction != 0) step = direction < 0 ? -1 : 1;
                else if (count > 2 && previous == count - 1 && system == 0) step = 1;
                else if (count > 2 && previous == 0 && system == count - 1) step = -1;
                scrollFrom = scrollPosition;
                scrollTarget += step;
                scrollProgress = 0f;
            }
            Present();
            SetVerticesDirty();
        }

        public void PulseSelectedStage(bool finale)
        {
            if (Selected != null) Selected.PulseStage(selectedStage, clock, finale);
        }

        private void Update()
        {
            if (boundSystems == null) return;
            float delta = Time.unscaledDeltaTime;
            clock += delta;
            detail = Mathf.MoveTowards(detail, inside ? 1f : 0f, delta / .22f);
            scrollProgress = Mathf.MoveTowards(scrollProgress, 1f, delta / scrollDuration);
            scrollPosition = Mathf.Lerp(scrollFrom, scrollTarget, Mathf.SmoothStep(0f, 1f, scrollProgress));
            Present();
            SetVerticesDirty();
        }

        private void Present()
        {
            if (boundSystems == null) return;
            systemSpace.anchoredPosition = GalaxyCenter;
            systemSpace.localScale = Vector3.one * MapScale;
            for (int index = 0; index < boundSystems.Length; index++)
            {
                float relative = index - scrollPosition;
                if (boundSystems.Length > 1)
                    relative = Mathf.Repeat(relative + boundSystems.Length * .5f, boundSystems.Length) - boundSystems.Length * .5f;
                else relative = 0f;
                var view = boundSystems[index];
                float distance = Mathf.Abs(relative);
                bool selected = index == selectedSystem;
                float opacity = selectedSystem < 0 ? 0f : 1f - Mathf.SmoothStep(0f, 1f, distance);
                view.rectTransform.anchoredPosition = Vector2.down * relative * systemSpacing * .22f;
                view.Present(selected, selectedStage, Zoom, clock, opacity);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (chapter == null) return;
            // The home galaxy recedes behind the system while the windshield stays fixed.
            GalaxyArt.Draw(mesh, GalaxyCenter, GalaxyRadius, chapter, clock, .16f * entryProgress);
        }
    }
}
