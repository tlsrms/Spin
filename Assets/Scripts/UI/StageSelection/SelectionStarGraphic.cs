using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SelectionStarGraphic : Graphic
    {
        [SerializeField] private SpinTrack track;
        [SerializeField] private bool mainStage;
        [SerializeField] private SelectionOrbitGraphic orbit;
        [SerializeField, TextArea(2, 5)] private string description;
        [SerializeField, Min(.1f)] private float orbitalSpeed = 6f;
        [SerializeField] private bool selected;
        private bool conquered, orbitInitialized;
        private float detail = 1f, orbitRadius, initialAngle;
        private StageBackdropStyle style;
        private Color tone = SelectionSpaceArt.Gold;
        private float clock, pulseStartedAt = -100f;
        private bool finalePulse;
        public SpinTrack Track => track;
        public bool IsMainStage => mainStage;
        public bool HasOrbit => orbit != null;
        public string Description => description;
        public void SetUnlocked(bool unlocked)
        {
            if (gameObject.activeSelf != unlocked) gameObject.SetActive(unlocked);
            if (orbit != null && orbit.gameObject.activeSelf != unlocked) orbit.gameObject.SetActive(unlocked);
        }

        public void InitializeOrbit()
        {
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
                bool lunar = style == StageBackdropStyle.LunarCurrent;
                orbit.Present(active, complete, zoom, Color.Lerp(SelectionSpaceArt.Starlight, tone, lunar ? .7f : .15f),
                    lunar ? tone : SelectionSpaceArt.Gold);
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
            if (highlighted)
            {
                if (age >= 0f && age < duration)
                {
                    float progress = age / duration;
                    SelectionSpaceArt.Glow(mesh, point, Vector2.one * radius * 3.5f,
                        SelectionSpaceArt.SelectionOrange, (1f - progress) * .25f);
                }
            }
        }
    }
}
