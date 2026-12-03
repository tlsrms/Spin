using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    [CreateAssetMenu(menuName = "SPIN/Track", fileName = "NewSpinTrack")]
    public sealed class SpinTrack : ScriptableObject
    {
        public const int MaxLanes = 2;
        // Timing tolerance on either side of the chart timestamp, for every track.
        public const double PerfectWindowSeconds = 30 / 1000.0;
        public const double GoodWindowSeconds = 50 / 1000.0;

        [Serializable]
        public sealed class Lane
        {
            [SerializeField] private string id;
            [SerializeField] private string firstKey = "F";
            [SerializeField] private string secondKey = "E";
            [SerializeField, Range(0.2f, 0.88f)] private float radius = 0.3f;
            [SerializeField] private Color color = Color.cyan;

            public string Id => id;
            public string FirstKey => firstKey;
            public string SecondKey => secondKey;
            public float Radius => radius;
            public Color Color => color;
            public string KeyLabel(LaneKey key) => key == LaneKey.First ? FirstKey : SecondKey;

            public Lane() { }

            public Lane(string id, string firstKey, string secondKey, float radius, Color color)
            {
                this.id = id;
                this.firstKey = firstKey;
                this.secondKey = secondKey;
                this.radius = radius;
                this.color = color;
            }
        }

        [Serializable]
        public struct Note
        {
            [SerializeField, Min(0f)] private float beat;
            [SerializeField, Min(0)] private int lane;
            [SerializeField] private NoteKind kind;
            [SerializeField] private LaneKey key;
            [SerializeField, Min(0f)] private float durationBeats;

            public float Beat => beat;
            public int Lane => lane;
            public NoteKind Kind => kind;
            // Retained chart metadata; taps and holds accept either key and chords require both.
            public LaneKey Key => key;
            public float DurationBeats => durationBeats;

            public Note(float beat, int lane, NoteKind kind = NoteKind.Tap,
                LaneKey key = LaneKey.First, float durationBeats = 0f)
            {
                this.beat = beat;
                this.lane = lane;
                this.kind = kind;
                this.key = key;
                this.durationBeats = durationBeats;
            }
        }

        [SerializeField] private string displayName = "NEON ORBIT";
        [SerializeField, TextArea(2, 5)] private string description;
        [Tooltip("Stable, unique save identifier. Keep it when renaming a track; change it when duplicating one.")]
        [SerializeField] private string progressId;
        [SerializeField] private string artist = "SPIN / Original prototype audio";
        [SerializeField] private AudioClip music;
        [SerializeField] private SpinStageShow stageShow;
        [SerializeField, Min(1f)] private float bpm = 120f;
        [SerializeField, Min(0f)] private float firstBeatOffset;
        [SerializeField, Min(1f)] private float beatsPerRevolution = 4f;
        [SerializeField, Range(1, 8)] private int countInBeats = 4;
        [SerializeField] private Lane[] lanes = Array.Empty<Lane>();
        [SerializeField] private Note[] notes = Array.Empty<Note>();
        [SerializeField] private MapEffectCue[] effects = Array.Empty<MapEffectCue>();

        public string DisplayName => displayName;
        public string Description => description;
        public string ProgressId => string.IsNullOrWhiteSpace(progressId) ? "track:" + name : progressId;
        public string Artist => artist;
        public AudioClip Music => music;
        public SpinStageShow StageShow => stageShow;
        public float Bpm => bpm;
        public float SecondsPerBeat => 60f / bpm;
        public float FirstBeatOffset => firstBeatOffset;
        public float BeatsPerRevolution => beatsPerRevolution;
        public float SecondsPerRevolution => beatsPerRevolution * SecondsPerBeat;
        public int CountInBeats => countInBeats;
        public IReadOnlyList<Lane> Lanes => lanes;
        public IReadOnlyList<Note> Notes => notes;
        public IReadOnlyList<MapEffectCue> Effects => effects ?? Array.Empty<MapEffectCue>();
        public double TimeAtBeat(float beat) => firstBeatOffset + beat * (60.0 / bpm);

        // Runtime maps use the same validation, rendering and judgement as authored assets.
        public static SpinTrack FromMap(SpinMapDocument map, AudioClip clip, SpinTrack appearance = null)
        {
            var result = CreateInstance<SpinTrack>();
            result.name = result.displayName = map.title;
            result.description = map.description;
            result.artist = map.artist;
            result.progressId = "custom:" + map.id;
            result.music = clip;
            result.bpm = map.bpm;
            result.firstBeatOffset = map.firstBeatOffset;
            result.beatsPerRevolution = map.beatsPerRevolution;
            result.notes = map.notes.ToArray();
            result.effects = map.effects == null ? Array.Empty<MapEffectCue>() : map.effects.ToArray();
            result.stageShow = appearance != null ? appearance.StageShow : null;
            if (appearance != null) result.countInBeats = appearance.countInBeats;
            result.lanes = appearance != null ? appearance.lanes : new[]
            {
                new Lane("inner", "F", "E", .48f, new Color(.12f, .74f, 1f)),
                new Lane("outer", "J", "I", .78f, new Color(1f, .48f, .16f))
            };
            return result;
        }

        public bool TryValidate(out string error, bool allowEmptyChart = false)
        {
            error = null;
            if (music == null) error = "Assign a music clip to the track.";
            else if (float.IsNaN(bpm) || float.IsInfinity(bpm) || bpm <= 0f)
                error = "BPM must be a finite positive number.";
            else if (float.IsNaN(beatsPerRevolution) || float.IsInfinity(beatsPerRevolution)
                     || beatsPerRevolution <= 0f)
                error = "Beats per revolution must be a finite positive number.";
            else if (float.IsNaN(firstBeatOffset) || float.IsInfinity(firstBeatOffset) || firstBeatOffset < 0f)
                error = "First beat offset must be a finite non-negative number.";
            else if (PerfectWindowSeconds <= 0 || GoodWindowSeconds <= PerfectWindowSeconds
                     || GoodWindowSeconds >= SecondsPerRevolution * 0.25)
                error = "Timing windows must satisfy 0 < Perfect < Good < one quarter revolution.";
            else if (lanes == null || lanes.Length != MaxLanes)
                error = "A track needs two orbits: inner F/E and outer J/I.";
            else if (notes == null || (notes.Length == 0 && !allowEmptyChart)) error = "Add at least one note.";
            if (error != null) return false;
            if (!MapEffectCue.TryValidate(Effects, out error)) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            float previousRadius = 0f;
            for (int i = 0; i < lanes.Length; i++)
            {
                Lane lane = lanes[i];
                if (lane == null || string.IsNullOrWhiteSpace(lane.Id) || !ids.Add(lane.Id)
                    || !string.Equals(lane.FirstKey, i == 0 ? "F" : "J", StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(lane.SecondKey, i == 0 ? "E" : "I", StringComparison.OrdinalIgnoreCase)
                    || float.IsNaN(lane.Radius) || float.IsInfinity(lane.Radius)
                    || lane.Radius <= previousRadius || lane.Radius > 0.88f)
                {
                    error = "Lanes need unique IDs, inner F/E and outer J/I pairs, and increasing radii in (0, 0.88].";
                    return false;
                }
                previousRadius = lane.Radius;
            }
            var occupied = new HashSet<(int, float)>();
            for (int i = 0; i < notes.Length; i++)
            {
                Note note = notes[i];
                if (note.Lane < 0 || note.Lane >= lanes.Length || float.IsNaN(note.Beat)
                    || float.IsInfinity(note.Beat) || note.Beat < 0f
                    || TimeAtBeat(note.Beat) >= music.length || !occupied.Add((note.Lane, note.Beat)))
                {
                    error = $"Note {i}: check its lane, beat, clip duration, and duplicate notes.";
                    return false;
                }
                if (!Enum.IsDefined(typeof(NoteKind), note.Kind) || !Enum.IsDefined(typeof(LaneKey), note.Key)
                    || float.IsNaN(note.DurationBeats) || float.IsInfinity(note.DurationBeats)
                    || (note.Kind == NoteKind.Hold
                        ? note.DurationBeats <= 0f
                            || note.DurationBeats * (60.0 / bpm) <= GoodWindowSeconds
                            || TimeAtBeat(note.Beat + note.DurationBeats) >= music.length
                        : note.DurationBeats != 0f))
                {
                    error = $"Note {i}: holds need a duration longer than Good; taps have no duration.";
                    return false;
                }
            }
            return CanPlayNotes(notes, 60.0 / bpm, GoodWindowSeconds, out error);
        }

        private static bool CanPlayNotes(IReadOnlyList<Note> notes, double secondsPerBeat, double goodWindow, out string error)
        {
            error = null;
            var ordered = new List<Note>(notes);
            ordered.Sort((left, right) => left.Beat.CompareTo(right.Beat));
            var reservedUntil = new double[MaxLanes, 2];
            foreach (Note note in ordered)
            {
                double start = note.Beat * secondsPerBeat - goodWindow;
                bool firstFree = reservedUntil[note.Lane, 0] == 0 || start > reservedUntil[note.Lane, 0];
                bool secondFree = reservedUntil[note.Lane, 1] == 0 || start > reservedUntil[note.Lane, 1];
                if (note.Kind == NoteKind.Chord && (!firstFree || !secondFree))
                {
                    error = "A chord needs both keys free on its orbit.";
                    return false;
                }
                if (!firstFree && !secondFree)
                {
                    error = "Leave a free input key on the orbit while its other key is held.";
                    return false;
                }
                if (note.Kind == NoteKind.Hold)
                    reservedUntil[note.Lane, firstFree ? 0 : 1] = (note.Beat + note.DurationBeats) * secondsPerBeat;
            }
            return true;
        }
    }
}
