using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StageBackdropGraphic : Graphic
    {
        private readonly StageBackdropHits hits = new StageBackdropHits();
        private readonly OrbitBackdrop orbit = new OrbitBackdrop();
        private ShowFrame show;
        private double songTime;
        private float beat;
        private Vector2 center;
        private float safeRadius;
        private float intensity;
        private float density;
        private float motionScale;
        private float flash;
        private bool reducedMotion;
        private StageBackdropStyle style;
        private static readonly Color QuietColor = new Color32(16, 16, 34, 255);

        public void Present(ShowFrame frame, double time, float songBeat, Vector2 origin,
            float protectedRadius, float strength, float detail, float motion, bool reduced,
            StageBackdropStyle backdropStyle = StageBackdropStyle.Orbit, float flash = 0f)
        {
            show = frame; songTime = time; beat = songBeat; center = origin;
            safeRadius = protectedRadius; intensity = strength; reducedMotion = reduced;
            density = Mathf.Clamp01(detail); motionScale = Mathf.Clamp01(motion);
            this.flash = Mathf.Clamp01(flash);
            style = backdropStyle;
            raycastTarget = false;
            SetVerticesDirty();
        }

        public void AddHit(double time, float angle, float strength) => hits.Add(time, angle, strength);

        public void Hide()
        {
            if (intensity == 0f) return;
            intensity = 0f;
            SetVerticesDirty();
        }

        public void Clear()
        {
            hits.Clear();
            Hide();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            ComicBackdrop.Draw(mesh, rect);
            if (intensity <= 0f) return;
            float clock = reducedMotion ? 0f : (float)songTime * motionScale;
            float pulse = reducedMotion ? 0f : Mathf.Exp(-Mathf.Repeat(beat, 1f) * 6f);
            float level = intensity * show.Brightness * (0.3f + show.Energy * 0.7f) * .55f;

            if (style == StageBackdropStyle.PulsarRift)
            {
                PulsarRiftBackdrop.Draw(mesh, rect, center, safeRadius, show,
                    reducedMotion ? 0f : clock, level, pulse, density);
            }
            else if (style == StageBackdropStyle.LunarCurrent)
            {
                LunarCurrentBackdrop.Draw(mesh, rect, center, safeRadius, show,
                    reducedMotion ? 0f : clock, level, pulse, density);
            }
            else if (style == StageBackdropStyle.GravityDrive)
            {
                GravityDriveBackdrop.Draw(mesh, rect, center, safeRadius, show,
                    reducedMotion ? 0f : clock, level, pulse, density);
            }
            else if (style == StageBackdropStyle.DawnNebula)
            {
                DawnNebulaBackdrop.Draw(mesh, rect, center, safeRadius, show,
                    reducedMotion ? 0f : clock, level, pulse, density);
            }
            else if (style == StageBackdropStyle.PrismCity)
            {
                PrismCityBackdrop.Draw(mesh, rect, center, safeRadius, show,
                    reducedMotion ? 0f : clock, level, pulse, density, reducedMotion);
            }
            else
            {
                orbit.Draw(mesh, rect, center, safeRadius, show, clock, level, pulse, beat, density, reducedMotion);
            }

            if (!reducedMotion) hits.Draw(mesh, style, songTime, center, safeRadius, show, level, density);
            if (flash > 0f)
                Line(mesh, new Vector2(rect.xMin, rect.center.y), new Vector2(rect.xMax, rect.center.y),
                    rect.height, Alpha(Color.Lerp(show.Secondary, Color.white, .65f), intensity * flash * .35f));

            // Protect the circular playfield while keeping the background visible above and below it.
            Shield(mesh, safeRadius * 0.96f, safeRadius + 70f);
        }

        private void Shield(VertexHelper mesh, float inner, float outer)
        {
            Color dark = QuietColor;
            Disc(mesh, center, inner, dark, 128);
            int start = mesh.currentVertCount;
            for (int i = 0; i <= 128; i++)
            {
                float angle = i * 360f / 128;
                mesh.AddVert(Polar(center, inner, angle), dark, Vector2.zero);
                mesh.AddVert(Polar(center, outer, angle), Alpha(dark, 0f), Vector2.zero);
            }
            for (int i = 0; i < 128; i++)
            {
                int v = start + i * 2;
                mesh.AddTriangle(v, v + 1, v + 3);
                mesh.AddTriangle(v, v + 3, v + 2);
            }
        }

    }
}
