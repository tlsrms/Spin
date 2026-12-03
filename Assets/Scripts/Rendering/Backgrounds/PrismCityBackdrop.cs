using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // Stateless, allocation-free Prism City geometry. The owner draws the note/HUD shield last.
    internal static class PrismCityBackdrop
    {
        public static void Draw(VertexHelper mesh, Rect rect, Vector2 center, float safeRadius,
            ShowFrame show, float clock, float level, float pulse, float density, bool reduced)
        {
            Quad(mesh, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMin, rect.yMax),
                new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMin),
                Alpha(new Color(.045f, .065f, .13f), level * .8f));
            DrawAvenue(mesh, rect, center, safeRadius, show, clock, level);
            DrawSkyline(mesh, rect, show, clock, level, pulse, density);
            DrawPrisms(mesh, rect, center, safeRadius, show, clock, level, pulse, density);
            DrawConfetti(mesh, rect, show, clock, level, pulse, density, reduced);
        }

        private static void DrawAvenue(VertexHelper mesh, Rect rect, Vector2 center, float radius,
            ShowFrame show, float clock, float level)
        {
            float alpha = show.Skyline * level;
            if (alpha <= .001f) return;
            Vector2 vanishing = center + Vector2.down * radius * .3f;
            float bottom = rect.yMin;
            float extent = rect.width * .8f;
            for (int lane = -6; lane <= 6; lane++)
            {
                Vector2 end = new Vector2(center.x + lane * extent / 6f, bottom);
                Line(mesh, vanishing, end, 1.3f, Alpha(show.Primary, alpha * .24f));
            }
            // Squared depth spacing suggests travel along a tiled street, without rotating the view.
            for (int row = 0; row < 12; row++)
            {
                float depth = Mathf.Repeat(row / 12f + clock * .065f, 1f);
                float perspective = depth * depth;
                float y = Mathf.Lerp(vanishing.y, bottom, perspective);
                Line(mesh, new Vector2(center.x - extent * perspective, y),
                    new Vector2(center.x + extent * perspective, y), 1f + depth,
                    Alpha(show.Secondary, alpha * depth * .35f));
            }
        }

        private static void DrawSkyline(VertexHelper mesh, Rect rect, ShowFrame show,
            float clock, float level, float pulse, float density)
        {
            float alpha = show.Skyline * level;
            if (alpha <= .001f) return;
            int count = Mathf.RoundToInt(Mathf.Lerp(12, 24, density));
            float stride = rect.width / count;
            for (int layer = 0; layer < 2; layer++)
            {
                float travel = clock * (layer == 0 ? 4f : 9f);
                for (int building = 0; building <= count; building++)
                {
                    float seed = Mathf.Repeat(building * .618034f + layer * .31f, 1f);
                    float x = rect.xMin + Mathf.Repeat(building * stride - travel, rect.width + stride) - stride;
                    float width = stride * (.55f + seed * .3f);
                    float bottom = rect.yMin + rect.height * (layer == 0 ? .25f : .11f);
                    float height = rect.height * (.07f + seed * .22f) * (layer == 0 ? .7f : 1f);
                    float top = bottom + height;
                    Color tint = layer == 0 ? show.Secondary : show.Primary;
                    FillRect(mesh, x, bottom, width, height, Alpha(tint, alpha * (layer == 0 ? .08f : .12f)));
                    Line(mesh, new Vector2(x, bottom), new Vector2(x, top), 1.3f, Alpha(tint, alpha * .45f));
                    Line(mesh, new Vector2(x, top), new Vector2(x + width, top), 1.6f, Alpha(tint, alpha * .6f));
                    Line(mesh, new Vector2(x + width, top), new Vector2(x + width, bottom), 1f, Alpha(tint, alpha * .24f));
                    if (layer == 0) continue;
                    for (int floor = 0; floor < 6; floor++)
                    {
                        float y = bottom + height * (.15f + floor * .125f);
                        float glow = .16f + pulse * (floor % 2 == building % 2 ? .55f : .15f);
                        FillRect(mesh, x + width * .2f, y, width * .55f, 2.5f,
                            Alpha(floor % 2 == 0 ? tint : show.Secondary, alpha * glow));
                    }
                }
            }
        }

        private static void DrawPrisms(VertexHelper mesh, Rect rect, Vector2 center, float radius,
            ShowFrame show, float clock, float level, float pulse, float density)
        {
            float alpha = show.Prisms * level;
            if (alpha <= .001f) return;
            int count = Mathf.RoundToInt(Mathf.Lerp(2, 5, density));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int index = 0; index < count; index++)
                {
                    float seed = Mathf.Repeat(index * .618034f, 1f);
                    float outside = radius + 70f + seed * Mathf.Max(30f, rect.width * .48f - radius - 70f);
                    Vector2 position = center + new Vector2(side * outside,
                        rect.height * (.32f - index * .13f) + Mathf.Sin(clock * .4f + index) * 14f);
                    float size = (30f + seed * 55f) * (1f + pulse * .06f);
                    float angle = side * (15f + Mathf.Sin(clock * .22f + index) * 14f);
                    Facet(mesh, position, size, size * (1.4f + seed), angle,
                        Alpha(show.Primary, alpha * .22f), Alpha(show.Secondary, alpha * .14f), alpha);
                }

                // Long straight light panes lend the upper corners a prismatic silhouette.
                Vector2 from = center + new Vector2(side * rect.width * .58f, rect.height * .4f);
                Vector2 to = center + new Vector2(side * (radius + 35f), rect.height * .08f);
                Vector2 normal = new Vector2(-(to - from).y, (to - from).x).normalized;
                Quad(mesh, from - normal * 20f, from + normal * 20f, to + normal * 4f, to - normal * 4f,
                    Alpha(show.Secondary, alpha * .07f));
                Line(mesh, from, to, 1.5f, Alpha(show.Primary, alpha * .35f));
            }
        }

        private static void DrawConfetti(VertexHelper mesh, Rect rect, ShowFrame show,
            float clock, float level, float pulse, float density, bool reduced)
        {
            float alpha = show.Confetti * level;
            if (alpha <= .001f) return;
            int count = Mathf.RoundToInt(Mathf.Lerp(10, reduced ? 24 : 70, density));
            for (int index = 0; index < count; index++)
            {
                float seed = Mathf.Repeat(index * .618034f, 1f);
                float fall = Mathf.Repeat(index * .381966f + clock * (.018f + seed * .018f), 1f);
                float x = Mathf.Lerp(rect.xMin, rect.xMax, seed) + Mathf.Sin(clock * .6f + index) * 18f;
                float y = Mathf.Lerp(rect.yMax + 15f, rect.yMin - 15f, fall);
                float fade = Mathf.Sin(fall * Mathf.PI);
                float angle = index * 47f + clock * (index % 2 == 0 ? 19f : -23f);
                Vector2 axis = Polar(Vector2.zero, 1f, angle);
                Vector2 cross = new Vector2(-axis.y, axis.x);
                float halfLength = 3f + seed * 5f;
                float halfWidth = 1.5f + Mathf.Abs(Mathf.Sin(clock + index)) * 2f;
                Vector2 position = new Vector2(x, y);
                Color tint = Color.Lerp(show.Primary, show.Secondary, seed);
                Quad(mesh, position - axis * halfLength - cross * halfWidth,
                    position - axis * halfLength + cross * halfWidth,
                    position + axis * halfLength + cross * halfWidth,
                    position + axis * halfLength - cross * halfWidth,
                    Alpha(tint, alpha * fade * (.38f + pulse * .18f)));
            }
        }

        public static void DrawHit(VertexHelper mesh, Vector2 center, float radius, float angle,
            float phase, Color primary, Color secondary)
        {
            for (int shard = -1; shard <= 1; shard++)
            {
                float direction = angle + shard * (8f + phase * 18f);
                Vector2 position = Polar(center, radius + 25f + phase * (75f + (shard == 0 ? 30f : 0f)), direction);
                float size = (1f - phase) * 9f + 2f;
                float alpha = primary.a * (1f - phase);
                Facet(mesh, position, size, size * 1.7f, direction - 90f,
                    Alpha(primary, alpha), Alpha(secondary, alpha * .5f), alpha);
            }
        }

        private static void Facet(VertexHelper mesh, Vector2 center, float width, float height,
            float angle, Color primary, Color secondary, float edgeAlpha)
        {
            Vector2 up = Polar(Vector2.zero, height, angle + 90f);
            Vector2 right = Polar(Vector2.zero, width, angle);
            Triangle(mesh, center + up, center + right, center - up, primary);
            Triangle(mesh, center - up, center - right, center + up, secondary);
            Color edge = Alpha(primary, edgeAlpha * .6f);
            Line(mesh, center + up, center + right, 1.3f, edge);
            Line(mesh, center + right, center - up, 1.3f, edge);
            Line(mesh, center - up, center - right, 1.3f, Alpha(secondary, edgeAlpha * .4f));
            Line(mesh, center - right, center + up, 1.3f, Alpha(secondary, edgeAlpha * .4f));
            Line(mesh, center + up, center - up, 1f, Alpha(primary, edgeAlpha * .25f));
        }

        private static void FillRect(VertexHelper mesh, float x, float y, float width, float height, Color tint) =>
            Quad(mesh, new Vector2(x, y), new Vector2(x, y + height),
                new Vector2(x + width, y + height), new Vector2(x + width, y), tint);

        private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
