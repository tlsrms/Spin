using UnityEngine;

namespace Spin.Rhythm
{
    [DisallowMultipleComponent]
    public sealed class StageShowController : MonoBehaviour
    {
        [SerializeField] private RhythmSession session;
        [SerializeField] private StageBackdropGraphic backdrop;
        [SerializeField] private RectTransform board;
        [SerializeField, Range(0f, 1f)] private float intensity = 0.85f;
        [SerializeField] private bool reducedMotion;
        private Vector3 boardScale;

        private void OnEnable()
        {
            if (session == null || backdrop == null || board == null)
            {
                Debug.LogError("SPIN: Assign the session, backdrop and board on StageShowController.", this);
                enabled = false;
                return;
            }
            boardScale = board.localScale;
            session.TrackChanged += Clear;
            session.StateChanged += HandleState;
            session.Judged += HandleHit;
            Clear();
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.TrackChanged -= Clear;
                session.StateChanged -= HandleState;
                session.Judged -= HandleHit;
            }
            if (backdrop != null) backdrop.Clear();
            if (board != null && boardScale != Vector3.zero) board.localScale = boardScale;
        }

        private void Clear()
        {
            backdrop.Clear();
            board.localScale = boardScale;
        }

        private void HandleState()
        {
            if (session.State != SessionState.Playing && session.State != SessionState.Finished) Clear();
        }

        private void HandleHit(HitResult result)
        {
            var track = session.Track;
            if (track == null || (track.StageShow == null && track.Effects.Count == 0) || result.Grade == HitGrade.Miss) return;
            float angle = (float)SweepGeometry.AngleDegrees(result.NoteTime - session.Track.FirstBeatOffset,
                session.Track.SecondsPerRevolution);
            double time = track.Effects.Count > 0 ? session.RawSongTime : session.SongTime;
            backdrop.AddHit(time, angle, result.Grade == HitGrade.Perfect ? 1f : 0.6f);
        }

        private void LateUpdate()
        {
            SpinTrack track = session.Track;
            if (track == null || session.State == SessionState.Invalid || intensity <= 0f)
            {
                backdrop.Hide();
                board.localScale = boardScale;
                return;
            }
            double time = track.Effects.Count > 0 ? session.RawSongTime : session.SongTime;
            double beat = System.Math.Max(0.0, (time - track.FirstBeatOffset) * track.Bpm / 60.0);
            SpinStageShow show = track.StageShow;
            bool custom = SpinStageShow.TrySampleMap(track.Effects, beat, out ShowFrame frame,
                out StageBackdropStyle style, out float zoom, out float flash);
            if (!custom && show == null)
            {
                backdrop.Hide();
                board.localScale = boardScale;
                return;
            }
            if (!custom)
            {
                frame = show.Sample(beat);
                style = show.Style;
            }
            // Keep explicit map cues while freezing continuous background motion.
            board.localScale = boardScale * zoom;
            float fadeSeconds = custom ? 2f : show.FadeOutSeconds;
            float fade = session.State == SessionState.Finished ? 0f :
                fadeSeconds > 0f
                    ? Mathf.SmoothStep(0f, 1f, (track.Music.length - (float)time) / fadeSeconds)
                    : 1f;
            if (session.State == SessionState.Ready || session.State == SessionState.CountIn) fade *= 0.25f;
            RectTransform target = backdrop.rectTransform;
            Vector2 center = target.InverseTransformPoint(board.TransformPoint(board.rect.center));
            // Convert the protected board radius into backdrop coordinates, including UI scaling.
            float radius = Mathf.Min(board.rect.width, board.rect.height) * 0.5f;
            Vector3 edge = target.InverseTransformPoint(board.TransformPoint(board.rect.center + Vector2.right * radius));
            float protectedRadius = Vector2.Distance(center, edge);
            backdrop.Present(frame, time, (float)beat, center, protectedRadius,
                intensity * (custom ? 1f : show.Intensity) * fade, custom ? 1f : show.Density,
                custom ? 1f : show.Motion, reducedMotion, style, flash);
        }
    }
}
