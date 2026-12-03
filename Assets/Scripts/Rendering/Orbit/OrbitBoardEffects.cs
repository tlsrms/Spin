using System;
using UnityEngine;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    internal sealed class OrbitBoardEffects
    {
        public const float ContactDuration = .14f;

        public readonly struct Contact
        {
            public readonly int Lane;
            public readonly double Time;
            public readonly float At;
            public readonly float Strength;
            public readonly bool Chord;

            public Contact(HitResult result, float now, float strength)
            {
                Lane = result.Lane;
                Time = result.FeedbackTime;
                At = now;
                Strength = strength;
                Chord = result.Kind == NoteKind.Chord;
            }
        }

        private readonly Contact[] contacts = new Contact[24];
        private int nextContact;
        private float kickStartedAt = float.NegativeInfinity;
        private float kickStrength;
        private Vector2 kickDirection;

        public ReadOnlySpan<Contact> Contacts => contacts;

        public void Clear()
        {
            Array.Clear(contacts, 0, contacts.Length);
            nextContact = 0;
            kickStartedAt = float.NegativeInfinity;
            kickStrength = 0f;
        }

        public void Add(HitResult result, SpinTrack track, float now)
        {
            if (result.Grade == HitGrade.Miss) return;

            float angle = (float)SweepGeometry.AngleDegrees(result.FeedbackTime - track.FirstBeatOffset,
                track.SecondsPerRevolution);
            float strength = result.Grade == HitGrade.Perfect ? 1f : result.Grade == HitGrade.Great ? 0.75f : 0.45f;
            contacts[nextContact] = new Contact(result, now, strength);
            nextContact = (nextContact + 1) % contacts.Length;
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

        public static float ContactScale(float age, float strength)
        {
            const float bounceAt = .042f;
            float rebound = age < bounceAt
                ? Mathf.SmoothStep(.78f, 1.06f, age / bounceAt)
                : Mathf.SmoothStep(1.06f, 1f, (age - bounceAt) / (ContactDuration - bounceAt));
            return Mathf.Lerp(1f, rebound, strength);
        }
    }
}
