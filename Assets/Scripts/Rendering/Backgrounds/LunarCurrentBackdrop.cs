using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // Silver crescents and broad tidal orbits; all motion follows the song clock.
    internal static class LunarCurrentBackdrop
    {
        public static void Draw(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float pulse, float density)
        {
            int currents = Mathf.RoundToInt(Mathf.Lerp(3f, 6f, density));
            for (int orbit = 0; orbit < currents; orbit++)
            {
                float radius = safeRadius + 110f + orbit * 68f;
                float phase = clock * .07f + orbit * .8f;
                Color tint = Color.Lerp(show.Primary, show.Secondary, orbit / (float)currents);
                DrawCurrent(mesh, center, radius, phase, tint,
                    level * show.Waves * (.2f + pulse * .025f), 12f + orbit * 3f);
            }

            int stars = Mathf.RoundToInt(Mathf.Lerp(28f, 88f, density));
            for (int index = 0; index < stars; index++)
            {
                float seed = Mathf.Repeat(index * .618034f, 1f);
                float angle = index * 137.508f + clock * (1.3f + index % 4 * .4f);
                float radius = safeRadius + 85f + seed * Mathf.Max(rect.width, rect.height) * .6f;
                Vector2 point = CurrentPoint(center, radius, angle * Mathf.Deg2Rad);
                float shimmer = .7f + .3f * Mathf.Sin(clock * .6f + index * 2.1f);
                Color tint = Alpha(Color.Lerp(show.Primary, show.Secondary, seed),
                    level * show.Stardust * shimmer * (.22f + seed * .45f));
                Disc(mesh, point, .7f + seed * 1.6f, tint, 6);
                if (index % 9 == 0)
                {
                    Line(mesh, point - Vector2.right * 4f, point + Vector2.right * 4f,
                        .65f, Alpha(tint, tint.a * .5f));
                    Line(mesh, point - Vector2.up * 4f, point + Vector2.up * 4f,
                        .65f, Alpha(tint, tint.a * .5f));
                }
            }

            float drift = Mathf.Sin(clock * .12f) * 9f;
            DrawMoon(mesh, center + new Vector2(-rect.width * .38f, rect.height * .22f + drift),
                rect.height * .125f, show.Primary, level * show.Corona, pulse);
            DrawMoon(mesh, center + new Vector2(rect.width * .41f, -rect.height * .24f - drift),
                rect.height * .068f, show.Secondary, level * show.Corona * .65f, pulse);
        }

        private static Vector2 CurrentPoint(Vector2 center, float radius, float angle)
        {
            float x = Mathf.Cos(angle) * radius * 1.36f;
            float y = Mathf.Sin(angle) * radius * .62f;
            // A fixed tilt makes the broad bands sweep diagonally past the playing field.
            return center + new Vector2(x * .95f + y * .31f, y * .95f - x * .31f);
        }

        private static void DrawCurrent(VertexHelper mesh, Vector2 center, float radius, float phase,
            Color tint, float opacity, float width)
        {
            const int segments = 128;
            int start = mesh.currentVertCount;
            for (int point = 0; point <= segments; point++)
            {
                float angle = point * Mathf.PI * 2f / segments;
                float ripple = Mathf.Sin(angle * 2f + phase) * 14f;
                float sheen = .25f + .75f * Mathf.Pow(.5f + .5f * Mathf.Cos(angle - phase), 3f);
                mesh.AddVert(CurrentPoint(center, radius + ripple - width, angle), Alpha(tint, 0f), Vector2.zero);
                mesh.AddVert(CurrentPoint(center, radius + ripple, angle), Alpha(tint, opacity * sheen), Vector2.zero);
                mesh.AddVert(CurrentPoint(center, radius + ripple + width, angle), Alpha(tint, 0f), Vector2.zero);
                if (point == 0) continue;
                int previous = start + (point - 1) * 3;
                for (int edge = 0; edge < 2; edge++)
                {
                    int vertex = previous + edge;
                    mesh.AddTriangle(vertex, vertex + 1, vertex + 4);
                    mesh.AddTriangle(vertex, vertex + 4, vertex + 3);
                }
            }
        }

        private static void DrawMoon(VertexHelper mesh, Vector2 center, float radius,
            Color tint, float opacity, float pulse)
        {
            for (int halo = 4; halo > 0; halo--)
                Disc(mesh, center, radius * (1f + halo * .12f + pulse * .012f),
                    Alpha(tint, opacity * .012f), 64);
            Disc(mesh, center, radius, Alpha(tint, opacity * .045f), 64);
            Ring(mesh, center, radius, .8f, Alpha(tint, opacity * .28f), 96);
            const int segments = 64;
            int start = mesh.currentVertCount;
            for (int point = 0; point <= segments; point++)
            {
                float angle = Mathf.Lerp(-Mathf.PI * .5f, Mathf.PI * .5f, point / (float)segments);
                float x = Mathf.Cos(angle) * radius;
                float y = Mathf.Sin(angle) * radius;
                mesh.AddVert(center + new Vector2(x * .55f, y), Alpha(tint, opacity * .12f), Vector2.zero);
                mesh.AddVert(center + new Vector2(x, y), Alpha(tint, opacity * .62f), Vector2.zero);
                if (point == 0) continue;
                int previous = start + (point - 1) * 2;
                mesh.AddTriangle(previous, previous + 1, previous + 3);
                mesh.AddTriangle(previous, previous + 3, previous + 2);
            }
        }
    }
}
