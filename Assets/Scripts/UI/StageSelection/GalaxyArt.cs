using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // Shared geometry keeps a chapter recognisable from the supercluster down to its levels.
    internal static class GalaxyArt
    {
        public const float FocusRadius = 272f;
        public static float ViewScale(Rect bounds) => Mathf.Min(bounds.width / 1440f, bounds.height / 900f);
        public static Vector2 ChapterFocus(Rect bounds) => bounds.center + Vector2.up * bounds.height * .055f;
        public static Vector2 EntryCenter(Rect bounds, Vector2 destination, float progress)
            => Vector2.Lerp(ChapterFocus(bounds), destination, progress);
        public static float EntryRadius(Rect bounds, float destination, float progress)
            => Mathf.Lerp(FocusRadius * ViewScale(bounds), destination, progress);

        public static void Draw(VertexHelper mesh, Vector2 center, float radius, SpinChapter chapter,
            float clock, float opacity = 1f, float softness = 0f)
        {
            if (chapter == null || opacity <= .001f) return;
            Color cool = chapter.Primary, warm = chapter.Secondary;
            int number = chapter.Number;
            float tilt = number == 2 ? 24f : number == 3 ? -32f : -14f;
            float radians = tilt * Mathf.Deg2Rad;
            Vector2 axis = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            Vector2 normal = new Vector2(-axis.y, axis.x);
            StageBackdropStyle cloud = number switch
            {
                2 => StageBackdropStyle.LunarCurrent,
                3 => StageBackdropStyle.GravityDrive,
                _ => StageBackdropStyle.Orbit
            };
            SelectionSpaceArt.Glow(mesh, center, new Vector2(radius * 1.5f, radius), cool, opacity * .16f);
            float cloudHeight = number == 2 ? .58f : .85f;
            SelectionSpaceArt.Nebula(mesh, center, new Vector2(radius * 1.2f, radius * cloudHeight),
                cool, warm, opacity * Mathf.Lerp(.8f, .28f, softness), tilt,
                new Vector2(0f, clock * .002f), cloud);
            float rotation = clock * .45f;
            for (int index = 0; index < 360; index++)
            {
                int seed = index + number * 619;
                float fraction = Mathf.Sqrt(SelectionSpaceArt.Hash(seed + 1));
                float variation = SelectionSpaceArt.Hash(seed + 13);
                Vector2 local = DustPoint(number, index, fraction, variation, rotation);
                Vector2 point = center + (axis * local.x + normal * local.y) * radius;
                float weight = SelectionSpaceArt.Hash(seed + 73);
                Color tint = Color.Lerp(warm, cool, fraction);
                float size = radius * (.0012f + weight * .002f);
                DrawDust(mesh, point, Mathf.Max(.25f, size), tint, opacity * (.15f + weight * .46f), softness);
                if (index % 27 == 0)
                    SelectionSpaceArt.Glow(mesh, point, Vector2.one * radius * .065f,
                        tint, opacity * Mathf.Lerp(.22f, .14f, softness));
            }

            if (number == 2)
            {
                Vector2 separation = axis * (radius * .38f);
                DrawCore(mesh, center - separation, radius * .8f, warm, opacity, softness);
                DrawCore(mesh, center + separation, radius * .63f, cool, opacity, softness);
            }
            else if (number != 3) DrawCore(mesh, center, radius, warm, opacity, softness);
        }

        private static Vector2 DustPoint(int chapter, int index, float fraction, float variation, float rotation)
        {
            if (chapter == 2)
            {
                // The outer dust is pulled away from each core into opposing tidal tails.
                float side = index % 2 == 0 ? -1f : 1f;
                float reach = fraction * fraction;
                Vector2 cloud = Polar(Vector2.zero, .31f * reach, variation * 360f + rotation * side);
                return new Vector2(cloud.x + side * (.32f + reach * .36f), cloud.y * .48f + side * reach * .15f);
            }
            if (chapter == 3)
            {
                float angle = variation * 360f - rotation * .65f;
                float ridge = .76f + .08f * Mathf.Sin(angle * Mathf.Deg2Rad * 3f);
                Vector2 ring = Polar(Vector2.zero, ridge + (fraction - .7f) * .22f, angle);
                return new Vector2(ring.x, ring.y * .73f);
            }
            float armAngle = index % 2 * 180f + fraction * 245f + (variation - .5f) * 24f + rotation;
            Vector2 arm = Polar(Vector2.zero, fraction, armAngle);
            return new Vector2(arm.x, arm.y * .78f);
        }

        private static void DrawCore(VertexHelper mesh, Vector2 center, float radius, Color tint, float opacity, float softness)
        {
            SelectionSpaceArt.Glow(mesh, center, new Vector2(radius * .33f, radius * .22f), tint, opacity * .7f);
            SelectionSpaceArt.Glow(mesh, center, Vector2.one * radius * Mathf.Lerp(.1f, .19f, softness),
                SelectionSpaceArt.Starlight, opacity * Mathf.Lerp(.8f, .32f, softness));
        }

        public static void DrawBlackHole(VertexHelper mesh, Vector2 center, float radius, float clock,
            float opacity, float softness)
        {
            if (opacity <= .001f) return;
            Debug.Assert(radius > 0f && !float.IsNaN(radius) && !float.IsInfinity(radius),
                "SPIN: Black-hole dust requires a finite positive projection radius.");
            Color cool = new Color(.38f, .49f, .68f), warm = new Color(.9f, .72f, .5f);
            SelectionSpaceArt.Glow(mesh, center, new Vector2(radius * 1.5f, radius), cool, opacity * .13f);
            SelectionSpaceArt.Nebula(mesh, center, new Vector2(radius * 1.2f, radius * .8f),
                cool, warm, opacity * Mathf.Lerp(.65f, .23f, softness), -18f,
                new Vector2(0f, clock * .002f), StageBackdropStyle.GravityDrive);
            // The same dust scale and cloud shader as the galaxies keep this part of their space.
            for (int index = 0; index < 300; index++)
            {
                int seed = index + 4381;
                float fraction = Mathf.Sqrt(SelectionSpaceArt.Hash(seed + 1));
                float distance = radius * (.28f + fraction * .7f);
                float scatter = (SelectionSpaceArt.Hash(seed + 13) - .5f) * 28f;
                float angle = index % 2 * 180f + fraction * 280f + scatter - clock * .65f;
                Vector2 local = Polar(Vector2.zero, distance, angle);
                local.y *= .48f;
                Vector2 point = center + new Vector2(local.x * .95f + local.y * .31f, -local.x * .31f + local.y * .95f);
                float weight = SelectionSpaceArt.Hash(seed + 73);
                Color tint = Color.Lerp(warm, cool, fraction);
                DrawDust(mesh, point, Mathf.Max(.25f, radius * (.0012f + weight * .002f)),
                    tint, opacity * (.16f + weight * .42f), softness);
                if (index % 27 == 0)
                    SelectionSpaceArt.Glow(mesh, point, Vector2.one * radius * .06f, tint, opacity * .18f);
            }
            Color shadow = Alpha(SelectionSpaceArt.BackgroundColor, opacity * .96f);
            Glow(mesh, center, radius * .34f, shadow);
            Disc(mesh, center, radius * .2f, shadow, 64);
            float rimWidth = Mathf.Max(.3f, radius * Mathf.Lerp(.006f, .011f, softness));
            Ring(mesh, center, radius * .205f, rimWidth, Alpha(warm, opacity * Mathf.Lerp(.38f, .07f, softness)), 96);
        }

        private static void DrawDust(VertexHelper mesh, Vector2 point, float radius, Color tint, float opacity, float softness)
        {
            if (softness < .999f)
                Disc(mesh, point, radius, Alpha(tint, opacity * (1f - softness)), 6);
            if (softness > .001f)
                SelectionSpaceArt.Glow(mesh, point, Vector2.one * (radius + 3.2f), tint, opacity * softness * .28f);
        }
    }
}
