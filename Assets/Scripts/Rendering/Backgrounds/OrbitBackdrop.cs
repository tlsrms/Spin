using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // The orbit theme follows the same drawing boundary as the other stage themes.
    internal sealed class OrbitBackdrop
    {
        private ShowFrame show;
        private Vector2 center;
        private float safeRadius, density;
        private bool reducedMotion;

        public void Draw(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius, ShowFrame show,
            float clock, float level, float pulse, float beat, float density, bool reducedMotion)
        {
            this.center = center;
            this.safeRadius = safeRadius;
            this.show = show;
            this.density = density;
            this.reducedMotion = reducedMotion;
            float size = Mathf.Max(rect.width, rect.height);
            Glow(mesh, center + new Vector2(-rect.width * 0.43f, Mathf.Sin(clock * 0.21f) * 120f),
                size * 0.38f, Alpha(show.Primary, level * 0.22f));
            Glow(mesh, center + new Vector2(rect.width * 0.43f, Mathf.Cos(clock * 0.17f) * 130f),
                size * 0.36f, Alpha(show.Secondary, level * 0.2f));

            DrawTunnel(mesh, size, clock, level, pulse);
            DrawSpirals(mesh, size, clock, level);
            DrawRays(mesh, rect, clock, level, pulse);
            DrawWaves(mesh, rect, clock, level);
            DrawParticles(mesh, size, clock, level);
            DrawCorona(mesh, clock, level, pulse);

            float pulseRadius = safeRadius + 10f + Mathf.Repeat(beat, 1f) * 70f;
            if (!reducedMotion)
            {
                Ring(mesh, center, pulseRadius, 1.2f, Alpha(show.Primary, pulse * level * 0.15f));
                if (show.SectionAge < 4f)
                {
                    float phase = show.SectionAge / 4f;
                    Ring(mesh, center, safeRadius + 20f + phase * size * 0.4f, 2f,
                        Alpha(show.Secondary, (1f - phase) * level * 0.3f));
                }
            }
        }

        private void DrawTunnel(VertexHelper mesh, float size, float clock, float level, float pulse)
        {
            float alpha = show.Tunnel * level;
            if (alpha <= 0.001f) return;
            int count = LayerCount(1, 7);
            for (int ring = 0; ring < count; ring++)
            {
                float phase = Mathf.Repeat(ring / (float)count + clock * 0.075f, 1f);
                float radius = safeRadius * 0.85f + phase * phase * size * 0.75f;
                int start = mesh.currentVertCount;
                for (int point = 0; point <= 72; point++)
                {
                    float angle = point * Mathf.PI * 2f / 72f;
                    float ripple = 1f + Mathf.Sin(angle * 3f + clock * 0.4f + ring * 0.6f) * 0.07f
                        + Mathf.Cos(angle * 5f - clock * 0.23f) * 0.035f;
                    Vector2 radial = new Vector2(Mathf.Cos(angle) * 1.25f, Mathf.Sin(angle));
                    Vector2 current = center + radial * radius * ripple;
                    float sheen = 0.5f + 0.5f * Mathf.Sin(angle * 2f + clock * 0.7f + ring);
                    Color tint = Alpha(Color.Lerp(show.Primary, show.Secondary, sheen),
                        alpha * (1f - phase) * (0.2f + pulse * 0.08f));
                    // A continuous feathered ribbon, with curved contours instead of polygon frames.
                    AddRibbonPoint(mesh, start, point, current, radial.normalized,
                        5f + phase * 14f, tint);
                }
            }
        }

        private void DrawSpirals(VertexHelper mesh, float size, float clock, float level)
        {
            if (show.Tunnel <= 0.001f) return;
            int count = LayerCount(2, 6);
            for (int arm = 0; arm < count; arm++)
            {
                int start = mesh.currentVertCount;
                for (int point = 0; point <= 48; point++)
                {
                    float phase = point / 48f;
                    float angle = arm * 360f / count + phase * 95f + clock * 4f;
                    float radius = safeRadius + 20f + phase * size * 0.6f;
                    Vector2 direction = Polar(Vector2.zero, 1f, angle);
                    Vector2 position = center + direction * radius;
                    Color tint = Alpha(Color.Lerp(show.Secondary, show.Primary, phase),
                        Mathf.Sin(phase * Mathf.PI) * level * show.Tunnel * 0.22f);
                    AddRibbonPoint(mesh, start, point, position, direction,
                        8f + phase * 25f, tint);
                }
            }
        }

        private void DrawRays(VertexHelper mesh, Rect rect, float clock, float level, float pulse)
        {
            if (show.Rays <= 0f) return;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 origin = center + new Vector2(side * rect.width * 0.47f, -rect.height * 0.53f);
                int count = LayerCount(1, 4);
                for (int i = 0; i < count; i++)
                {
                    float sweep = Mathf.Sin(clock * 0.36f + i * 0.7f) * 0.14f;
                    Vector2 end = center + new Vector2(side * rect.width * (0.15f + i * 0.13f + sweep), rect.height * 0.6f);
                    Color tint = Alpha(side < 0 ? show.Primary : show.Secondary,
                        level * show.Rays * (0.12f + pulse * 0.08f));
                    int start = mesh.currentVertCount;
                    Vector2 direction = (end - origin).normalized;
                    Vector2 normal = new Vector2(-direction.y, direction.x);
                    for (int point = 0; point <= 24; point++)
                    {
                        float phase = point / 24f;
                        Vector2 position = Vector2.Lerp(origin, end, phase)
                            + normal * Mathf.Sin(phase * Mathf.PI) * (40f + i * 16f);
                        AddRibbonPoint(mesh, start, point, position, normal,
                            2f + phase * 15f, Alpha(tint, tint.a * Mathf.Sin(phase * Mathf.PI)));
                    }
                }
            }
        }

        private void DrawWaves(VertexHelper mesh, Rect rect, float clock, float level)
        {
            if (show.Waves <= 0.001f) return;
            int count = LayerCount(1, 3);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int ribbon = 0; ribbon < count; ribbon++)
                {
                    int start = mesh.currentVertCount;
                    for (int point = 0; point <= 40; point++)
                    {
                        float y = Mathf.Lerp(-rect.height * 0.6f, rect.height * 0.6f, point / 40f);
                        float wobble = Mathf.Sin(y * 0.009f + clock * 0.85f + ribbon * 0.6f) * (32f + show.Energy * 26f);
                        float x = side * (safeRadius + 60f + ribbon * 27f + wobble);
                        Vector2 current = center + new Vector2(x, y);
                        float taper = Mathf.Sin(point / 40f * Mathf.PI);
                        Color tint = Alpha(Color.Lerp(show.Primary, show.Secondary, point / 40f),
                            level * show.Waves * (0.4f - ribbon * 0.07f) * taper);
                        AddRibbonPoint(mesh, start, point, current, Vector2.right,
                            7f + ribbon * 4f, tint);
                    }
                }
            }
        }

        private void DrawParticles(VertexHelper mesh, float size, float clock, float level)
        {
            int count = reducedMotion ? LayerCount(4, 20) : LayerCount(8, 64);
            for (int i = 0; i < count; i++)
            {
                float seed = Mathf.Repeat(i * 0.618034f, 1f);
                float phase = Mathf.Repeat(seed + clock * (0.025f + (i % 4) * 0.008f), 1f);
                float angle = i * 137.508f + Mathf.Sin(clock * 0.1f) * 4f;
                float radius = safeRadius + 28f + phase * size * 0.5f;
                float fade = Mathf.Sin(phase * Mathf.PI);
                Color tint = Alpha(i % 2 == 0 ? show.Primary : show.Secondary, level * fade * 0.45f);
                Vector2 end = Polar(center, radius, angle);
                float length = reducedMotion ? 2f : 2f + 18f * phase * show.Energy;
                Line(mesh, Polar(center, radius - length, angle), end, i % 3 == 0 ? 1.8f : 1f, tint);
                if (i % 7 == 0)
                {
                    float twinkle = reducedMotion ? 0.3f : 0.3f + 0.7f * Mathf.Pow(
                        0.5f + 0.5f * Mathf.Sin(clock * 1.7f + i), 3f);
                    Glow(mesh, end, 8f + 12f * twinkle, Alpha(tint, tint.a * twinkle * 0.5f));
                    Disc(mesh, end, 1.1f, Alpha(Color.white, tint.a * twinkle), 8);
                }
            }
        }

        private void DrawCorona(VertexHelper mesh, float clock, float level, float pulse)
        {
            if (show.Corona <= 0.001f) return;
            int count = LayerCount(4, 12);
            float span = 360f / count;
            for (int petal = 0; petal < count; petal++)
            {
                int start = mesh.currentVertCount;
                for (int point = 0; point <= 16; point++)
                {
                    float phase = point / 16f;
                    float crest = Mathf.Sin(phase * Mathf.PI);
                    float angle = petal * span + phase * span * (22f / 30f) + clock * 2f;
                    float radius = safeRadius + 55f + crest * (25f + show.Energy * 35f + pulse * 15f);
                    Vector2 radial = Polar(Vector2.zero, 1f, angle);
                    Color tint = Alpha(Color.Lerp(show.Primary, show.Secondary, phase),
                        level * show.Corona * crest * (0.1f + show.Energy * 0.2f));
                    AddRibbonPoint(mesh, start, point, center + radial * radius, radial,
                        4f + crest * 7f, tint);
                }
            }
        }

        // Keep curves smooth while changing the number of light layers.
        private int LayerCount(int minimum, int maximum) => Mathf.RoundToInt(Mathf.Lerp(minimum, maximum, density));

        private static void AddRibbonPoint(VertexHelper mesh, int start, int point, Vector2 position,
            Vector2 normal, float width, Color tint)
        {
            mesh.AddVert(position - normal * width, Alpha(tint, 0f), Vector2.zero);
            mesh.AddVert(position, tint, Vector2.zero);
            mesh.AddVert(position + normal * width, Alpha(tint, 0f), Vector2.zero);
            if (point == 0) return;
            int previous = start + (point - 1) * 3;
            for (int side = 0; side < 2; side++)
            {
                int v = previous + side;
                mesh.AddTriangle(v, v + 1, v + 4);
                mesh.AddTriangle(v, v + 4, v + 3);
            }
        }

    }
}
