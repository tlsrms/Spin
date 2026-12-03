using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // Broken stellar shells and two plasma fissures follow the song's section energy.
    internal static class PulsarRiftBackdrop
    {
        public static void Draw(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float pulse, float density)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            Stars(mesh, rect, show.Primary, clock, level, density);
            for (int side = -1; side <= 1; side += 2)
                Fissure(mesh, rect, center, safeRadius, side, show, clock, level);
            int shells = Mathf.RoundToInt(Mathf.Lerp(3f, 6f, density));
            for (int shell = 0; shell < shells; shell++)
            {
                float phase = Mathf.Repeat(shell / (float)shells - clock * .025f, 1f);
                float radius = safeRadius + 28f + phase * Mathf.Max(rect.width, rect.height) * .45f;
                float fade = Mathf.Sin(phase * Mathf.PI) * level * show.Waves;
                for (int fragment = 0; fragment < 6; fragment++)
                {
                    float angle = fragment * 60f + shell * 13f + clock * (shell % 2 == 0 ? 1.5f : -1.5f);
                    Color tint = Color.Lerp(show.Primary, show.Secondary, fragment / 5f);
                    Arc(mesh, center, radius, 1f + pulse * .35f, angle, angle + 24f,
                        Alpha(tint, fade * .35f), 20);
                    Line(mesh, Polar(center, radius, angle), Polar(center, radius + 8f, angle),
                        .6f, Alpha(tint, fade * .45f));
                }
            }
            int sparks = Mathf.RoundToInt(Mathf.Lerp(18f, 40f, density));
            for (int index = 0; index < sparks; index++)
            {
                float phase = Mathf.Repeat(index * .618034f + clock * .026f, 1f);
                float angle = index * 137.5f + Mathf.Sin(clock * .1f + index) * 8f;
                float distance = safeRadius + 38f + phase * rect.width * .52f;
                Vector2 head = Polar(center, distance, angle);
                Vector2 tail = Polar(center, distance - 5f - phase * 12f, angle);
                Line(mesh, tail, head, .65f, Alpha(show.Secondary,
                    Mathf.Sin(phase * Mathf.PI) * show.Rays * level * .45f));
            }
        }

        private static void Stars(VertexHelper mesh, Rect rect, Color tint, float clock, float level, float density)
        {
            int count = Mathf.RoundToInt(Mathf.Lerp(36f, 84f, density));
            for (int index = 0; index < count; index++)
            {
                float x = Mathf.Repeat(index * .754878f + clock * .0002f, 1f);
                float y = Mathf.Repeat(index * .569840f - clock * .0003f, 1f);
                float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(x, 1f - x), Mathf.Min(y, 1f - y)) * 20f);
                Vector2 position = new Vector2(rect.xMin + x * rect.width, rect.yMin + y * rect.height);
                Disc(mesh, position, .6f + index % 3 * .25f, Alpha(tint, edge * level * .35f), 8);
            }
        }

        private static void Fissure(VertexHelper mesh, Rect rect, Vector2 center, float radius, int side,
            ShowFrame show, float clock, float level)
        {
            const int segments = 72;
            int start = mesh.currentVertCount;
            for (int index = 0; index <= segments; index++)
            {
                float t = index / (float)segments;
                Vector2 position = center + new Vector2(side * (radius * .78f + t * rect.width * .5f),
                    side * (radius * .52f + Mathf.Sin(t * 6f - clock * .15f) * rect.height * .12f - t * rect.height * .32f));
                Vector2 width = Vector2.up * (12f + Mathf.Sin(t * Mathf.PI) * (18f + show.Energy * 30f));
                Color tint = Color.Lerp(show.Primary, show.Secondary, t);
                float opacity = Mathf.Sin(t * Mathf.PI) * level * (.1f + show.Corona * .22f);
                mesh.AddVert(position - width, Alpha(tint, 0f), Vector2.zero);
                mesh.AddVert(position, Alpha(tint, opacity), Vector2.zero);
                mesh.AddVert(position + width, Alpha(tint, 0f), Vector2.zero);
                if (index == 0) continue;
                int previous = start + (index - 1) * 3;
                for (int row = 0; row < 2; row++)
                {
                    mesh.AddTriangle(previous + row, previous + row + 1, previous + row + 4);
                    mesh.AddTriangle(previous + row, previous + row + 4, previous + row + 3);
                }
            }
        }

        public static void DrawHit(VertexHelper mesh, Vector2 center, float radius, float angle, float phase, Color tint)
        {
            float distance = radius + 30f + phase * 100f;
            float fade = (1f - phase) * (1f - phase) * tint.a;
            Arc(mesh, center, distance, 1.2f, angle - 12f - phase * 10f, angle + 12f + phase * 10f,
                Alpha(tint, fade), 24);
            for (int side = -1; side <= 1; side += 2)
            {
                float direction = angle + side * (7f + phase * 20f);
                Line(mesh, Polar(center, distance, direction), Polar(center, distance + 10f, direction),
                    .9f, Alpha(tint, fade));
            }
        }
    }
}
