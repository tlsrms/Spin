using System;
using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class OrbitBoardGraphic : Graphic
    {
        // Keep the original 120 BPM note size as a fixed fraction of each orbit's radius.
        internal const float NoteRadiusRatio = 0.1564f;
        private const float VisibleRevolution = 0.88f;
        private const float PressDuration = 0.15f;
        private const float TargetRevealDuration = .11f;
        internal static readonly Color Ink = new Color32(21, 22, 43, 255);
        internal static readonly Color Cream = new Color32(255, 232, 205, 255);
        private static readonly int JogWheelTexture = Shader.PropertyToID("_JogWheelTex");
        private static readonly int CueNoteTexture = Shader.PropertyToID("_CueNoteTex");
        internal static Color ChordTint(int lane) => lane == 0
            ? new Color32(111, 164, 246, 255) : new Color32(255, 152, 67, 255);
        private readonly float[] pulseUntil = new float[SpinTrack.MaxLanes];
        private readonly TargetReveal[] targetReveals = new TargetReveal[SpinTrack.MaxLanes];
        private readonly OrbitBoardEffects effects = new OrbitBoardEffects();
        private RhythmSession session;
        private float effectIntensity = 1f;
        private float boardKick = 1.4f;

        private struct TargetReveal
        {
            public ScheduledNote Note;
            public float StartedAt;
            public float Duration;
        }

        public void ConfigureFeedback(float intensity, float kick)
        {
            effectIntensity = Mathf.Clamp(intensity, 0f, 2f);
            boardKick = Mathf.Clamp(kick, 0f, 3f);
        }

        public void Initialize(RhythmSession owner)
        {
            Unsubscribe();
            session = owner;
            raycastTarget = false;
            ResetEffects();
            if (session == null) return;
            session.LanePressed += HandlePress;
            session.Judged += HandleJudgement;
            session.TrackChanged += ResetEffects;
            session.StateChanged += HandleState;
        }

        protected override void OnDisable()
        {
            ResetEffects();
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            Unsubscribe();
            base.OnDestroy();
        }

        private void Unsubscribe()
        {
            if (session == null) return;
            session.LanePressed -= HandlePress;
            session.Judged -= HandleJudgement;
            session.TrackChanged -= ResetEffects;
            session.StateChanged -= HandleState;
        }

        private void Update() => SetVerticesDirty();
        private void HandlePress(int lane) => pulseUntil[lane] = Time.unscaledTime + PressDuration;
        private void HandleJudgement(HitResult result) => effects.Add(result, session.Track, Time.unscaledTime);

        private void HandleState()
        {
            if (session.State != SessionState.Playing && session.State != SessionState.Finished) ResetEffects();
        }

        private void ResetEffects()
        {
            Array.Clear(pulseUntil, 0, pulseUntil.Length);
            Array.Clear(targetReveals, 0, targetReveals.Length);
            effects.Clear();
            SetVerticesDirty();
        }

        public bool TryGetNoteGeometry(int lane, double noteTime, out Vector2 position, out float noteRadius)
        {
            position = Vector2.zero;
            noteRadius = 0f;
            if (session == null || session.Track == null || session.State == SessionState.Invalid
                || lane < 0 || lane >= session.Track.Lanes.Count) return false;
            SpinTrack track = session.Track;
            GetPresentationGeometry(track, out Vector2 center, out float scale);
            position = NotePosition(track, lane, noteTime, center, scale);
            noteRadius = track.Lanes[lane].Radius * scale * NoteRadiusRatio;
            return true;
        }

        private void GetPresentationGeometry(SpinTrack track, out Vector2 center, out float scale)
        {
            Rect rect = rectTransform.rect;
            float outerLaneRadius = track.Lanes[track.Lanes.Count - 1].Radius;
            float extent = outerLaneRadius * (1f + NoteRadiusRatio);
            scale = (Mathf.Min(rect.width, rect.height) * 0.5f - 16f) / Mathf.Max(1f, extent);
            effects.GetKick(Time.unscaledTime, boardKick * effectIntensity, out Vector2 kick, out float punch);
            center = rect.center + kick;
            scale *= punch;
        }

        private static Vector2 NotePosition(SpinTrack track, int lane, double noteTime, Vector2 center, float scale)
        {
            float angle = (float)SweepGeometry.AngleDegrees(noteTime - track.FirstBeatOffset,
                track.SecondsPerRevolution);
            return Polar(center, track.Lanes[lane].Radius * scale, angle);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (session == null || session.Track == null || session.State == SessionState.Invalid) return;
            SpinTrack track = session.Track;
            float now = Time.unscaledTime;
            // Notes, the hand and nearby judgement labels use the same presentation transform.
            GetPresentationGeometry(track, out Vector2 center, out float scale);
            double songTime = session.SongTime;
            float sweepAngle = (float)SweepGeometry.AngleDegrees(songTime - track.FirstBeatOffset,
                track.SecondsPerRevolution);
            float platter = track.Lanes[track.Lanes.Count - 1].Radius * scale * (1f + NoteRadiusRatio);
            DrawJogWheel(mesh, center, platter + 4f, sweepAngle - 90f);

            for (int lane = 0; lane < track.Lanes.Count; lane++)
            {
                float pulse = Mathf.Clamp01((pulseUntil[lane] - now) / PressDuration);
                pulse *= pulse;
                float radius = scale * track.Lanes[lane].Radius;
                Color tint = ChordTint(lane);
                Ring(mesh, center, radius, 2.5f, Alpha(tint, .51f + pulse * .22f));
                DrawBeatTicks(mesh, center, radius, tint);
            }

            DrawHand(mesh, track, center, scale, sweepAngle);
            bool textured = material.HasProperty(CueNoteTexture) && material.GetTexture(CueNoteTexture) != null;
            DrawContacts(mesh, track, center, scale, now, textured);
            if (session.State != SessionState.Finished) DrawNotes(mesh, track, center, scale, songTime, now, textured);
        }

        private void DrawJogWheel(VertexHelper mesh, Vector2 center, float radius, float rotation)
        {
            if (!material.HasProperty(JogWheelTexture))
            {
                Disc(mesh, center, radius, Color.black, 128);
                return;
            }

            DrawArtwork(mesh, center, radius, rotation, 2f, Color.white);
        }

        private static void DrawArtwork(VertexHelper mesh, Vector2 center, float radius, float rotation,
            float uvStart, Color tint, float rimScale = 1f)
        {
            Vector2 right = Polar(Vector2.zero, radius, rotation);
            Vector2 up = new Vector2(-right.y, right.x);
            int start = mesh.currentVertCount;
            mesh.AddVert(center - right - up, tint, new Vector4(uvStart, 0f, rimScale, 0f));
            mesh.AddVert(center - right + up, tint, new Vector4(uvStart, 1f, rimScale, 0f));
            mesh.AddVert(center + right + up, tint, new Vector4(uvStart + 1f, 1f, rimScale, 0f));
            mesh.AddVert(center + right - up, tint, new Vector4(uvStart + 1f, 0f, rimScale, 0f));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        private static void DrawBeatTicks(VertexHelper mesh, Vector2 center, float radius, Color tint)
        {
            for (int tick = 0; tick < 16; tick++)
            {
                bool beat = tick % 4 == 0;
                float length = beat ? 9f : 4f;
                float angle = 90f - tick * 22.5f;
                Line(mesh, Polar(center, radius, angle), Polar(center, radius + length, angle),
                    1.35f, Alpha(tint, beat ? .63f : .32f));
            }
        }

        private void DrawNotes(VertexHelper mesh, SpinTrack track, Vector2 center, float scale, double songTime,
            float now, bool textured)
        {
            double lookAhead = track.SecondsPerRevolution * VisibleRevolution;
            const double goodWindow = SpinTrack.GoodWindowSeconds;
            var notes = session.Notes;
            int targetedLanes = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                ScheduledNote note = notes[i];
                if (note.Time - songTime > lookAhead) break;
                bool holding = note.State == NoteState.Holding;
                if (note.State != NoteState.Pending && !holding) continue;
                double headTime = holding ? Math.Max(note.Time, songTime) : note.Time;
                double remaining = headTime - songTime;
                if (!holding && remaining < -goodWindow) continue;
                Color laneTint = ChordTint(note.Lane);
                Color tint = Alpha(laneTint, NoteOpacity(remaining, lookAhead));
                float laneRadius = track.Lanes[note.Lane].Radius;
                float rimScale = track.Lanes[0].Radius / laneRadius;
                float radius = laneRadius * scale;
                float noteRadius = radius * NoteRadiusRatio;
                if (note.Kind == NoteKind.Hold)
                {
                    double visibleEnd = Math.Min(note.EndTime, songTime + lookAhead);
                    float from = (float)SweepGeometry.AngleDegrees(headTime - track.FirstBeatOffset, track.SecondsPerRevolution);
                    float to = from - (float)((visibleEnd - headTime) / track.SecondsPerRevolution * 360.0);
                    bool showTail = note.EndTime <= songTime + lookAhead;
                    float tailRadius = noteRadius * .46f;
                    // Stop the ribbon at the rims so the center marks stay clear.
                    from -= Mathf.Rad2Deg * noteRadius / radius;
                    if (showTail) to += Mathf.Rad2Deg * tailRadius / radius;
                    if (from > to)
                    {
                        int segments = Mathf.CeilToInt((from - to) / 4f);
                        Arc(mesh, center, radius, 7f, from, to, Alpha(Ink, tint.a), segments);
                        Arc(mesh, center, radius, 5f, from, to, Alpha(tint, tint.a * (holding ? .85f : .51f)),
                            segments);
                    }
                    if (showTail)
                        DrawNote(mesh, NotePosition(track, note.Lane, note.EndTime, center, scale),
                            tailRadius, Alpha(laneTint, NoteOpacity(note.EndTime - songTime, lookAhead)),
                            false, textured, rimScale);
                }
                Vector2 position = NotePosition(track, note.Lane, headTime, center, scale);
                double holdAge = songTime - (note.Time + note.StartError);
                if (holding && session.IsRunning && effectIntensity > 0f
                    && holdAge >= 0d && holdAge < OrbitBoardEffects.ContactDuration)
                    DrawContact(mesh, position, noteRadius, tint, false, textured, (float)holdAge,
                        Mathf.Clamp01(effectIntensity), rimScale, keepBody: true);
                else
                    DrawNote(mesh, position, noteRadius, tint, note.Kind == NoteKind.Chord, textured, rimScale);

                int laneBit = 1 << note.Lane;
                if (!holding && (targetedLanes & laneBit) == 0)
                {
                    float reveal = TargetRevealProgress(note, now, remaining);
                    // Midpoint of the painted rim between the shader's face and trim edges.
                    float outlineRadius = textured ? noteRadius * (1f - .135f * rimScale) : noteRadius;
                    DrawTargetCue(mesh, position, noteRadius, outlineRadius, tint, remaining, reveal);
                    targetedLanes |= laneBit;
                }
            }

            for (int lane = 0; lane < track.Lanes.Count; lane++)
                if ((targetedLanes & (1 << lane)) == 0)
                    targetReveals[lane] = default;
        }

        private float TargetRevealProgress(ScheduledNote note, float now, double remaining)
        {
            ref TargetReveal reveal = ref targetReveals[note.Lane];
            if (reveal.Note != note)
            {
                reveal.Note = note;
                reveal.StartedAt = now;
                reveal.Duration = Mathf.Clamp((float)remaining, .04f, TargetRevealDuration);
            }

            float progress = Mathf.Clamp01((now - reveal.StartedAt) / reveal.Duration);
            return 1f - (1f - progress) * (1f - progress);
        }

        private static float NoteOpacity(double remaining, double lookAhead)
        {
            const double near = SpinTrack.GoodWindowSeconds;
            if (remaining <= near || lookAhead <= near) return 1f;
            return Mathf.SmoothStep(1f, .10f, (float)((remaining - near) / (lookAhead - near)));
        }

        private static float TargetLock(double remaining)
        {
            return Mathf.SmoothStep(0f, 1f, 1f - (float)(remaining / SpinTrack.GoodWindowSeconds));
        }

        private static void DrawTargetCue(VertexHelper mesh, Vector2 position, float noteRadius, float outlineRadius,
            Color tint, double remaining, float reveal)
        {
            if (reveal <= 0f) return;
            float locked = TargetLock(remaining);
            float gap = Mathf.Clamp(noteRadius * .32f, 8f, 15f);
            float bezel = Mathf.Lerp(noteRadius + gap, outlineRadius, locked);
            float tickStart = Mathf.Max(noteRadius, bezel + Mathf.Lerp(2.6f, 0f, locked));
            float tickLength = Mathf.Lerp(8f, 4f, locked) * reveal;
            float opacity = tint.a * Mathf.Lerp(.64f, 1f, locked) * reveal;
            Color ink = Alpha(Ink, opacity * (1f - locked));
            Color paint = Alpha(Color.Lerp(tint, Cream, Mathf.Lerp(.20f, .52f, locked)), opacity);

            for (int quarter = 0; quarter < 4; quarter++)
            {
                float angle = quarter * 90f;
                float from = angle + 13f;
                float to = Mathf.Lerp(from + 6f, angle + (quarter % 2 == 0 ? 64f : 74f), reveal);
                Arc(mesh, position, bezel, 4.4f, from, to, ink, 14);
                Arc(mesh, position, bezel, Mathf.Lerp(2.1f, 1.8f, locked), from, to, paint, 14);
                Arc(mesh, position, bezel - gap * .44f, .9f, from + 7f * reveal, from + 23f * reveal,
                    Alpha(tint, opacity * (1f - locked) * .48f), 6);
                Line(mesh, Polar(position, tickStart, angle), Polar(position, tickStart + tickLength, angle),
                    1.8f, paint);
            }
        }

        private void DrawContacts(VertexHelper mesh, SpinTrack track, Vector2 center, float scale,
            float now, bool textured)
        {
            if (effectIntensity <= 0f) return;
            foreach (OrbitBoardEffects.Contact contact in effects.Contacts)
            {
                float age = now - contact.At;
                if (contact.Strength <= 0f || age < 0f || age >= OrbitBoardEffects.ContactDuration) continue;
                float laneRadius = track.Lanes[contact.Lane].Radius;
                float radius = laneRadius * scale * NoteRadiusRatio;
                Vector2 position = NotePosition(track, contact.Lane, contact.Time, center, scale);
                DrawContact(mesh, position, radius, ChordTint(contact.Lane), contact.Chord, textured, age,
                    Mathf.Clamp01(effectIntensity * contact.Strength), track.Lanes[0].Radius / laneRadius);
            }
        }

        private static void DrawContact(VertexHelper mesh, Vector2 position, float radius, Color tint,
            bool chord, bool textured, float age, float strength, float rimScale, bool keepBody = false)
        {
            float progress = age / OrbitBoardEffects.ContactDuration;
            float pressedRadius = radius * OrbitBoardEffects.ContactScale(age, strength);
            float fade = 1f - progress;
            float flash = Mathf.Clamp01(1f - age / .058f) * strength;
            float ringRadius = radius * Mathf.Lerp(.96f, 1.20f, Mathf.SmoothStep(0f, 1f, progress));
            Color rim = Color.Lerp(tint, Cream, .43f);
            float snap = Mathf.Clamp01(age / .018f);
            Ring(mesh, position, ringRadius, Mathf.Lerp(2.8f, .8f, progress),
                Alpha(rim, snap * fade * fade * strength), 40);
            Disc(mesh, position, pressedRadius * .91f, Alpha(tint, flash * .44f), 32);
            DrawNote(mesh, position, pressedRadius,
                Alpha(Color.Lerp(tint, Cream, flash * .48f), keepBody ? 1f : fade * fade),
                chord, textured, rimScale);
        }

        private static void DrawNote(VertexHelper mesh, Vector2 position, float radius, Color tint, bool chord,
            bool textured, float rimScale)
        {
            if (textured)
            {
                DrawArtwork(mesh, position, radius, 0f, 4f, tint, rimScale);
                if (chord)
                {
                    Vector2 gap = Vector2.right * (radius * .40f);
                    Vector2 tick = Vector2.up * (radius * .22f);
                    Color mark = Alpha(Color.Lerp(tint, Cream, .36f), tint.a);
                    Line(mesh, position - gap - tick, position - gap + tick, 2.6f, mark);
                    Line(mesh, position + gap - tick, position + gap + tick, 2.6f, mark);
                }
                return;
            }
            float stroke = Mathf.Min(3.2f, radius * rimScale * .28f);
            Disc(mesh, position, radius, Alpha(tint, .21f * tint.a), 48);
            Ring(mesh, position, radius, stroke + 2f, Alpha(Ink, tint.a), 48);
            Ring(mesh, position, radius, stroke, tint, 48);
            if (chord)
                Ring(mesh, position, radius * .64f, stroke * .60f, tint, 40);
            Disc(mesh, position, Mathf.Min(3f, radius * .20f), Alpha(Color.Lerp(tint, Cream, .35f), tint.a), 16);
        }

        private static void DrawHand(VertexHelper mesh, SpinTrack track, Vector2 center, float scale, float angle)
        {
            float length = track.Lanes[track.Lanes.Count - 1].Radius * scale * (1f + NoteRadiusRatio) + 12f;
            float hub = track.Lanes[0].Radius * scale * .6f;
            Line(mesh, Polar(center, hub, angle), Polar(center, length, angle), 2f, Cream);
        }
    }
}
