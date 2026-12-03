using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SelectionStarGraphic : Graphic, IPointerClickHandler
    {
        [SerializeField] private SpinTrack track;
        [SerializeField] private bool mainStage;
        [SerializeField] private SelectionOrbitGraphic orbit;
        [SerializeField, TextArea(2, 5)] private string description;
        [SerializeField, Min(.1f)] private float orbitalSpeed = 6f;
        [SerializeField] private bool selected;
        private bool conquered, orbitInitialized, unlocked = true;
        private StageBackdropStyle style;
        private Color tone = SelectionSpaceArt.Gold;
        private float detail = 1f, orbitRadius, initialAngle;
        private float clock, pulseStartedAt = -100f;
        private bool finalePulse;
        public SpinTrack Track => track;
        public bool IsMainStage => mainStage;
        public bool HasOrbit => orbit != null;
        public string Description => description;
        public void SetUnlocked(bool unlocked)
        {
            this.unlocked = unlocked;
            raycastTarget = unlocked;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (orbit != null && !orbit.gameObject.activeSelf) orbit.gameObject.SetActive(true);
            canvasRenderer.SetAlpha(unlocked ? 1f : .38f);
        }

        public void InitializeOrbit()
        {
            raycastPadding = Vector4.one * -3f;
            if (orbitInitialized) return;
            orbitInitialized = true;
            Vector2 position = rectTransform.anchoredPosition;
            orbitRadius = mainStage ? 0f : orbit.rectTransform.rect.width * .5f;
            initialAngle = Mathf.Atan2(position.y, position.x) * Mathf.Rad2Deg;
        }

        public void AdvanceOrbit(float time)
        {
            if (mainStage || !orbitInitialized) return;
            rectTransform.anchoredPosition = Polar(Vector2.zero, orbitRadius, initialAngle + time * orbitalSpeed);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (unlocked && eventData.button == PointerEventData.InputButton.Left)
                GetComponentInParent<StageSelectView>()?.SelectPlanet(track);
        }

        public void PulseSelection(float time, bool finale)
        {
            pulseStartedAt = time;
            finalePulse = finale;
            SetVerticesDirty();
        }

        public void Present(bool active, bool complete, float zoom, float time, Color tint,
            StageBackdropStyle backdrop, Vector3 planeScale)
        {
            selected = active; conquered = complete; detail = zoom; style = backdrop; tone = tint; clock = time;
            // Counter only the illustration's flattening so the symbols stay circular.
            rectTransform.localScale = new Vector3(1f / Mathf.Max(.01f, planeScale.x),
                1f / Mathf.Max(.01f, planeScale.y), 1f);
            if (orbit != null)
            {
                bool lunar = backdrop == StageBackdropStyle.LunarCurrent;
                orbit.Present(active, complete, unlocked, zoom, Color.Lerp(SelectionSpaceArt.Starlight, tint, lunar ? .7f : .15f),
                    lunar ? tint : SelectionSpaceArt.Gold);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 point = rectTransform.rect.center;
            float radius = rectTransform.rect.width * .5f;
            if (!Application.isPlaying && mainStage && track != null && track.StageShow != null)
            {
                style = track.StageShow.Style;
                tone = track.StageShow.Sample(66).Secondary;
            }
            bool highlighted = selected && detail > .001f;
            float age = clock - pulseStartedAt;
            float duration = finalePulse ? .42f : .26f;
            float pulse = age >= 0f ? 1f - Mathf.Clamp01(age / duration) : 0f;
            float haloRadius = Mathf.Max(5f, radius * 1.35f + 2f) * (1f + pulse * .12f);
            float emphasis = highlighted ? Mathf.Clamp01(detail) : 0f;
            SelectionSpaceArt.SelectionOrbits(mesh, point, haloRadius, clock, emphasis, false);
            SelectionStarArt.Draw(mesh, point, radius, mainStage, style, tone, highlighted);
            SelectionSpaceArt.SelectionOrbits(mesh, point, haloRadius, clock, emphasis, true);
            if (conquered)
                Disc(mesh, point + new Vector2(radius * .9f, -radius * .9f), .65f, SelectionSpaceArt.Gold, 12);
            if (highlighted && age >= 0f && age < duration)
                SelectionSpaceArt.Glow(mesh, point, Vector2.one * radius * 3.5f,
                    SelectionSpaceArt.SelectionOrange, pulse * .25f);
        }
    }
}
