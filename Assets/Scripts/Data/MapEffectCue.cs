using System;
using System.Collections.Generic;
using System.Globalization;

namespace Spin.Rhythm
{
    public enum StageBackdropStyle
    {
        Orbit = 0,
        PrismCity = 1,
        DawnNebula = 2,
        GravityDrive = 3,
        LunarCurrent = 4,
        PulsarRift = 5
    }

    [Serializable]
    public struct MapEffectCue
    {
        public const int MaximumCues = 128;
        private const float MaximumBeat = 20_000f; // 20 minutes at the maximum supported BPM.
        public float beat;
        public StageBackdropStyle style;
        public string primary, secondary;
        public float energy, blendBeats, zoom, flash, flashBeats;

        public static bool TryParseColor(string text, out int rgb)
        {
            rgb = 0;
            return text != null && text.Length == 7 && text[0] == '#'
                && int.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb);
        }

        public static bool TryValidate(IReadOnlyList<MapEffectCue> cues, out string error)
        {
            error = null;
            if (cues == null) return true;
            if (cues.Count > MaximumCues)
            {
                error = "Map exceeds the effect cue limit.";
                return false;
            }
            float previousBeat = -1;
            foreach (MapEffectCue cue in cues)
            {
                if (!InRange(cue.beat, 0, MaximumBeat) || cue.beat <= previousBeat)
                {
                    error = "Effect cues need distinct beats from 0 to 20,000 in ascending order.";
                    return false;
                }
                if (!Enum.IsDefined(typeof(StageBackdropStyle), cue.style)
                    || !TryParseColor(cue.primary, out _) || !TryParseColor(cue.secondary, out _))
                {
                    error = "Choose a background and enter colors as #RRGGBB.";
                    return false;
                }
                if (!InRange(cue.energy, 0, 1) || !InRange(cue.blendBeats, 0, 64)
                    || !InRange(cue.zoom, .65f, 1.2f) || !InRange(cue.flash, 0, 1)
                    || !InRange(cue.flashBeats, 0, 2) || (cue.flash > 0 && cue.flashBeats == 0))
                {
                    error = "Use energy/flash 0–1, blend 0–64 beats, zoom 0.65–1.2, and a flash length above 0 through 2 beats if enabled.";
                    return false;
                }
                previousBeat = cue.beat;
            }
            return true;
        }

        private static bool InRange(float value, float min, float max) => value >= min && value <= max;
    }
}
