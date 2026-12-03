using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // Luminous two-dimensional stars; no sphere shading or surface lighting.
    internal static class SelectionSystemArt
    {
        public static (Color Primary, Color Secondary)? ChapterTwoPalette(int level) => level switch
        {
            1 => (new Color(.12f, .34f, 1f), new Color(.39f, .73f, 1f)),
            2 => (new Color(.12f, .82f, .46f), new Color(.66f, 1f, .62f)),
            3 => (new Color(1f, .42f, .11f), new Color(1f, .74f, .34f)),
            4 => (new Color(.72f, .28f, 1f), new Color(1f, .39f, .77f)),
            _ => null
        };

        public static void Ambient(VertexHelper mesh, Matrix4x4 plane, float radius, StageBackdropStyle style,
            ShowFrame show, float clock, float strength, float completion = 1f, float completionCloud = 0f,
            int chapterTwoLevel = 0)
        {
            if (strength <= .001f) return;
            float progress = Mathf.Clamp01(completion);
            var palette = ChapterTwoPalette(chapterTwoLevel);
            // Gas is the finale reward. Earlier clears restore only the system's structural motifs.
            Gas(mesh, plane, radius, style, palette?.Primary ?? show.Primary, palette?.Secondary ?? show.Secondary,
                strength * Mathf.Clamp01(completionCloud), 1f);
            float visibleStructure = Mathf.Lerp(.26f, 1f, progress);
            float structureStrength = strength * Mathf.Lerp(.48f, 1f, Layer(progress, .08f));
            if (palette is { } colors)
                ChapterTwoMotif(mesh, plane, radius, chapterTwoLevel, colors.Primary, colors.Secondary, clock,
                    strength * Mathf.Lerp(.72f, 1f, progress));
            else switch (style)
            {
                case StageBackdropStyle.DawnNebula:
                    Dawn(mesh, plane, radius, show, clock, structureStrength, visibleStructure);
                    break;
                case StageBackdropStyle.LunarCurrent:
                    Current(mesh, plane, radius, .48f, show.Primary, structureStrength * .4f, clock * .08f);
                    Current(mesh, plane, radius, -.5f, show.Secondary, strength * .3f * Layer(progress, .42f), clock * .07f + 2f);
                    Crescent(mesh, Project(plane, new Vector2(-radius * .42f, radius * .94f)), 32f, show.Primary,
                        strength * Mathf.Lerp(.38f, 1f, Layer(progress, .25f)));
                    Crescent(mesh, Project(plane, new Vector2(radius * .78f, -radius * .82f)), 12f, show.Secondary,
                        strength * .7f * Layer(progress, .65f));
                    break;
                case StageBackdropStyle.PrismCity:
                    Prism(mesh, plane, radius, show, clock, structureStrength, visibleStructure);
                    break;
                case StageBackdropStyle.PulsarRift:
                    Rift(mesh, plane, radius, show, clock, structureStrength, visibleStructure);
                    break;
                case StageBackdropStyle.GravityDrive:
                    Gravity(mesh, plane, radius, show, clock, structureStrength, visibleStructure);
                    break;
                default:
                    Signal(mesh, plane, radius, show, clock, structureStrength, visibleStructure);
                    break;
            }
            if (completionCloud > .001f)
                for (int index = 0; index < 12; index++)
                {
                    Vector2 location = Project(plane, Polar(Vector2.zero, radius * 1.03f, index * 30f + 12f));
                    Color tint = Alpha(SelectionSpaceArt.Gold, strength * completionCloud * (.3f + Mathf.Sin(clock * .6f + index) * .1f));
                    Line(mesh, location - Vector2.right * 1.4f, location + Vector2.right * 1.4f, .45f, tint);
                    Line(mesh, location - Vector2.up * 1.4f, location + Vector2.up * 1.4f, .45f, tint);
                }
        }

        private static Vector2 Project(Matrix4x4 plane, Vector2 point) => plane.MultiplyPoint3x4(point);
        private static float Layer(float progress, float start) => Mathf.InverseLerp(start, Mathf.Min(1f, start + .3f), progress);

        private static void ChapterTwoMotif(VertexHelper mesh, Matrix4x4 plane, float radius, int level,
            Color primary, Color secondary, float clock, float strength)
        {
            switch (level)
            {
                case 1:
                    SignalWaves(mesh, plane, radius, primary, secondary, clock, strength);
                    break;
                case 2:
                    Current(mesh, plane, radius, .08f, primary, strength * .62f, clock * .62f);
                    Current(mesh, plane, radius, -.08f, secondary, strength * .52f, clock * .62f + Mathf.PI);
                    break;
                case 3:
                    EmberTrails(mesh, plane, radius, primary, secondary, clock, strength);
                    break;
                case 4:
                    for (int index = 0; index < 8; index++)
                    {
                        float light = .5f + .5f * Mathf.Sin(clock * 2.2f - index * 1.4f);
                        float distance = radius * (index % 2 == 0 ? 1.02f : .8f);
                        Vector2 point = Project(plane, Polar(Vector2.zero, distance, clock * 8f + index * 45f));
                        Color tint = index % 2 == 0 ? primary : secondary;
                        float size = Mathf.Lerp(4f, 12f, light);
                        SelectionSpaceArt.Glow(mesh, point, Vector2.one * size * 3.8f, tint, strength * light * .42f);
                        Disc(mesh, point, size, Alpha(tint, strength * Mathf.Lerp(.18f, .72f, light)), 4);
                    }
                    break;
            }
        }

        private static void SignalWaves(VertexHelper mesh, Matrix4x4 plane, float radius, Color primary, Color secondary,
            float clock, float strength)
        {
            const int segments = 64;
            for (int wave = 0; wave < 3; wave++)
            {
                float phase = Mathf.Repeat(clock * .37f + wave / 3f, 1f);
                float distance = radius * Mathf.Lerp(.22f, 1.15f, phase);
                float angle = wave * 120f + clock * 13f;
                Color tint = Color.Lerp(secondary, primary, phase);
                float opacity = strength * Mathf.Sin(phase * Mathf.PI) * .65f;
                Vector2 previous = Project(plane, Polar(Vector2.zero, distance, angle));
                for (int step = 1; step <= segments; step++)
                {
                    float travel = step / (float)segments;
                    Vector2 point = Project(plane, Polar(Vector2.zero, distance, angle + travel * 265f));
                    Line(mesh, previous, point, 2.15f, Alpha(tint, opacity * Mathf.Sin(travel * Mathf.PI)));
                    previous = point;
                }
            }
        }

        private static void EmberTrails(VertexHelper mesh, Matrix4x4 plane, float radius, Color primary, Color secondary,
            float clock, float strength)
        {
            Vector2 center = Project(plane, Vector2.zero);
            SelectionSpaceArt.Glow(mesh, center, new Vector2(radius * .98f, radius * .62f), primary, strength * .45f);
            Vector2 rise = Project(plane, new Vector2(radius * .07f, radius * .12f)) - center;
            for (int index = 0; index < 22; index++)
            {
                float seed = SelectionSpaceArt.Hash(index + 24);
                float phase = Mathf.Repeat(clock * (.2f + seed * .2f) + index * .618f, 1f);
                float x = ((seed - .5f) * 1.95f + phase * .15f) * radius;
                float y = radius * Mathf.Lerp(-.83f, 1.04f, phase);
                Vector2 point = Project(plane, new Vector2(x, y));
                Color tint = Color.Lerp(secondary, primary, phase);
                float light = strength * Mathf.Sin(phase * Mathf.PI);
                SelectionSpaceArt.Beam(mesh, point, rise * (.45f + seed * .55f), 3.25f, tint, light * .72f);
                Disc(mesh, point, .8f + seed, Alpha(tint, light), 8);
            }
        }

        private static void Gas(VertexHelper mesh, Matrix4x4 plane, float radius, StageBackdropStyle style,
            Color primary, Color secondary, float strength, float progress)
        {
            if (strength <= .001f) return;
            primary = Color.Lerp(SelectionSpaceArt.Muted, primary, .15f + progress * .85f);
            secondary = Color.Lerp(SelectionSpaceArt.Muted, secondary, .15f + progress * .85f);
            float opacity = strength * (.035f + progress * .46f);
            float extent = .8f + progress * .2f;
            Vector2 center = Project(plane, Vector2.zero);
            switch (style)
            {
                case StageBackdropStyle.DawnNebula:
                    SelectionSpaceArt.Nebula(mesh, Project(plane, new Vector2(-radius * .48f, -radius * .2f)),
                        new Vector2(radius * 1.05f, radius * .62f) * extent, primary, secondary, opacity, 38f,
                        new Vector2(3.7f, -.8f));
                    if (progress > .4f)
                        SelectionSpaceArt.Nebula(mesh, Project(plane, new Vector2(radius * .52f, radius * .54f)),
                            new Vector2(radius * .66f, radius * .4f), secondary, primary, opacity * .7f * Layer(progress, .4f), -28f,
                            new Vector2(-5.4f, 2.3f));
                    break;
                case StageBackdropStyle.LunarCurrent:
                    SelectionSpaceArt.Nebula(mesh, Project(plane, new Vector2(0f, radius * .4f)),
                        new Vector2(radius * 1.4f, radius * .4f) * extent, primary, secondary, opacity, 18f,
                        new Vector2(2.4f, -5.3f), style);
                    if (progress > .5f)
                        SelectionSpaceArt.Nebula(mesh, Project(plane, new Vector2(-radius * .2f, -radius * .45f)),
                            new Vector2(radius, radius * .32f), secondary, primary, opacity * .7f * Layer(progress, .5f), 32f,
                            new Vector2(-1.2f, 4.7f), style);
                    break;
                case StageBackdropStyle.Orbit:
                    SelectionSpaceArt.Nebula(mesh, center, new Vector2(radius * 1.35f, radius * .78f) * extent,
                        primary, secondary, opacity * 1.2f, 22f, new Vector2(-2.1f, 3.4f), style);
                    break;
                case StageBackdropStyle.PrismCity:
                    int facets = 1 + Mathf.FloorToInt(progress * 2f);
                    for (int index = 0; index < facets; index++)
                    {
                        Vector2 offset = index == 0 ? new Vector2(-.42f, -.32f)
                            : index == 1 ? new Vector2(.55f, .43f) : new Vector2(-.65f, .65f);
                        SelectionSpaceArt.Nebula(mesh, Project(plane, offset * radius),
                            new Vector2(radius * .7f, radius * .55f) * extent, primary, secondary, opacity, index * 41f - 12f,
                            new Vector2(index * 6f + 1.2f, index * -3f + 2.7f), style);
                    }
                    break;
                case StageBackdropStyle.GravityDrive:
                    SelectionSpaceArt.Nebula(mesh, center, new Vector2(radius * 1.12f, radius * .68f) * extent,
                        primary, secondary, opacity * 1.3f, 22f, new Vector2(4.1f, -8f), style);
                    if (progress > .65f)
                        SelectionSpaceArt.Nebula(mesh, center, new Vector2(radius * 1.3f, radius * .22f),
                            secondary, primary, opacity * .5f * Layer(progress, .65f), 112f,
                            new Vector2(7.3f, 2.1f), StageBackdropStyle.LunarCurrent);
                    break;
                case StageBackdropStyle.PulsarRift:
                    SelectionSpaceArt.Nebula(mesh, center, new Vector2(radius * 1.35f, radius * .8f),
                        primary, secondary, opacity * 1.15f, 26f, new Vector2(5.1f, -3.8f), style);
                    break;
            }
        }

        private static void Rift(VertexHelper mesh, Matrix4x4 plane, float radius, ShowFrame show,
            float clock, float strength, float progress)
        {
            if (strength <= .001f) return;
            for (int shell = 0; shell < Mathf.CeilToInt(progress * 5f); shell++)
            {
                float distance = radius * (.48f + shell * .16f);
                for (int fragment = 0; fragment < 6; fragment++)
                {
                    float angle = fragment * 60f + shell * 9f + clock * (shell % 2 == 0 ? 1.3f : -1.3f);
                    Color tint = Color.Lerp(show.Primary, show.Secondary, shell / 4f);
                    Vector2 previous = Project(plane, Polar(Vector2.zero, distance, angle));
                    for (int step = 1; step <= 12; step++)
                    {
                        Vector2 current = Project(plane, Polar(Vector2.zero, distance, angle + step * 2f));
                        Line(mesh, previous, current, .65f, Alpha(tint, strength * .4f));
                        previous = current;
                    }
                    Line(mesh, previous, Project(plane, Polar(Vector2.zero, distance + 5f, angle + 24f)),
                        .5f, Alpha(tint, strength * .5f));
                }
            }
            if (progress > .4f)
            {
                Current(mesh, plane, radius, .64f, show.Secondary,
                    strength * .25f * Layer(progress, .4f), clock * .08f);
                Current(mesh, plane, radius, -.64f, show.Primary,
                    strength * .25f * Layer(progress, .6f), clock * .08f + Mathf.PI);
            }
        }

        private static void Current(VertexHelper mesh, Matrix4x4 plane, float radius, float offset, Color tint, float opacity, float phase)
        {
            if (opacity <= .001f) return;
            const int segments = 80;
            int start = mesh.currentVertCount;
            for (int index = 0; index <= segments; index++)
            {
                float u = index / (float)segments;
                float x = (u - .5f) * radius * 2.7f;
                float y = radius * (offset + Mathf.Sin(u * 5f + phase) * .16f + Mathf.Sin(u * 11f - phase) * .035f);
                float width = 5f + (Mathf.Sin(u * 8f + phase) * .5f + .5f) * 9f;
                float fade = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2f) * opacity;
                mesh.AddVert(Project(plane, new Vector2(x, y - width)), Alpha(tint, 0f), Vector2.zero);
                mesh.AddVert(Project(plane, new Vector2(x, y)), Alpha(tint, fade), Vector2.zero);
                mesh.AddVert(Project(plane, new Vector2(x, y + width)), Alpha(tint, 0f), Vector2.zero);
                if (index > 0) JoinRibbon(mesh, start + (index - 1) * 3);
            }
        }

        private static void JoinRibbon(VertexHelper mesh, int vertex)
        {
            for (int side = 0; side < 2; side++)
            {
                mesh.AddTriangle(vertex + side, vertex + side + 1, vertex + side + 4);
                mesh.AddTriangle(vertex + side, vertex + side + 4, vertex + side + 3);
            }
        }

        private static void Dawn(VertexHelper mesh, Matrix4x4 plane, float radius, ShowFrame show, float clock, float strength, float progress)
        {
            if (strength <= .001f) return;
            // A broad curtain has a luminous lower edge and fine vertical folds.
            int start = mesh.currentVertCount;
            for (int index = 0; index <= 80; index++)
            {
                float u = index / 80f;
                float x = (u - .5f) * radius * 2.5f;
                float y = radius * (.55f + Mathf.Sin(u * 6f + clock * .12f) * .2f);
                Color tint = Color.Lerp(show.Primary, show.Secondary, u);
                float opacity = Mathf.Sin(u * Mathf.PI) * strength * (.2f + show.Aurora * .2f);
                mesh.AddVert(Project(plane, new Vector2(x, y - 3f)), Alpha(tint, 0f), Vector2.zero);
                mesh.AddVert(Project(plane, new Vector2(x, y)), Alpha(tint, opacity), Vector2.zero);
                mesh.AddVert(Project(plane, new Vector2(x, y + 42f)), Alpha(tint, 0f), Vector2.zero);
                if (index > 0) JoinRibbon(mesh, start + (index - 1) * 3);
            }
            int folds = 3 + Mathf.RoundToInt(progress * 17f);
            for (int fold = 1; fold < folds; fold++)
            {
                float u = fold / (float)folds;
                float x = (u - .5f) * radius * 2.5f;
                float y = radius * (.55f + Mathf.Sin(u * 6f + clock * .12f) * .2f);
                Line(mesh, Project(plane, new Vector2(x, y)),
                    Project(plane, new Vector2(x + 3f, y + 30f + Mathf.Sin(u * 24f + clock * .1f) * 12f)),
                    .45f, Alpha(Color.Lerp(show.Primary, show.Secondary, u), Mathf.Sin(u * Mathf.PI) * strength * .1f));
            }
            Dust(mesh, plane, radius, show.Primary, clock, strength * .2f, Mathf.CeilToInt(progress * 12f));
            Current(mesh, plane, radius, -.62f, show.Secondary, strength * .24f * Layer(progress, .6f), clock * .06f);
        }

        private static void Signal(VertexHelper mesh, Matrix4x4 plane, float radius, ShowFrame show, float clock, float strength, float progress)
        {
            if (strength <= .001f) return;
            int segments = 24 + Mathf.RoundToInt(progress * 48f);
            int arms = progress > .55f ? 2 : 1;
            for (int arm = 0; arm < arms; arm++)
            {
                Vector2 previous = Vector2.zero;
                for (int index = 0; index <= segments; index++)
                {
                    float along = index / (float)segments;
                    Vector2 location = Project(plane, Polar(Vector2.zero, radius * (.18f + along * .95f),
                        arm * 180f + along * Mathf.Lerp(100f, 240f, progress) + clock * 2f));
                    if (index > 0) Line(mesh, previous, location, 1f,
                        Alpha(arm == 0 ? show.Primary : show.Secondary, Mathf.Sin(along * Mathf.PI) * strength * .52f));
                    previous = location;
                }
            }
            // Interrupted signal gates give this system a mechanical silhouette.
            for (int gate = 0; gate < Mathf.CeilToInt(progress * 8f); gate++)
            {
                float angle = gate * 45f + clock * .8f;
                float distance = radius * (gate % 2 == 0 ? .77f : 1.05f);
                Vector2 a = Polar(Vector2.zero, distance, angle - 5f);
                Vector2 b = Polar(Vector2.zero, distance, angle + 5f);
                Color tint = Alpha(show.Secondary, strength * .42f);
                Line(mesh, Project(plane, a), Project(plane, b), .9f, tint);
                Line(mesh, Project(plane, a), Project(plane, a * .965f), .8f, tint);
                Line(mesh, Project(plane, b), Project(plane, b * 1.035f), .8f, tint);
            }
        }

        private static void Dust(VertexHelper mesh, Matrix4x4 plane, float radius, Color tint, float clock, float opacity, int count)
        {
            for (int index = 0; index < count; index++)
            {
                float distance = radius * (.85f + SelectionSpaceArt.Hash(index + 41) * .32f);
                Vector2 point = Project(plane, Polar(Vector2.zero, distance, index * 137.5f + clock * .7f));
                Disc(mesh, point, .6f + index % 3 * .2f, Alpha(tint, opacity), 6);
            }
        }

        private static void Crescent(VertexHelper mesh, Vector2 center, float radius, Color tint, float strength)
        {
            if (strength <= .001f) return;
            SelectionSpaceArt.Glow(mesh, center, Vector2.one * radius * 2f, tint, strength * .12f);
            Ring(mesh, center, radius, .6f, Alpha(tint, strength * .18f), 64);
            int start = mesh.currentVertCount;
            for (int index = 0; index <= 48; index++)
            {
                float angle = Mathf.Lerp(-90f, 90f, index / 48f) * Mathf.Deg2Rad;
                Vector2 point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                mesh.AddVert(center + new Vector2(point.x * .5f, point.y), Alpha(tint, strength * .08f), Vector2.zero);
                mesh.AddVert(center + point, Alpha(tint, strength * .5f), Vector2.zero);
                if (index == 0) continue;
                int previous = start + (index - 1) * 2;
                mesh.AddTriangle(previous, previous + 1, previous + 3);
                mesh.AddTriangle(previous, previous + 3, previous + 2);
            }
        }

        private static void Prism(VertexHelper mesh, Matrix4x4 plane, float radius, ShowFrame show, float clock, float strength, float progress)
        {
            if (strength <= .001f) return;
            for (int index = 0; index < Mathf.CeilToInt(progress * 4f); index++)
            {
                Vector2 point = Project(plane, Polar(Vector2.zero, radius * (index % 2 == 0 ? 1.06f : .83f), index * 93f + 32f));
                point.y += Mathf.Sin(clock * .3f + index) * 3f;
                float size = 12f + index % 3 * 4f;
                Color tint = index % 2 == 0 ? show.Primary : show.Secondary;
                SelectionSpaceArt.Glow(mesh, point, Vector2.one * size * 2.3f, tint, strength * .12f);
                int start = mesh.currentVertCount;
                mesh.AddVert(point + Vector2.up * size * 1.3f, Alpha(tint, strength * .5f), Vector2.zero);
                mesh.AddVert(point - Vector2.right * size * .5f, Alpha(tint, strength * .12f), Vector2.zero);
                mesh.AddVert(point - Vector2.up * size, Alpha(tint, strength * .25f), Vector2.zero);
                mesh.AddVert(point + Vector2.right * size * .5f, Alpha(tint, strength * .65f), Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
            Vector2 vanishing = new Vector2(radius * .15f, -radius * .34f);
            for (int index = 0; index < Mathf.CeilToInt(progress * 5f); index++)
            {
                Vector2 edge = new Vector2(radius * (-1f + index * .47f), -radius * 1.08f);
                Line(mesh, Project(plane, vanishing), Project(plane, edge), .6f, Alpha(show.Secondary, strength * .18f));
                float distance = .24f + index * .16f;
                Vector2 left = Vector2.Lerp(vanishing, new Vector2(-radius, -radius * 1.08f), distance);
                Vector2 right = Vector2.Lerp(vanishing, new Vector2(radius, -radius * 1.08f), distance);
                Line(mesh, Project(plane, left), Project(plane, right), .6f, Alpha(show.Primary, strength * .2f));
            }
            for (int index = 0; index < Mathf.CeilToInt(progress * 5f); index++)
            {
                float offset = index == 0 ? 0f : index % 2 == 1 ? -(index + 1) * .15f : index * .15f;
                Vector2 bottom = Project(plane, new Vector2(radius * offset, radius * .83f));
                Vector2 top = bottom + Vector2.up * (25f + SelectionSpaceArt.Hash(index + 12) * 27f);
                float width = 12f + index % 2 * 5f;
                Color tint = Alpha(index % 2 == 0 ? show.Primary : show.Secondary, strength * (.2f + show.Skyline * .3f));
                Line(mesh, bottom, top, .7f, tint);
                Line(mesh, top, top + Vector2.right * width, .7f, tint);
                Line(mesh, top + Vector2.right * width, bottom + Vector2.right * width, .7f, tint);
                for (int window = 0; window < 3; window++)
                {
                    Vector2 left = Vector2.Lerp(bottom, top, .3f + window * .2f) + Vector2.right * 3f;
                    Line(mesh, left, left + Vector2.right * (width - 6f), .6f, Alpha(tint, tint.a * .6f));
                }
            }
        }

        private static void Gravity(VertexHelper mesh, Matrix4x4 plane, float radius, ShowFrame show, float clock, float strength, float progress)
        {
            if (strength <= .001f) return;
            // A single dark lens is a silhouette, with an asymmetric stream instead of stacked shaded discs.
            int lens = mesh.currentVertCount;
            float shadow = Mathf.Lerp(.42f, 1f, Layer(progress, .35f));
            Color tint = Alpha(SelectionSpaceArt.BackgroundColor, strength * .9f * shadow);
            mesh.AddVert(Project(plane, Vector2.zero), tint, Vector2.zero);
            for (int index = 0; index <= 64; index++)
            {
                mesh.AddVert(Project(plane, Polar(Vector2.zero, radius * .32f, index * 360f / 64f)), tint, Vector2.zero);
                if (index > 0) mesh.AddTriangle(lens, lens + index, lens + index + 1);
            }
            int stream = mesh.currentVertCount;
            for (int index = 0; index <= 96; index++)
            {
                float along = index / 96f;
                float angle = -45f + along * Mathf.Lerp(80f, 265f, progress) + clock * .8f;
                float distance = radius * (.48f + Mathf.Sin(along * 7f) * .04f);
                float opacity = Mathf.Pow(Mathf.Sin(along * Mathf.PI), 2f) * strength * (.4f + show.Accretion * .25f);
                mesh.AddVert(Project(plane, Polar(Vector2.zero, distance - 5f, angle)), Alpha(show.Primary, 0f), Vector2.zero);
                mesh.AddVert(Project(plane, Polar(Vector2.zero, distance, angle)), Alpha(show.Secondary, opacity), Vector2.zero);
                mesh.AddVert(Project(plane, Polar(Vector2.zero, distance + 7f, angle)), Alpha(show.Primary, 0f), Vector2.zero);
                if (index > 0) JoinRibbon(mesh, stream + (index - 1) * 3);
            }
            Vector2 center = Project(plane, Vector2.zero);
            Vector2 axis = (Project(plane, Vector2.right) - center).normalized;
            Vector2 normal = new Vector2(-axis.y, axis.x);
            for (int side = -1; side <= 1; side += 2)
            {
                if (progress <= .55f) continue;
                Vector2 point = center + normal * (side * radius * .37f);
                float jets = Layer(progress, .55f);
                SelectionSpaceArt.Beam(mesh, point, normal * radius * .5f, 10f, show.Secondary, strength * jets * (.12f + show.Jets * .28f));
                SelectionSpaceArt.Beam(mesh, point, normal * radius * .53f, .8f, show.Primary, strength * jets * (.2f + show.Jets * .5f));
            }
            for (int index = 0; index < Mathf.CeilToInt(progress * 10f); index++)
            {
                float infall = Mathf.Repeat(index * .137f - clock * .018f, 1f);
                float angle = index * 137.5f + clock * 2.4f;
                Vector2 location = Project(plane, Polar(Vector2.zero, radius * (.34f + infall * .7f), angle));
                Vector2 trail = Project(plane, Polar(Vector2.zero, radius * (.36f + infall * .7f), angle - 2f));
                Line(mesh, location, trail, 1.2f, Alpha(show.Secondary, Mathf.Sin(infall * Mathf.PI) * strength * .5f));
            }
        }

    }
}
