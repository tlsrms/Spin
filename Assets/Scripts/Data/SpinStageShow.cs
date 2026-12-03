using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    [CreateAssetMenu(menuName = "SPIN/Stage Show", fileName = "StageShow")]
    public sealed class SpinStageShow : ScriptableObject
    {
        [Serializable]
        public sealed class Cue
        {
            [SerializeField, Min(0f)] private float beat;
            [SerializeField] private string section;
            [SerializeField] private Color primary = new Color(0.90f, 0.89f, 0.85f);
            [SerializeField] private Color secondary = new Color(0.95f, 0.73f, 0.38f);
            [SerializeField, Range(0f, 1f)] private float energy = 0.5f;
            [SerializeField, Range(0f, 1f)] private float tunnel;
            [SerializeField, Range(0f, 1f)] private float rays;
            [SerializeField, Range(0f, 1f)] private float waves;
            [SerializeField, Range(0f, 1f)] private float corona = 1f;
            [Header("Prism city layers")]
            [SerializeField, Range(0f, 1f)] private float skyline;
            [SerializeField, Range(0f, 1f)] private float prisms;
            [SerializeField, Range(0f, 1f)] private float confetti;
            [Header("Dawn nebula layers")]
            [SerializeField, Range(0f, 1f)] private float nebula;
            [SerializeField, Range(0f, 1f)] private float aurora;
            [SerializeField, Range(0f, 1f)] private float stardust;
            [Header("Gravity drive layers")]
            [SerializeField, Range(0f, 1f)] private float accretion;
            [SerializeField, Range(0f, 1f)] private float debris;
            [SerializeField, Range(0f, 1f)] private float jets;
            [Header("Cue transition")]
            [SerializeField, Range(0f, 1f)] private float brightness = 1f;
            [Tooltip("Negative uses the show's default. Zero cuts immediately to this cue.")]
            [SerializeField, Min(-1f)] private float blendBeats = -1f;

            public float Beat => beat;
            public float BlendBeats => blendBeats;
            public ShowFrame Frame => new ShowFrame(primary, secondary, energy, tunnel, rays, waves,
                corona, brightness, 0f, skyline, prisms, confetti, nebula, aurora, stardust,
                accretion, debris, jets);
        }

        [SerializeField] private StageBackdropStyle style;
        [SerializeField, Range(0f, 1f)] private float intensity = 1f;
        [SerializeField, Range(0f, 1f)] private float density = 1f;
        [SerializeField, Range(0f, 1f)] private float motion = 1f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 2f;
        [SerializeField, Min(0f)] private float blendBeats = 2f;
        [SerializeField] private Cue[] cues = Array.Empty<Cue>();

        public float Intensity => Mathf.Clamp01(intensity);
        public StageBackdropStyle Style => style;
        public float Density => Mathf.Clamp01(density);
        public float Motion => Mathf.Clamp01(motion);
        public float FadeOutSeconds => Mathf.Max(0f, fadeOutSeconds);
        private const double CueEpsilon = 0.0000001;

        public ShowFrame Sample(double beat)
        {
            if (cues == null || cues.Length == 0) return default;
            int index = 0;
            while (index + 1 < cues.Length && cues[index + 1].Beat <= beat) index++;
            float age = Mathf.Max(0f, (float)(beat - cues[index].Beat));
            ShowFrame current = cues[index].Frame;
            ShowFrame previous = index > 0 ? cues[index - 1].Frame : current;
            float duration = cues[index].BlendBeats < 0f ? blendBeats : cues[index].BlendBeats;
            float blend = duration > 0f ? Mathf.SmoothStep(0f, 1f, age / duration) : 1f;
            return ShowFrame.Blend(previous, current, blend, age);
        }

        internal static bool TrySampleMap(IReadOnlyList<MapEffectCue> cues, double beat, out ShowFrame frame,
            out StageBackdropStyle style, out float zoom, out float flash)
        {
            frame = default;
            style = default;
            zoom = 1f;
            flash = 0f;
            if (cues.Count == 0 || beat + CueEpsilon < cues[0].beat) return false;

            MapEffectCue active = cues[0];
            ShowFrame target = MapFrame(active);
            ShowFrame previous = target;
            float startZoom = 1f;
            for (int i = 1; i < cues.Count && cues[i].beat <= beat + CueEpsilon; i++)
            {
                float t = CueBlend(active, cues[i].beat);
                previous = ShowFrame.Blend(previous, target, t, 0f);
                startZoom = Mathf.Lerp(startZoom, active.zoom, t);
                active = cues[i];
                target = MapFrame(active);
            }
            float age = Mathf.Max(0f, (float)(beat - active.beat));
            float blend = CueBlend(active, beat);
            frame = ShowFrame.Blend(previous, target, blend, age);
            style = active.style;
            zoom = Mathf.Lerp(startZoom, active.zoom, blend);
            if (active.flashBeats > 0f) flash = active.flash * Mathf.Clamp01(1f - age / active.flashBeats);
            return true;
        }

        private static float CueBlend(MapEffectCue cue, double beat) =>
            cue.blendBeats > 0f ? Mathf.SmoothStep(0f, 1f, (float)(beat - cue.beat) / cue.blendBeats) : 1f;

        private static ShowFrame MapFrame(MapEffectCue cue)
        {
            float energy = cue.energy;
            return new ShowFrame(Rgb(cue.primary), Rgb(cue.secondary), energy,
                energy, energy, energy, energy, Mathf.Lerp(.45f, 1f, energy), 0f,
                skyline: energy, prisms: energy, confetti: .65f * energy,
                nebula: energy, aurora: energy, stardust: energy,
                accretion: energy, debris: energy, jets: energy);
        }

        private static Color Rgb(string text)
        {
            MapEffectCue.TryParseColor(text, out int rgb);
            return new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }

        private void OnValidate()
        {
            if (cues == null) cues = Array.Empty<Cue>();
            for (int i = 0; i < cues.Length; i++)
                if (cues[i] == null) cues[i] = new Cue();
            Array.Sort(cues, (left, right) => left.Beat.CompareTo(right.Beat));
        }
    }

    public readonly struct ShowFrame
    {
        public Color Primary { get; }
        public Color Secondary { get; }
        public float Energy { get; }
        public float Tunnel { get; }
        public float Rays { get; }
        public float Waves { get; }
        public float Corona { get; }
        public float Skyline { get; }
        public float Prisms { get; }
        public float Confetti { get; }
        public float Nebula { get; }
        public float Aurora { get; }
        public float Stardust { get; }
        public float Accretion { get; }
        public float Debris { get; }
        public float Jets { get; }
        public float Brightness { get; }
        public float SectionAge { get; }

        public ShowFrame(Color primary, Color secondary, float energy, float tunnel, float rays, float waves,
            float corona, float brightness, float age, float skyline = 0f, float prisms = 0f, float confetti = 0f,
            float nebula = 0f, float aurora = 0f, float stardust = 0f,
            float accretion = 0f, float debris = 0f, float jets = 0f)
        {
            Primary = primary; Secondary = secondary; Energy = energy;
            Tunnel = tunnel; Rays = rays; Waves = waves; Corona = corona; Brightness = brightness; SectionAge = age;
            Skyline = skyline; Prisms = prisms; Confetti = confetti;
            Nebula = nebula; Aurora = aurora; Stardust = stardust;
            Accretion = accretion; Debris = debris; Jets = jets;
        }

        public static ShowFrame Blend(ShowFrame from, ShowFrame to, float t, float age) => new ShowFrame(
            Color.Lerp(from.Primary, to.Primary, t), Color.Lerp(from.Secondary, to.Secondary, t),
            Mathf.Lerp(from.Energy, to.Energy, t), Mathf.Lerp(from.Tunnel, to.Tunnel, t),
            Mathf.Lerp(from.Rays, to.Rays, t), Mathf.Lerp(from.Waves, to.Waves, t),
            Mathf.Lerp(from.Corona, to.Corona, t), Mathf.Lerp(from.Brightness, to.Brightness, t), age,
            Mathf.Lerp(from.Skyline, to.Skyline, t), Mathf.Lerp(from.Prisms, to.Prisms, t),
            Mathf.Lerp(from.Confetti, to.Confetti, t), Mathf.Lerp(from.Nebula, to.Nebula, t),
            Mathf.Lerp(from.Aurora, to.Aurora, t), Mathf.Lerp(from.Stardust, to.Stardust, t),
            Mathf.Lerp(from.Accretion, to.Accretion, t), Mathf.Lerp(from.Debris, to.Debris, t),
            Mathf.Lerp(from.Jets, to.Jets, t));
    }
}
