using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // All motion uses the song clock supplied by the owner; no scene objects or per-frame allocations.
    internal static class DawnNebulaBackdrop
    {
        private static readonly Color SpaceBlue = new Color(.17f, .22f, .38f);
        private static readonly Color StarWhite = new Color(.94f, .91f, .84f);

        public static void Draw(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float pulse, float density)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            DrawNebula(mesh, rect, show, clock, level);
            DrawStars(mesh, rect, center, safeRadius, show, clock, level, density);
            DrawMoon(mesh, rect, show, clock, level);
            DrawAurora(mesh, rect, show, clock, level * (1f + pulse * .06f));
        }

        private static void DrawNebula(VertexHelper mesh, Rect rect, ShowFrame show, float clock, float level)
        {
            float alpha = level * show.Nebula;
            if (alpha <= .001f) return;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int cloud = 0; cloud < 6; cloud++)
                {
                    float phase = cloud * 1.9f + side;
                    Vector2 position = rect.center + new Vector2(
                        side * rect.width * (.28f + .09f * Mathf.Sin(phase + clock * .035f)),
                        rect.height * (-.36f + cloud * .14f + .025f * Mathf.Sin(clock * .08f + phase)));
                    Vector2 extent = new Vector2(rect.width * (.23f + cloud % 3 * .035f), rect.height * .25f);
                    Color tint = Color.Lerp(SpaceBlue, side < 0 ? show.Primary : show.Secondary,
                        .45f + .08f * cloud);
                    SoftEllipse(mesh, position, extent, side * .5f, Alpha(tint, alpha * .48f));
                }
            }
        }

        private static void DrawStars(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float density)
        {
            float alpha = level * show.Stardust;
            if (alpha <= .001f) return;
            float protectedDistance = (safeRadius + 24f) * (safeRadius + 24f);
            for (int layer = 0; layer < 3; layer++)
            {
                int count = Mathf.RoundToInt(Mathf.Lerp(30f, 62f, density)) - layer * 6;
                for (int star = 0; star < count; star++)
                {
                    float seed = Mathf.Repeat(star * .618034f + layer * .27f, 1f);
                    float u = Mathf.Repeat(star * .754878f + layer * .31f + clock * .0008f * (layer + 1), 1f);
                    float v = Mathf.Repeat(star * .569840f + layer * .43f + clock * .0003f * (layer + 1), 1f);
                    Vector2 position = new Vector2(rect.xMin + u * rect.width, rect.yMin + v * rect.height);
                    if ((position - center).sqrMagnitude < protectedDistance) continue;
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * 24f);
                    float shimmer = .82f + .18f * Mathf.Sin(clock * (.3f + seed * .3f) + star * 2.4f);
                    float strength = alpha * edge * shimmer * (.5f + layer * .22f + seed * .3f);
                    float size = .65f + layer * .4f + seed * .5f;
                    Color tint = Color.Lerp(show.Primary, StarWhite, .6f + seed * .4f);
                    Disc(mesh, position, size, Alpha(tint, strength), 8);
                    if (layer == 2 && star % 5 == 0)
                        Glint(mesh, position, size * 3.2f, Alpha(tint, strength * .75f));
                }
            }
        }

        private static void DrawMoon(VertexHelper mesh, Rect rect, ShowFrame show, float clock, float level)
        {
            float alpha = level * show.Nebula;
            if (alpha <= .001f) return;
            float radius = Mathf.Min(rect.width, rect.height) * .115f;
            Vector2 position = new Vector2(rect.xMin + rect.width * .82f,
                rect.yMin + rect.height * .77f + Mathf.Sin(clock * .045f) * radius * .08f);
            SoftEllipse(mesh, position, Vector2.one * radius * 1.7f, 0f, Alpha(show.Secondary, alpha * .25f));
            Disc(mesh, position, radius, Alpha(new Color(.025f, .031f, .046f), Mathf.Clamp01(alpha * 4f)), 96);

            // A thin illuminated limb makes a distant crescent, away from the playable orbit.
            const int segments = 64;
            int start = mesh.currentVertCount;
            for (int point = 0; point <= segments; point++)
            {
                float t = point / (float)segments;
                float angle = Mathf.Lerp(-112f, 68f, t);
                float light = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), .8f);
                mesh.AddVert(Polar(position, radius * (1f - light * .2f), angle),
                    Alpha(show.Primary, alpha * .3f * light), Vector2.zero);
                mesh.AddVert(Polar(position, radius, angle),
                    Alpha(show.Secondary, alpha * .95f * light), Vector2.zero);
                mesh.AddVert(Polar(position, radius * 1.025f, angle),
                    Alpha(show.Secondary, 0f), Vector2.zero);
                if (point > 0) JoinStrip(mesh, start + (point - 1) * 3, 3);
            }
        }

        private static void DrawAurora(VertexHelper mesh, Rect rect, ShowFrame show, float clock, float level)
        {
            float alpha = level * show.Aurora;
            if (alpha <= .001f) return;
            const int segments = 96;
            const int rows = 5;
            for (int band = 0; band < 3; band++)
            {
                int start = mesh.currentVertCount;
                for (int point = 0; point <= segments; point++)
                {
                    float u = point / (float)segments;
                    float phase = u * Mathf.PI * 2f + band * 1.7f;
                    float y = rect.yMin + rect.height * (.16f + band * .27f + (u - .5f) * .18f
                        + .075f * Mathf.Sin(phase + clock * .09f)
                        + .025f * Mathf.Sin(phase * 2.3f - clock * .06f));
                    float width = rect.height * (.045f + show.Energy * .07f)
                        * (.8f + .2f * Mathf.Sin(phase * .7f + clock * .04f));
                    float fade = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), .5f);
                    Color tint = Color.Lerp(show.Primary, show.Secondary,
                        .5f + .5f * Mathf.Sin(phase * .45f + band));
                    for (int row = 0; row < rows; row++)
                    {
                        float offset = row * .5f - 1f;
                        float profile = row == 2 ? .52f : row == 1 || row == 3 ? .17f : 0f;
                        mesh.AddVert(new Vector2(rect.xMin + u * rect.width, y + width * offset),
                            Alpha(tint, alpha * fade * profile), Vector2.zero);
                    }
                    if (point > 0) JoinStrip(mesh, start + (point - 1) * rows, rows);
                }
            }
        }

        public static void DrawHit(VertexHelper mesh, Vector2 center, float radius, float angle, float phase, Color tint)
        {
            float fade = (1f - phase) * (1f - phase);
            Vector2 position = Polar(center, radius + 85f, angle);
            position.y += phase * 14f;
            SoftEllipse(mesh, position, Vector2.one * (13f + phase * 8f), 0f, Alpha(tint, tint.a * fade * .28f));
            Glint(mesh, position, 3f + (1f - phase) * 4f, Alpha(tint, tint.a * fade));
        }

        private static void Glint(VertexHelper mesh, Vector2 center, float radius, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int point = 0; point < 8; point++)
            {
                bool tip = point % 2 == 0;
                mesh.AddVert(Polar(center, tip ? radius : radius * .12f, point * 45f),
                    Alpha(tint, tip ? 0f : tint.a * .7f), Vector2.zero);
            }
            for (int point = 0; point < 8; point++)
                mesh.AddTriangle(start, start + 1 + point, start + 1 + (point + 1) % 8);
        }

        private static void SoftEllipse(VertexHelper mesh, Vector2 center, Vector2 extent, float rotation, Color tint)
        {
            const int segments = 48;
            const int rings = 4;
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            float cosine = Mathf.Cos(rotation);
            float sine = Mathf.Sin(rotation);
            for (int ring = 1; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                Color color = Alpha(tint, tint.a * (1f - Mathf.SmoothStep(0f, 1f, t)));
                int current = mesh.currentVertCount;
                for (int point = 0; point <= segments; point++)
                {
                    float angle = point * Mathf.PI * 2f / segments;
                    float x = Mathf.Cos(angle) * extent.x * t;
                    float y = Mathf.Sin(angle) * extent.y * t;
                    mesh.AddVert(center + new Vector2(x * cosine - y * sine, x * sine + y * cosine), color, Vector2.zero);
                    if (point == 0) continue;
                    if (ring == 1) mesh.AddTriangle(start, current + point - 1, current + point);
                    else
                    {
                        int previous = current - segments - 1;
                        mesh.AddTriangle(previous + point - 1, current + point - 1, current + point);
                        mesh.AddTriangle(previous + point - 1, current + point, previous + point);
                    }
                }
            }
        }

        private static void JoinStrip(VertexHelper mesh, int from, int rows)
        {
            for (int row = 0; row < rows - 1; row++)
            {
                int index = from + row;
                mesh.AddTriangle(index, index + 1, index + rows + 1);
                mesh.AddTriangle(index, index + rows + 1, index + rows);
            }
        }
    }
}
