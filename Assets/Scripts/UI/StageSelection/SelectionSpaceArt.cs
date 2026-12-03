using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    internal static class SelectionSpaceArt
    {
        public static readonly Color BackgroundColor = new Color(.012f, .017f, .029f);
        public static readonly Color Starlight = new Color(.90f, .89f, .85f);
        public static readonly Color Muted = new Color(.53f, .58f, .66f);
        public static readonly Color Accent = new Color(.98f, .39f, .34f);
        public static readonly Color Gold = new Color(.95f, .73f, .38f);
        public static readonly Color SelectionOrange = new Color(1f, .52f, .18f);

        // Negative U selects the cockpit illustration in the atmosphere material.
        public static void Cockpit(VertexHelper mesh, Rect viewport, float opacity)
        {
            Color tint = Alpha(Color.white, opacity);
            int first = mesh.currentVertCount;
            mesh.AddVert(viewport.min, tint, new Vector2(-4f, 0f));
            mesh.AddVert(new Vector2(viewport.xMin, viewport.yMax), tint, new Vector2(-4f, 1f));
            mesh.AddVert(viewport.max, tint, new Vector2(-3f, 1f));
            mesh.AddVert(new Vector2(viewport.xMax, viewport.yMin), tint, new Vector2(-3f, 0f));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        // Unwrapped system travel keeps parallax continuous even across the first/last system.
        public static void Background(VertexHelper mesh, Rect bounds, float travel = 0f)
        {
            if (bounds.width <= 0f || bounds.height <= 0f) return;
            Nebula(mesh, bounds.center + new Vector2(-bounds.width * .16f, bounds.height * .12f),
                new Vector2(bounds.width * .78f, bounds.height * .67f),
                new Color(.24f, .34f, .58f), new Color(.43f, .24f, .45f), .52f, -16f,
                new Vector2(0f, -travel * .11f));
            for (int index = 0; index < 380; index++)
            {
                Vector2 point = new Vector2(Mathf.Lerp(bounds.xMin, bounds.xMax, Hash(index * 3 + 1)),
                    Mathf.Lerp(bounds.yMin, bounds.yMax, Hash(index * 3 + 2)));
                float displacement = travel * bounds.height * (index % 29 == 0 ? .028f : .009f);
                point.y = bounds.yMin + Mathf.Repeat(point.y - bounds.yMin + displacement, bounds.height);
                float weight = Hash(index + 31);
                float size = index % 29 == 0 ? 1.25f : .3f + weight * .5f;
                Color tint = Color.Lerp(new Color(.64f, .76f, 1f), new Color(1f, .85f, .68f), Hash(index + 71));
                Disc(mesh, point, size, Alpha(tint, .2f + weight * .5f), 8);
                if (index % 29 == 0) Glow(mesh, point, Vector2.one * 7f, tint, .16f);
                if (index % 83 != 0) continue;
                Line(mesh, point - Vector2.right * 3.4f, point + Vector2.right * 3.4f, .4f, Alpha(tint, .35f));
                Line(mesh, point - Vector2.up * 3.4f, point + Vector2.up * 3.4f, .4f, Alpha(tint, .35f));
            }
        }

        public static void Nebula(VertexHelper mesh, Vector2 center, Vector2 radius, Color primary, Color secondary,
            float opacity, float angle = 0f, Vector2 noiseOffset = default,
            StageBackdropStyle style = StageBackdropStyle.DawnNebula)
        {
            float radians = angle * Mathf.Deg2Rad;
            Vector2 horizontal = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius.x;
            Vector2 vertical = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)) * radius.y;
            int start = mesh.currentVertCount;
            int shape = style == StageBackdropStyle.LunarCurrent ? 1 : style == StageBackdropStyle.Orbit ? 2
                : style == StageBackdropStyle.PrismCity ? 3 : style == StageBackdropStyle.GravityDrive ? 4
                : style == StageBackdropStyle.PulsarRift ? 5 : 0;
            float uvCenter = 6f + shape * 4f;
            // Disjoint UV ranges choose wisps, tidal gas, spiral arms, facets or an accretion vortex.
            mesh.AddVert(center - horizontal - vertical, Alpha(primary, opacity), new Vector4(uvCenter - 1f, -1f, noiseOffset.x, noiseOffset.y));
            mesh.AddVert(center - horizontal + vertical, Alpha(primary, opacity), new Vector4(uvCenter - 1f, 1f, noiseOffset.x, noiseOffset.y));
            mesh.AddVert(center + horizontal + vertical, Alpha(secondary, opacity), new Vector4(uvCenter + 1f, 1f, noiseOffset.x, noiseOffset.y));
            mesh.AddVert(center + horizontal - vertical, Alpha(secondary, opacity), new Vector4(uvCenter + 1f, -1f, noiseOffset.x, noiseOffset.y));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        public static void Glow(VertexHelper mesh, Vector2 center, Vector2 radius, Color tint, float opacity)
        {
            // The authored UI material evaluates the falloff per pixel. Encoding a glow
            // in UVs keeps it smooth without concentric vertex-color bands.
            int start = mesh.currentVertCount;
            Color color = Alpha(tint, opacity);
            mesh.AddVert(center + new Vector2(-radius.x, -radius.y), color, new Vector2(1f, -1f));
            mesh.AddVert(center + new Vector2(-radius.x, radius.y), color, new Vector2(1f, 1f));
            mesh.AddVert(center + new Vector2(radius.x, radius.y), color, new Vector2(3f, 1f));
            mesh.AddVert(center + new Vector2(radius.x, -radius.y), color, new Vector2(3f, -1f));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        public static void Beam(VertexHelper mesh, Vector2 center, Vector2 extent, float width, Color tint, float opacity)
        {
            Vector2 normal = new Vector2(-extent.y, extent.x).normalized * width;
            int start = mesh.currentVertCount;
            mesh.AddVert(center - extent, Alpha(tint, 0f), Vector2.zero);
            mesh.AddVert(center - normal, Alpha(tint, opacity), Vector2.zero);
            mesh.AddVert(center + extent, Alpha(tint, 0f), Vector2.zero);
            mesh.AddVert(center + normal, Alpha(tint, opacity), Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 3);
            mesh.AddTriangle(start + 1, start + 2, start + 3);
        }

        public static void SelectionOrbits(VertexHelper mesh, Vector2 center, float radius, float clock,
            float opacity, bool foreground)
        {
            if (radius <= 0f || opacity <= .001f) return;
            for (int orbit = 0; orbit < 2; orbit++)
            {
                float direction = orbit == 0 ? 1f : -1f;
                float phase = Mathf.Repeat(clock * (orbit == 0 ? .82f : -.67f) + orbit * Mathf.PI, Mathf.PI * 2f);
                float tilt = ((orbit == 0 ? 28f : -42f) + clock * direction * 9f) * Mathf.Deg2Rad;
                float flatten = .62f + Mathf.Sin(clock * .55f + orbit * 2f) * .08f;
                float distance = radius * (orbit == 0 ? 1f : 1.13f)
                    * (1f + Mathf.Sin(clock * 1.3f + orbit * Mathf.PI) * .018f);
                Vector2 horizontal = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
                Vector2 vertical = new Vector2(-horizontal.y, horizontal.x) * flatten;
                Color tint = orbit == 0 ? SelectionOrange : new Color(.44f, .74f, 1f);
                float stroke = Mathf.Clamp(radius * .007f, .5f, 1.6f);
                const int segments = 64;
                int start = mesh.currentVertCount;
                float from = foreground ? 0f : Mathf.PI;
                for (int index = 0; index <= segments; index++)
                {
                    float angle = from + index * Mathf.PI / segments;
                    Vector2 point = center + (horizontal * Mathf.Cos(angle) + vertical * Mathf.Sin(angle)) * distance;
                    Vector2 tangent = vertical * Mathf.Cos(angle) - horizontal * Mathf.Sin(angle);
                    Vector2 normal = new Vector2(-tangent.y, tangent.x).normalized;
                    float behind = Mathf.Repeat((phase - angle) * direction, Mathf.PI * 2f);
                    float trail = Mathf.Pow(1f - Mathf.Clamp01(behind / .85f), 2f);
                    float halfWidth = stroke * (.5f + trail * .4f);
                    float feather = Mathf.Max(.25f, stroke * .6f);
                    float alpha = opacity * (foreground ? .5f + trail * .45f : .16f + trail * .3f);
                    mesh.AddVert(point - normal * (halfWidth + feather), Alpha(tint, 0f), Vector2.zero);
                    mesh.AddVert(point - normal * halfWidth, Alpha(tint, alpha), Vector2.zero);
                    mesh.AddVert(point + normal * halfWidth, Alpha(tint, alpha), Vector2.zero);
                    mesh.AddVert(point + normal * (halfWidth + feather), Alpha(tint, 0f), Vector2.zero);
                    if (index == 0) continue;
                    int previous = start + (index - 1) * 4;
                    for (int strip = 0; strip < 3; strip++)
                    {
                        mesh.AddTriangle(previous + strip, previous + strip + 1, previous + strip + 5);
                        mesh.AddTriangle(previous + strip, previous + strip + 5, previous + strip + 4);
                    }
                }

                // Each star is drawn in exactly one depth pass, on the same ellipse as its trail.
                if ((Mathf.Sin(phase) >= 0f) != foreground) continue;
                Vector2 star = center + (horizontal * Mathf.Cos(phase) + vertical * Mathf.Sin(phase)) * distance;
                float size = Mathf.Clamp(radius * .035f, 1.05f, 4.8f);
                float brightness = opacity * (foreground ? 1f : .55f);
                Glow(mesh, star, Vector2.one * size * 7f, tint, brightness * .75f);
                Beam(mesh, star, Vector2.right * size * 2.5f, size * .26f, Starlight, brightness);
                Beam(mesh, star, Vector2.up * size * 2f, size * .2f, Starlight, brightness);
                Disc(mesh, star, size * .34f, Alpha(Starlight, brightness), 12);
            }
        }

        public static float Hash(int seed)
        {
            float value = Mathf.Sin(seed * 127.1f + 311.7f) * 43758.5453f;
            return value - Mathf.Floor(value);
        }
    }
}
