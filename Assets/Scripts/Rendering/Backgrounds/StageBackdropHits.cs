using System;
using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // Stores transient hits once; each theme supplies only its visual response.
    internal sealed class StageBackdropHits
    {
        private struct Hit
        {
            public bool Active;
            public double Time;
            public float Angle, Strength;
        }

        private readonly Hit[] hits = new Hit[16];
        private int next;

        public void Add(double time, float angle, float strength)
        {
            hits[next] = new Hit { Active = true, Time = time, Angle = angle, Strength = strength };
            next = (next + 1) % hits.Length;
        }

        public void Clear()
        {
            Array.Clear(hits, 0, hits.Length);
            next = 0;
        }

        public void Draw(VertexHelper mesh, StageBackdropStyle style, double time, Vector2 center,
            float radius, ShowFrame show, float level, float density)
        {
            float duration = Lifetime(style);
            foreach (Hit hit in hits)
            {
                if (!hit.Active) continue;
                float age = (float)(time - hit.Time);
                if (age < 0f || age > duration) continue;
                float phase = age / duration;
                switch (style)
                {
                    case StageBackdropStyle.PulsarRift:
                        PulsarRiftBackdrop.DrawHit(mesh, center, radius, hit.Angle, phase,
                            Alpha(show.Secondary, hit.Strength * level * .6f));
                        break;
                    case StageBackdropStyle.GravityDrive:
                        GravityDriveBackdrop.DrawHit(mesh, center, radius, hit.Angle, phase,
                            Alpha(show.Secondary, hit.Strength * level * .65f));
                        break;
                    case StageBackdropStyle.DawnNebula:
                    case StageBackdropStyle.LunarCurrent:
                        DawnNebulaBackdrop.DrawHit(mesh, center, radius, hit.Angle, phase,
                            Alpha(show.Secondary, hit.Strength * level * .8f));
                        break;
                    case StageBackdropStyle.PrismCity:
                        PrismCityBackdrop.DrawHit(mesh, center, radius, hit.Angle, phase,
                            Alpha(show.Primary, hit.Strength * level * .65f), show.Secondary);
                        break;
                    default:
                        DrawOrbitHit(mesh, center, radius, hit.Angle, phase,
                            Alpha(show.Primary, (1f - phase) * hit.Strength * level * .38f), density);
                        break;
                }
            }
        }

        private static float Lifetime(StageBackdropStyle style)
        {
            switch (style)
            {
                case StageBackdropStyle.GravityDrive: return .55f;
                case StageBackdropStyle.DawnNebula:
                case StageBackdropStyle.LunarCurrent: return .9f;
                case StageBackdropStyle.PrismCity: return .45f;
                default: return .5f;
            }
        }

        private static void DrawOrbitHit(VertexHelper mesh, Vector2 center, float safeRadius,
            float angle, float phase, Color tint, float density)
        {
            float radius = safeRadius + 18f + phase * 90f;
            Arc(mesh, center, radius, 1.8f, angle - 6f - phase * 12f, angle + 6f + phase * 12f, tint, 18);
            Glow(mesh, Polar(center, radius + 10f, angle), 22f + phase * 35f, Alpha(tint, tint.a * .45f));
            for (int comet = -1; comet <= 1; comet += 2)
            {
                float cometAngle = angle + comet * phase * 28f;
                Vector2 head = Polar(center, radius, cometAngle);
                Color trail = Alpha(tint, tint.a * density);
                Glow(mesh, head, 8f, Alpha(trail, trail.a * .8f));
                Arc(mesh, center, radius, 1.2f, cometAngle - comet * 7f, cometAngle, trail, 8);
            }
        }

    }
}
