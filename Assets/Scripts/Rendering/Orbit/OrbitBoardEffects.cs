using System;
using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // Fixed storage keeps rapid and simultaneous hits independent without spawning GameObjects.
    internal sealed class OrbitBoardEffects
    {
        private struct Impact
        {
            public bool Active;
            public int Lane;
            public HitGrade Grade;
            public float Angle;
            public float StartedAt;
            public float Strength;
        }

        private readonly Impact[] impacts = new Impact[24];
        private int nextImpact;
        private float kickStartedAt = float.NegativeInfinity;
        private float kickStrength;
        private Vector2 kickDirection;

        public void Clear()
        {
            Array.Clear(impacts, 0, impacts.Length);
            nextImpact = 0;
            kickStartedAt = float.NegativeInfinity;
            kickStrength = 0f;
        }

        public void Add(HitResult result, SpinTrack track, float now)
        {
            if (result.Grade == HitGrade.Miss) return;

            float angle = (float)SweepGeometry.AngleDegrees(result.FeedbackTime - track.FirstBeatOffset,
                track.SecondsPerRevolution);
            float strength = result.Grade == HitGrade.Perfect ? 1f : result.Grade == HitGrade.Great ? 0.75f : 0.45f;
            impacts[nextImpact] = new Impact
            {
                Active = true, Lane = result.Lane, Grade = result.Grade,
                Angle = angle, StartedAt = now, Strength = strength
            };
            nextImpact = (nextImpact + 1) % impacts.Length;

            Vector2 direction = Polar(Vector2.zero, 1f, angle);
            if (now == kickStartedAt)
            {
                // A chord has one bounded impulse; it doesn't double the camera movement.
                kickDirection = Vector2.ClampMagnitude(kickDirection + direction * strength, 1f);
                kickStrength = Mathf.Max(kickStrength, strength);
            }
            else
            {
                kickDirection = direction * strength;
                kickStrength = strength;
                kickStartedAt = now;
            }
        }

        public void GetKick(float now, float amount, out Vector2 offset, out float scale)
        {
            offset = Vector2.zero;
            scale = 1f;
            float age = now - kickStartedAt;
            if (age < 0f || age > 0.22f || amount <= 0f) return;
            float decay = Mathf.Exp(-24f * age);
            offset = kickDirection * (Mathf.Sin(age * 85f) * decay * amount);
            scale += Mathf.Cos(age * 42f) * decay * kickStrength * amount * 0.006f;
        }

        public void Draw(VertexHelper mesh, SpinTrack track, Vector2 center, float scale, float now, float intensity)
        {
            if (intensity <= 0f) return;
            for (int i = 0; i < impacts.Length; i++)
            {
                Impact impact = impacts[i];
                if (!impact.Active) continue;
                float age = now - impact.StartedAt;
                const float duration = 0.42f;
                if (age >= duration)
                {
                    impacts[i].Active = false;
                    continue;
                }
                float progress = Mathf.Clamp01(age / duration);
                float fade = (1f - progress) * (1f - progress);
                float orbitRadius = track.Lanes[impact.Lane].Radius * scale;
                float noteRadius = orbitRadius * OrbitBoardGraphic.NoteRadiusRatio;
                Vector2 target = Polar(center, orbitRadius, impact.Angle);
                Color tint = JudgementPalette.For(impact.Grade);
                Color highlight = Color.Lerp(tint, Color.white, .25f);

                float travel = 1f - Mathf.Pow(1f - progress, 3f);
                float opacity = fade * intensity * impact.Strength;
                float waveRadius = noteRadius * 0.75f + travel * (22f + 8f * impact.Strength);
                Ring(mesh, target, waveRadius, 1.5f - progress * 0.7f, Alpha(tint, opacity), 56);
                if (impact.Grade == HitGrade.Perfect)
                    Ring(mesh, target, waveRadius * 0.7f, 0.85f, Alpha(highlight, opacity * 0.55f), 48);

                float flash = Mathf.Clamp01(1f - age / 0.07f) * intensity;
                Disc(mesh, target, 4f + 3f * flash, Alpha(highlight, flash));
                Line(mesh, target - Vector2.right * (6f + 10f * flash), target + Vector2.right * (6f + 10f * flash),
                    1f, Alpha(tint, flash * 0.8f));
                Line(mesh, target - Vector2.up * (6f + 10f * flash), target + Vector2.up * (6f + 10f * flash),
                    1f, Alpha(tint, flash * 0.8f));

                int sparkCount = impact.Grade == HitGrade.Perfect ? 12 : impact.Grade == HitGrade.Great ? 8 : 5;
                for (int spark = 0; spark < sparkCount; spark++)
                {
                    float angle = impact.Angle + spark * 360f / sparkCount + (spark % 3 - 1) * 9f;
                    float distance = noteRadius * 0.35f + travel * (28f + (spark % 4) * 9f) * impact.Strength;
                    Vector2 head = Polar(target, distance, angle);
                    Vector2 tail = Polar(target, Mathf.Max(0f, distance - (3f + 6f * fade)), angle);
                    Line(mesh, tail, head, spark % 3 == 0 ? 1.7f : 1f,
                        Alpha(spark % 3 == 0 ? highlight : tint, opacity));
                }

                // The pulse travels away along the struck orbit, behind upcoming notes.
                for (int direction = -1; direction <= 1; direction += 2)
                {
                    float end = impact.Angle + direction * (5f + travel * 32f);
                    Arc(mesh, center, orbitRadius, 1.1f, end - direction * 13f, end,
                        Alpha(tint, opacity * 0.7f));
                }
            }
        }

    }
}
