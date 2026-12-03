using UnityEngine;

namespace Spin.Rhythm
{
    // Owns preview playback and fades; menu navigation only chooses the track and visibility.
    internal sealed class StageMusicPreview
    {
        private readonly AudioSource source;
        private bool focused, hasTrack;
        private float start, end;

        public StageMusicPreview(AudioSource source)
        {
            this.source = source;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
        }

        public void Select(SpinTrack track, float duration, float opacity)
        {
            hasTrack = track != null;
            if (!hasTrack) { Stop(); return; }
            if (source.clip == track.Music && end > start) return;
            source.Stop();
            source.clip = track.Music;
            duration = Mathf.Max(1f, duration);
            start = Mathf.Clamp(track.FirstBeatOffset + track.SecondsPerBeat * 4f,
                0f, Mathf.Max(0f, track.Music.length - duration));
            end = Mathf.Min(track.Music.length, start + duration);
            if (focused && opacity > .001f) Restart();
        }

        public void Update(float opacity, float volume)
        {
            if (!focused || !hasTrack || source.clip == null || opacity <= .001f) return;
            if (!source.isPlaying || source.time >= end) Restart();
            float time = source.time;
            source.volume = volume * opacity
                * Mathf.Clamp01(Mathf.Min((time - start) / .3f, (end - time) / .5f));
        }

        public void SetFocused(bool value, bool resume)
        {
            focused = value;
            if (!value) source.Pause();
            else if (resume && hasTrack) Restart();
        }

        public void Stop() => source.Stop();

        private void Restart()
        {
            if (source.clip == null) return;
            source.volume = 0f;
            source.time = start;
            source.Play();
        }
    }
}
