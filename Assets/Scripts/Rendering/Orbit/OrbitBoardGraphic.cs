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
        private static readonly Color HandColor = new Color(0.95f, 0.94f, 0.9f);
        internal static Color ChordTint(int lane) => lane == 0 ? new Color(.10f, .48f, 1f) : new Color(1f, .43f, .07f);
        private readonly float[] pulseUntil = new float[SpinTrack.MaxLanes];
        private readonly OrbitBoardEffects effects = new OrbitBoardEffects();
        private RhythmSession session;
        private float effectIntensity = 1f;
        private float boardKick = 1.4f;
        private float handTrail = 0.45f;

        public void ConfigureFeedback(float intensity, float kick, float trail)
        {
            effectIntensity = Mathf.Clamp(intensity, 0f, 2f);
            boardKick = Mathf.Clamp(kick, 0f, 3f);
            handTrail = Mathf.Clamp01(trail);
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

            for (int lane = 0; lane < track.Lanes.Count; lane++)
            {
                float pulse = Mathf.Clamp01((pulseUntil[lane] - now) / PressDuration);
                pulse *= pulse;
                float radius = scale * track.Lanes[lane].Radius;
                Ring(mesh, center, radius, 1.7f + pulse * 0.4f,
                    Alpha(track.Lanes[lane].Color, 0.19f + pulse * 0.24f));
                DrawBeatTicks(mesh, center, radius, track.Lanes[lane].Color);
            }

            effects.Draw(mesh, track, center, scale, now, effectIntensity);
            if (session.State != SessionState.Finished) DrawNotes(mesh, track, center, scale, songTime);
            DrawHand(mesh, track, center, scale, songTime);
        }

        private static void DrawBeatTicks(VertexHelper mesh, Vector2 center, float radius, Color tint)
        {
            for (int tick = 0; tick < 16; tick++)
            {
                bool beat = tick % 4 == 0;
                bool halfBeat = tick % 2 == 0;
                float length = beat ? 14f : halfBeat ? 9f : 5f;
                float width = beat ? 1.8f : halfBeat ? 1.35f : 1f;
                float opacity = beat ? 0.62f : halfBeat ? 0.38f : 0.22f;
                float angle = 90f - tick * 22.5f;
                Line(mesh, Polar(center, radius - length * 0.5f, angle),
                    Polar(center, radius + length * 0.5f, angle), width, Alpha(tint, opacity));
            }
        }

        private void DrawNotes(VertexHelper mesh, SpinTrack track, Vector2 center, float scale, double songTime)
        {
            double lookAhead = track.SecondsPerRevolution * VisibleRevolution;
            const double goodWindow = SpinTrack.GoodWindowSeconds;
            for (int i = 0; i < session.Notes.Count; i++)
            {
                ScheduledNote note = session.Notes[i];
                bool holding = note.State == NoteState.Holding;
                if (note.State != NoteState.Pending && !holding) continue;
                double headTime = holding ? Math.Max(note.Time, songTime) : note.Time;
                double remaining = headTime - songTime;
                if (remaining > lookAhead || (!holding && remaining < -goodWindow)) continue;
                float fade = Mathf.Clamp01((float)((lookAhead - remaining) / 0.16));
                bool chord = note.Kind == NoteKind.Chord;
                Color tint = chord ? ChordTint(note.Lane) : track.Lanes[note.Lane].Color;
                float radius = track.Lanes[note.Lane].Radius * scale;
                Vector2 position = NotePosition(track, note.Lane, headTime, center, scale);
                float noteRadius = radius * NoteRadiusRatio;
                bool inHitWindow = holding || Math.Abs(remaining) <= goodWindow;
                if (note.Kind == NoteKind.Hold)
                {
                    double visibleEnd = Math.Min(note.EndTime, songTime + lookAhead);
                    float from = (float)SweepGeometry.AngleDegrees(headTime - track.FirstBeatOffset, track.SecondsPerRevolution);
                    float to = from - (float)((visibleEnd - headTime) / track.SecondsPerRevolution * 360.0);
                    Arc(mesh, center, radius, noteRadius * .7f, from, to, Alpha(tint, fade * .35f), 96);
                    if (note.EndTime <= songTime + lookAhead)
                        Ring(mesh, NotePosition(track, note.Lane, note.EndTime, center, scale),
                            noteRadius * .65f, 2.4f, Alpha(tint, fade), 40);
                }
                Disc(mesh, position, noteRadius, Alpha(tint, fade * (inHitWindow ? 0.13f : 0.025f)), 40);
                Ring(mesh, position, noteRadius, inHitWindow ? 2.4f : 1.95f, Alpha(tint, fade), 56);
                if (chord)
                    Ring(mesh, position, noteRadius * .62f, 2.2f, Alpha(tint, fade), 40);
            }
        }

        private void DrawHand(VertexHelper mesh, SpinTrack track, Vector2 center, float scale, double songTime)
        {
            float angle = (float)SweepGeometry.AngleDegrees(songTime - track.FirstBeatOffset, track.SecondsPerRevolution);
            float length = track.Lanes[track.Lanes.Count - 1].Radius * scale * (1f + NoteRadiusRatio) + 12f;
            if (session.IsRunning && handTrail > 0f)
            {
                for (int i = 5; i >= 1; i--)
                    Line(mesh, center, Polar(center, length, angle + i * 0.65f), 1f,
                        Alpha(HandColor, handTrail * (6 - i) * 0.022f));
            }
            Line(mesh, center, Polar(center, length, angle), 1.8f, HandColor);
            Disc(mesh, center, 3f, HandColor);
            Ring(mesh, center, 8f, 1.2f, Alpha(HandColor, 0.3f), 32);
        }
    }
}
