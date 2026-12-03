using UnityEngine;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class RhythmHitAudio : MonoBehaviour
    {
        [SerializeField] private RhythmSession session;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] laneHits;
        [SerializeField] private AudioClip perfectAccent;
        [SerializeField] private AudioClip miss;
        [SerializeField, Range(0f, 1f)] private float volume = 0.38f;

        private float lastMissAt = float.NegativeInfinity;

        private void Awake()
        {
            if (source == null) source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = false;
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.Judged += PlayJudgement;
            session.StateChanged += HandleState;
            session.TrackChanged += ResetAudio;
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.Judged -= PlayJudgement;
                session.StateChanged -= HandleState;
                session.TrackChanged -= ResetAudio;
            }
            ResetAudio();
        }

        private void HandleState()
        {
            if (session.State != SessionState.Playing && session.State != SessionState.Finished) ResetAudio();
        }

        private void ResetAudio()
        {
            if (source != null) source.Stop();
            lastMissAt = float.NegativeInfinity;
        }

        private void PlayJudgement(HitResult result)
        {
            if (result.Grade == HitGrade.Miss)
            {
                // Dense missed chords get a single quiet cue instead of stacking loud errors.
                if (Time.unscaledTime - lastMissAt >= 0.12f)
                {
                    Play(miss, volume * 0.4f);
                    lastMissAt = Time.unscaledTime;
                }
                return;
            }

            float strength = result.Grade == HitGrade.Perfect ? 1f : result.Grade == HitGrade.Great ? 0.82f : 0.6f;
            int sound = result.Lane;
            if (laneHits != null && sound >= 0 && sound < laneHits.Length)
                Play(laneHits[sound], volume * strength);
            if (result.Grade == HitGrade.Perfect) Play(perfectAccent, volume * 0.24f);
        }

        private void Play(AudioClip clip, float gain)
        {
            if (clip != null && gain > 0f) source.PlayOneShot(clip, gain);
        }
    }
}
