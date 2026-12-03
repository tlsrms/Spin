using System;
using System.Collections.Generic;
using System.IO;

namespace Spin.Rhythm
{
    // Portable data only: no asset GUIDs, absolute paths, scripts or scene references.
    [Serializable]
    public sealed class SpinMapDocument
    {
        public const int CurrentVersion = 1;
        public const int MaximumNotes = 100000;
        public const int MaximumSections = 128;
        public const int MaximumSectionNameLength = 40;

        [Serializable]
        public struct Section
        {
            public float beat;
            public string name;

            public Section(float beat, string name)
            {
                this.beat = beat;
                this.name = name;
            }
        }

        public int version = CurrentVersion;
        public string id = Guid.NewGuid().ToString("N");
        public string title = "UNTITLED MAP";
        public string artist = "";
        public string description = "";
        public string audioFile = "";
        public float bpm = 120f;
        public float firstBeatOffset;
        public float beatsPerRevolution = 4f;
        public List<SpinTrack.Note> notes = new List<SpinTrack.Note>();
        public List<Section> sections = new List<Section>();
        public List<MapEffectCue> effects = new List<MapEffectCue>();

        public SpinMapDocument Copy()
        {
            var copy = (SpinMapDocument)MemberwiseClone();
            copy.notes = new List<SpinTrack.Note>(notes);
            copy.sections = sections == null ? new List<Section>() : new List<Section>(sections);
            copy.effects = effects == null ? new List<MapEffectCue>() : new List<MapEffectCue>(effects);
            return copy;
        }

        public static SpinMapDocument FromTrack(SpinTrack track) => new SpinMapDocument
        {
            title = track.DisplayName + " / EDIT",
            artist = track.Artist,
            description = track.Description,
            bpm = track.Bpm,
            firstBeatOffset = track.FirstBeatOffset,
            beatsPerRevolution = track.BeatsPerRevolution,
            notes = new List<SpinTrack.Note>(track.Notes),
            effects = new List<MapEffectCue>(track.Effects)
        };

        public double TimeAtBeat(float beat) => firstBeatOffset + beat * (60.0 / bpm);
        public float BeatAtTime(double seconds) => (float)((seconds - firstBeatOffset) * bpm / 60.0);

        public bool TryValidate(out string error)
        {
            error = null;
            if (version != CurrentVersion) error = "Unsupported map version.";
            else if (!Guid.TryParseExact(id, "N", out _)) error = "Invalid map ID.";
            else if (string.IsNullOrWhiteSpace(title) || title.Length > 120) error = "Title must contain 1–120 characters.";
            else if (artist == null || artist.Length > 200 || description == null || description.Length > 4000)
                error = "Artist or description is too long.";
            else if (!Finite(bpm) || bpm < 1f || bpm > 1000f) error = "BPM must be between 1 and 1000.";
            else if (!Finite(firstBeatOffset) || firstBeatOffset < 0f || firstBeatOffset > 1200f)
                error = "Offset must be between 0 and 1200 seconds.";
            else if (!Finite(beatsPerRevolution) || beatsPerRevolution < 1f || beatsPerRevolution > 64f)
                error = "Beats per revolution must be between 1 and 64.";
            else if (notes == null || notes.Count > MaximumNotes) error = "Map exceeds the note limit.";
            else if (!string.IsNullOrEmpty(audioFile) && (!IsAudioFileName(audioFile)))
                error = "Audio must be a WAV, OGG or MP3 file in the map folder.";
            if (error != null) return false;
            if (!MapEffectCue.TryValidate(effects, out error)) return false;

            if (sections != null)
            {
                if (sections.Count > MaximumSections)
                {
                    error = "Map exceeds the section limit.";
                    return false;
                }
                float previousBeat = -1;
                foreach (Section section in sections)
                {
                    if (!Finite(section.beat) || section.beat < 0 || section.beat <= previousBeat)
                    {
                        error = "Sections need distinct nonnegative beats in ascending order.";
                        return false;
                    }
                    if (string.IsNullOrWhiteSpace(section.name) || section.name.Length > MaximumSectionNameLength
                        || section.name.IndexOf('\r') >= 0 || section.name.IndexOf('\n') >= 0)
                    {
                        error = "Enter a section name on one line (up to 40 characters).";
                        return false;
                    }
                    previousBeat = section.beat;
                }
            }

            var occupied = new HashSet<(int, float)>();
            foreach (SpinTrack.Note note in notes)
            {
                if (!Finite(note.Beat) || note.Beat < 0 || note.Lane < 0 || note.Lane >= SpinTrack.MaxLanes
                    || !Enum.IsDefined(typeof(NoteKind), note.Kind) || !Enum.IsDefined(typeof(LaneKey), note.Key)
                    || !Finite(note.DurationBeats) || (note.Kind == NoteKind.Hold ? note.DurationBeats <= 0 : note.DurationBeats != 0)
                    || !Finite(note.Beat + note.DurationBeats))
                { error = "A note has an invalid beat, orbit, kind or duration."; return false; }
                if (!occupied.Add((note.Lane, note.Beat)))
                { error = "Only one note may start on an orbit at the same beat."; return false; }
            }
            return true;
        }

        public static bool IsAudioFileName(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 160 || value == "." || value == ".."
                || value.IndexOfAny(new[] { '/', '\\', ':', '\0' }) >= 0
                || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
            string extension = Path.GetExtension(value).ToLowerInvariant();
            return extension == ".wav" || extension == ".ogg" || extension == ".mp3";
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
