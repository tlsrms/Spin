using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // A tilted accretion disc with orbital debris and opposed plasma streams.
    // The caller supplies the song clock and draws the note/HUD shields last.
    internal static class GravityDriveBackdrop
    {
        private const float Tilt = -.42f;

        public static void Draw(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float pulse, float density)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            DrawStars(mesh, rect, show, clock, level, density);
            DrawDisc(mesh, rect, center, safeRadius, show, clock, level, pulse, density);
            DrawJets(mesh, rect, center, safeRadius, show, clock, level, pulse);
            DrawDebris(mesh, rect, center, safeRadius, show, clock, level, density);
        }

        private static Vector2 OrbitPoint(Vector2 center, float radius, float squash, float angle)
        {
            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius * squash;
            return center + new Vector2(x * Mathf.Cos(Tilt) - y * Mathf.Sin(Tilt),
                x * Mathf.Sin(Tilt) + y * Mathf.Cos(Tilt));
        }

        private static void DrawStars(VertexHelper mesh, Rect rect, ShowFrame show, float clock, float level, float density)
        {
            int count = Mathf.RoundToInt(Mathf.Lerp(35f, 90f, density));
            for (int star = 0; star < count; star++)
            {
                float seed = Mathf.Repeat(star * .618034f, 1f);
                float u = Mathf.Repeat(star * .754878f + clock * .0005f, 1f);
                float v = Mathf.Repeat(star * .569840f - clock * .0003f, 1f);
                float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * 24f);
                Vector2 point = new Vector2(rect.xMin + u * rect.width, rect.yMin + v * rect.height);
                Disc(mesh, point, .7f + seed, Alpha(show.Primary, level * (.18f + seed * .4f) * edge), 8);
            }
        }

        private static void DrawDisc(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float pulse, float density)
        {
            float alpha = show.Accretion * level;
            if (alpha <= .001f) return;
            int count = Mathf.RoundToInt(Mathf.Lerp(5f, 10f, density));
            float extent = Mathf.Max(safeRadius * 1.5f, rect.width * .64f);
            for (int ring = 0; ring < count; ring++)
            {
                float fraction = ring / (float)(count - 1);
                float radius = Mathf.Lerp(safeRadius * 1.1f, extent, fraction);
                float squash = .48f + fraction * .15f;
                Color tint = Color.Lerp(show.Primary, show.Secondary, fraction);
                // Broad glow and a fine luminous filament share the same ellipse.
                EllipseBand(mesh, center, radius, squash, 14f + fraction * 24f,
                    clock * .35f - ring * .7f, Alpha(tint, alpha * .15f));
                EllipseBand(mesh, center, radius, squash, 1.3f + pulse * .45f,
                    clock * .35f - ring * .7f, Alpha(tint, alpha * (.36f + pulse * .07f)));
            }
            // Light bending around the dark center is visible only outside the protected board.
            for (int arc = 0; arc < 3; arc++)
            {
                float start = -42f + arc * 120f + clock * 4f;
                Arc(mesh, center, safeRadius + 34f + arc * 9f, 1.5f,
                    start, start + 76f, Alpha(show.Primary, alpha * .28f), 48);
            }
        }

        private static void EllipseBand(VertexHelper mesh, Vector2 center, float radius, float squash,
            float width, float phase, Color tint)
        {
            const int segments = 160;
            int start = mesh.currentVertCount;
            for (int point = 0; point <= segments; point++)
            {
                float angle = point * Mathf.PI * 2f / segments;
                Vector2 position = OrbitPoint(center, radius, squash, angle);
                Vector2 tangent = OrbitPoint(Vector2.zero, 1f, squash, angle + Mathf.PI * .5f).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x) * width;
                float highlight = .36f + .64f * Mathf.Pow(.5f + .5f * Mathf.Sin(angle * 3f - phase), 2f);
                mesh.AddVert(position - normal, Alpha(tint, 0f), Vector2.zero);
                mesh.AddVert(position, Alpha(tint, tint.a * highlight), Vector2.zero);
                mesh.AddVert(position + normal, Alpha(tint, 0f), Vector2.zero);
                if (point > 0) JoinRibbon(mesh, start + (point - 1) * 3);
            }
        }

        private static void DrawJets(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float pulse)
        {
            float alpha = show.Jets * level;
            if (alpha <= .001f) return;
            const int segments = 56;
            for (int side = -1; side <= 1; side += 2)
            {
                int start = mesh.currentVertCount;
                for (int point = 0; point <= segments; point++)
                {
                    float t = point / (float)segments;
                    Vector2 position = center + new Vector2(side * (safeRadius + 42f + t * rect.width * .48f),
                        side * (32f + t * rect.height * .3f + Mathf.Sin(t * 9f - clock * .7f) * t * 15f));
                    Vector2 normal = new Vector2(-.3f, 1f).normalized
                        * (6f + t * (28f + show.Energy * 24f));
                    float fade = Mathf.Sin(t * Mathf.PI) * (.65f + pulse * .15f);
                    Color tint = Color.Lerp(show.Primary, show.Secondary, t);
                    mesh.AddVert(position - normal, Alpha(tint, 0f), Vector2.zero);
                    mesh.AddVert(position, Alpha(tint, alpha * Mathf.Max(0f, fade) * .4f), Vector2.zero);
                    mesh.AddVert(position + normal, Alpha(tint, 0f), Vector2.zero);
                    if (point > 0) JoinRibbon(mesh, start + (point - 1) * 3);
                }
            }
        }

        private static void DrawDebris(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float density)
        {
            float alpha = show.Debris * level;
            if (alpha <= .001f) return;
            int count = Mathf.RoundToInt(Mathf.Lerp(22f, 60f, density));
            float extent = Mathf.Max(safeRadius * 1.6f, rect.width * .66f);
            for (int rock = 0; rock < count; rock++)
            {
                float seed = Mathf.Repeat(rock * .618034f, 1f);
                float radius = Mathf.Lerp(safeRadius * 1.25f, extent, seed);
                float angle = rock * 2.399963f + clock * (.06f + (1f - seed) * .09f);
                Vector2 position = OrbitPoint(center, radius, .5f + seed * .16f, angle);
                float size = 2f + seed * 4f;
                Color tint = Color.Lerp(show.Primary, show.Secondary, seed);
                Vector2 tail = OrbitPoint(center, radius, .5f + seed * .16f, angle - .035f);
                Line(mesh, tail, position, .8f, Alpha(tint, alpha * .2f));
                int start = mesh.currentVertCount;
                mesh.AddVert(position, Alpha(tint, alpha * .32f), Vector2.zero);
                for (int vertex = 0; vertex < 5; vertex++)
                    mesh.AddVert(Polar(position, size * (vertex % 2 == 0 ? 1f : .65f),
                        vertex * 72f + rock * 31f + clock * (8f + seed * 10f)),
                        Alpha(tint, alpha * .55f), Vector2.zero);
                for (int vertex = 0; vertex < 5; vertex++)
                    mesh.AddTriangle(start, start + vertex + 1, start + (vertex + 1) % 5 + 1);
            }
        }

        public static void DrawHit(VertexHelper mesh, Vector2 center, float radius, float angle, float phase, Color tint)
        {
            float fade = (1f - phase) * (1f - phase) * tint.a;
            for (int direction = -1; direction <= 1; direction += 2)
            {
                float head = angle + direction * phase * 22f;
                Arc(mesh, center, radius + 78f, 1.4f, head - direction * 10f, head,
                    Alpha(tint, fade), 16);
                Disc(mesh, Polar(center, radius + 78f, head), 2f, Alpha(tint, fade), 10);
            }
        }

        private static void JoinRibbon(VertexHelper mesh, int from)
        {
            for (int row = 0; row < 2; row++)
            {
                int index = from + row;
                mesh.AddTriangle(index, index + 1, index + 4);
                mesh.AddTriangle(index, index + 4, index + 3);
            }
        }
    }
}
