using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // Draws stage symbols independently of a system's restoration and ambient scenery.
    internal static class SelectionStarArt
    {
        public static void Draw(VertexHelper mesh, Vector2 center, float radius, bool main, StageBackdropStyle style, Color tone,
            bool selected = false)
        {
            Color light = selected ? Color.Lerp(SelectionSpaceArt.SelectionOrange, SelectionSpaceArt.Starlight, .2f) : SelectionSpaceArt.Starlight;
            if (selected) tone = SelectionSpaceArt.SelectionOrange;
            SelectionSpaceArt.Glow(mesh, center, Vector2.one * radius * (main ? 4f : 2.5f), tone, main ? .2f : .13f);
            SelectionSpaceArt.Glow(mesh, center, Vector2.one * radius * 1.4f, light, .2f);
            if (main && style == StageBackdropStyle.PrismCity)
            {
                Disc(mesh, center, radius * .64f, light, 4);
                Ring(mesh, center, radius, .28f, Alpha(tone, .38f), 64);
                return;
            }
            Disc(mesh, center, radius * .56f, light, 40);
            Ring(mesh, center, radius * .76f, main ? .42f : .28f, Alpha(tone, .26f), 64);
            if (!main) return;
            if (style == StageBackdropStyle.DawnNebula)
            {
                for (int index = 0; index < 8; index++)
                {
                    float angle = index * 45f;
                    Line(mesh, Polar(center, radius * .94f, angle), Polar(center, radius * 1.16f, angle), .32f, Alpha(tone, .5f));
                }
            }
            else if (style == StageBackdropStyle.LunarCurrent)
            {
                Arc(mesh, center + Vector2.right * radius * .35f, radius * 1.06f, .65f, -70f, 85f,
                    Alpha(tone, .7f), 48);
            }
            else if (style == StageBackdropStyle.PulsarRift)
            {
                for (int index = 0; index < 4; index++)
                {
                    float angle = index * 90f + 18f;
                    Arc(mesh, center, radius * 1.08f, .65f, angle, angle + 34f, Alpha(tone, .65f), 16);
                    Line(mesh, Polar(center, radius * 1.08f, angle + 34f),
                        Polar(center, radius * 1.3f, angle + 34f), .4f, Alpha(tone, .5f));
                }
            }
            else if (style == StageBackdropStyle.GravityDrive)
            {
                Arc(mesh, center, radius, .5f, 18f, 152f, Alpha(tone, .65f), 48);
                Arc(mesh, center, radius, .5f, 198f, 332f, Alpha(tone, .65f), 48);
                Line(mesh, center - new Vector2(radius * 1.35f, radius * .22f),
                    center + new Vector2(radius * 1.35f, radius * .22f), .35f, Alpha(tone, .6f));
            }
            else
            {
                for (int index = 0; index < 4; index++)
                {
                    float angle = index * 90f + 22f;
                    Line(mesh, Polar(center, radius * .88f, angle), Polar(center, radius * 1.3f, angle),
                        .5f, Alpha(tone, .7f));
                }
            }
        }
    }
}
