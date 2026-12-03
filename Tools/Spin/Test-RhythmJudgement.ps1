# Exercise the production session in plain .NET with clock/audio test doubles.
# Does not start Unity, load Unity assemblies, or read Unity-generated folders.
param([switch]$SkipChartFiles, [string[]]$ChartFiles)
$ErrorActionPreference = 'Stop'
$spinProject = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinPaths = @(
    'Assets/Scripts/Gameplay/RhythmTypes.cs',
    'Assets/Scripts/Input/LaneKeyBindings.cs',
    'Assets/Scripts/Input/RhythmKeyboardInput.cs',
    'Assets/Scripts/Gameplay/RunStatistics.cs',
    'Assets/Scripts/Data/SpinTrack.cs',
    'Assets/Scripts/Data/SpinMapDocument.cs',
    'Assets/Scripts/Data/MapEffectCue.cs',
    'Assets/Scripts/MapEditor/MapEditHistory.cs',
    'Assets/Scripts/MapEditor/MapFileStore.cs',
    'Tools/Spin/MapEditorChecks.cs',
    'Assets/Scripts/Gameplay/OrbitKeyState.cs',
    'Assets/Scripts/Gameplay/RhythmJudgement.cs',
    'Assets/Scripts/Gameplay/RhythmSession.cs',
    'Assets/Scripts/UI/Gameplay/JudgementPalette.cs',
    'Assets/Scripts/Progress/StageProgressRecord.cs'
)
$spinSources = foreach ($spinPath in $spinPaths) {
    (Get-Content -Raw -LiteralPath (Join-Path $spinProject $spinPath)) -replace '(?m)^using [^;]+;\r?\n', ''
}
$spinHarness = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
#pragma warning disable CS0649

// Only external services are replaced; judgement, scoring and completion use production code.
namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f)
        { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color cyan => new Color(0, 1, 1);
    }
    public class ScriptableObject
    {
        public string name = "Test";
        public static T CreateInstance<T>() where T : new() => new T();
    }
    public sealed class CreateAssetMenu : Attribute { public string menuName, fileName; }
    public sealed class Min : Attribute { public Min(float value) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public class MonoBehaviour { public bool isActiveAndEnabled = true; }
    public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int value) { } }
    public sealed class Header : Attribute { public Header(string value) { } }
    public sealed class Tooltip : Attribute { public Tooltip(string value) { } }
    public sealed class TextArea : Attribute { public TextArea(int min, int max) { } }
    public sealed class SerializeField : Attribute { }
    public sealed class AudioClip
    {
        public float length = 4f;
        public int frequency = 44100, samples = 176400, channels = 2;
        public bool Readable = true;
        public bool GetData(float[] data, int offset)
        { for (int i = 0; i < data.Length; i++) data[i] = (float)Math.Sin((offset + i) * .2); return Readable; }
    }
    public static class Application { public static string persistentDataPath; }
    public static class JsonUtility
    {
        private sealed class NoteConverter : System.Text.Json.Serialization.JsonConverter<Spin.Rhythm.SpinTrack.Note>
        {
            public override Spin.Rhythm.SpinTrack.Note Read(ref System.Text.Json.Utf8JsonReader reader, Type type, System.Text.Json.JsonSerializerOptions options)
            {
                using (var json = System.Text.Json.JsonDocument.ParseValue(ref reader))
                {
                    var n = json.RootElement;
                    return new Spin.Rhythm.SpinTrack.Note(n.GetProperty("beat").GetSingle(), n.GetProperty("lane").GetInt32(),
                        (Spin.Rhythm.NoteKind)n.GetProperty("kind").GetInt32(), (Spin.Rhythm.LaneKey)n.GetProperty("key").GetInt32(),
                        n.GetProperty("durationBeats").GetSingle());
                }
            }
            public override void Write(System.Text.Json.Utf8JsonWriter writer, Spin.Rhythm.SpinTrack.Note note, System.Text.Json.JsonSerializerOptions options)
            {
                writer.WriteStartObject(); writer.WriteNumber("beat", note.Beat); writer.WriteNumber("lane", note.Lane);
                writer.WriteNumber("kind", (int)note.Kind); writer.WriteNumber("key", (int)note.Key);
                writer.WriteNumber("durationBeats", note.DurationBeats); writer.WriteEndObject();
            }
        }
        private static System.Text.Json.JsonSerializerOptions Options()
        {
            var result = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            result.Converters.Add(new NoteConverter()); return result;
        }
        public static string ToJson(object value, bool pretty = false) => System.Text.Json.JsonSerializer.Serialize(value, Options());
        public static T FromJson<T>(string json)
        {
            try { return System.Text.Json.JsonSerializer.Deserialize<T>(json, Options()); }
            catch (System.Text.Json.JsonException error) { throw new ArgumentException("Invalid JSON", error); }
        }
    }
    public sealed class AudioSource
    {
        public AudioClip clip;
        public bool loop;
        public int timeSamples;
        public void Stop() { }
        public void PlayScheduled(double time) { }
        public void PlayOneShot(AudioClip clip, float gain) { }
    }
    public struct AudioConfiguration { public int dspBufferSize; }
    public static class AudioSettings
    {
        public static double dspTime;
        public static AudioConfiguration GetConfiguration() => new AudioConfiguration { dspBufferSize = 256 };
        public static bool Reset(AudioConfiguration configuration) => true;
    }
    public static class Time { public static double realtimeSinceStartupAsDouble; }
    public static class Mathf
    {
        public static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
        public static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
        public static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
    }
    public static class PlayerPrefs
    {
        public static readonly Dictionary<string,string> Values = new Dictionary<string,string>();
        public static string GetString(string key,string fallback) => Values.TryGetValue(key,out string value) ? value : fallback;
        public static void SetString(string key,string value) => Values[key] = value;
        public static int GetInt(string key, int fallback) => fallback;
        public static void SetInt(string key, int value) { }
        public static void Save() { }
    }
    public static class Debug
    {
        public static void LogWarning(string message, object owner) { }
        public static void LogError(string message, object owner) => throw new Exception(message);
    }
}
namespace UnityEngine.Events { public sealed class UnityEvent { public void Invoke() { } } }

namespace UnityEngine.InputSystem
{
    public enum Key { None, F, E, J, I, D, K, S, L, A, Space, R, Escape }
    public enum InputActionType { Button }
    public sealed class KeyControl
    {
        public Key keyCode;
        public bool wasPressedThisFrame, isPressed;
    }
    public sealed class Keyboard
    {
        public static Keyboard current = new Keyboard();
        public readonly List<KeyControl> allKeys = new List<KeyControl>();
        public Keyboard()
        {
            foreach (Key key in Enum.GetValues(typeof(Key))) allKeys.Add(new KeyControl { keyCode = key });
        }
        public KeyControl this[Key key] => allKeys.Find(control => control.keyCode == key);
        public KeyControl escapeKey => this[Key.Escape];
        public KeyControl rKey => this[Key.R];
        public KeyControl spaceKey => this[Key.Space];
        public readonly KeyControl leftShiftKey = new KeyControl(), rightShiftKey = new KeyControl();
        public readonly KeyControl leftBracketKey = new KeyControl(), rightBracketKey = new KeyControl();
    }
    public sealed class InputAction
    {
        public struct CallbackContext { public double time; }
        public static readonly List<InputAction> Created = new List<InputAction>();
        public event Action<CallbackContext> performed;
        public event Action<CallbackContext> canceled;
        public string Binding;
        public bool Enabled;
        public InputAction(string name, InputActionType type, string binding) { Binding = binding; Created.Add(this); }
        public void Enable() => Enabled = true;
        public void Dispose() => Enabled = false;
        public void Trigger(double time) { if (Enabled) performed?.Invoke(new CallbackContext { time = time }); }
        public void Release(double time) { if (Enabled) canceled?.Invoke(new CallbackContext { time = time }); }
    }
}
namespace Spin.Rhythm
{
    public sealed class SpinStageShow { }
    public static class StageProgressStore
    {
        public static RunResult LastRun;
        public static int Completions;
        public static void RecordCompletion(SpinTrack track, RunResult result)
        { LastRun = result; Completions++; }
    }

    public static class RhythmJudgementChecks
    {
        private static int checks;
        private static void Check(bool condition, string message)
        {
            checks++;
            if (!condition) throw new Exception(message);
        }
        private static void Near(double actual, double expected, string message)
            => Check(Math.Abs(actual - expected) < .0001, message + ": " + actual);

        private static FieldInfo Field(string name) => typeof(RhythmSession).GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private static SpinTrack Track(params SpinTrack.Note[] notes)
        {
            var track = new SpinTrack();
            var inner = new SpinTrack.Lane();
            var outer = new SpinTrack.Lane();
            Set(inner, "id", "inner"); Set(inner, "firstKey", "F"); Set(inner, "secondKey", "E"); Set(inner, "radius", .48f);
            Set(inner, "color", new Color(.38f, .68f, 1f));
            Set(outer, "id", "outer"); Set(outer, "firstKey", "J"); Set(outer, "secondKey", "I"); Set(outer, "radius", .8f);
            Set(outer, "color", new Color(.95f, .73f, .38f));
            Set(track, "music", new AudioClip());
            Set(track, "lanes", new[] { inner, outer });
            Set(track, "notes", notes);
            return track;
        }

        private static RhythmSession Create(params SpinTrack.Note[] notes)
        {
            AudioSettings.dspTime = Time.realtimeSinceStartupAsDouble = 0;
            StageProgressStore.Completions = 0;
            StageProgressStore.LastRun = default;
            var session = new RhythmSession();
            Field("musicSource").SetValue(session, new AudioSource());
            Field("cueSource").SetValue(session, new AudioSource());
            Check(session.LoadTrack(Track(notes)), "Could not load fixture");
            return session;
        }
        private static void Clock(RhythmSession session, double songTime)
        {
            double anchor = (double)Field("dspAnchor").GetValue(session);
            double raw = (double)Field("rawTimeAtAnchor").GetValue(session);
            AudioSettings.dspTime = Time.realtimeSinceStartupAsDouble =
                anchor + songTime - raw + session.TimingOffsetMs / 1000.0;
        }
        private static bool Press(RhythmSession session, int lane, double songTime)
        { Clock(session, songTime); return session.PressLane(lane); }
        private static void Tick(RhythmSession session, double songTime)
        {
            Clock(session, songTime);
            typeof(RhythmSession).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(session, null);
        }
        private static void Finish(RhythmSession session)
        {
            Tick(session, session.Track.Music.length);
            Check(session.State == SessionState.Finished, "Extra judgements blocked completion");
            Check(StageProgressStore.Completions == 1, "Completion was not saved exactly once");
            Near(StageProgressStore.LastRun.accuracy, session.Accuracy, "Saved accuracy differs from HUD source");
            Check(StageProgressStore.LastRun.score == session.Score, "Saved score differs from the session.");
            Tick(session, session.Track.Music.length + 1);
            Check(StageProgressStore.Completions == 1, "Completion repeated");
        }

        public static string Execute()
        {
            IgnoredInputsAndChords();
            TimingBoundariesAndMisses();
            AccuracyAndColors();
            ScoringAndClearThreshold();
            LifecycleAndTimestamps();
            PlaytestsDoNotSave();
            EditorPreviewUsesGameplayJudgement();
            SeparatedJudgementAndStatistics();
            FixedKeysAndHolds();
            HoldsUsePressedKey();
            KeyboardOrbitRouting();
            SameOrbitCombinations();
            SameOrbitChordNotes();
            NoteDataValidation();
            return "PASS: " + checks + " checks for tap, hold and chord judgement, four-key orbits, scoring, timing, validation and lifecycle.";
        }

        private static void SameOrbitChordNotes()
        {
            foreach (int lane in new[] { 0, 1 })
            foreach (LaneKey first in new[] { LaneKey.First, LaneKey.Second })
            {
                LaneKey second = OrbitKeyState.Other(first);
                var judgement = new RhythmJudgement();
                SpinTrack track = Track(new SpinTrack.Note(2, lane, NoteKind.Chord));
                Check(track.TryValidate(out _), "A same-orbit chord must be valid.");
                judgement.LoadTrack(track);
                Check(judgement.PressKey(lane, first, .99) && judgement.Statistics.Score == 0,
                    "The first key by itself cannot score a chord.");
                Check(judgement.PressKey(lane, second, 1.02) && judgement.Statistics.Score == 100
                    && judgement.Statistics.ResolvedNotes == 1, "Both keys must resolve one chord in either order.");

                judgement.ResetRun();
                judgement.PressKey(lane, first, .952);
                judgement.PressKey(lane, second, 1.041);
                judgement.ExpireNotes(1.1);
                Check(judgement.Statistics.GradeCount(HitGrade.Miss) == 1, "Widely separated keys cannot score a chord.");

                judgement.ResetRun();
                Pulse(judgement, lane, first, .99);
                judgement.PressKey(lane, second, 1.01);
                judgement.ExpireNotes(1.1);
                Check(judgement.Statistics.GradeCount(HitGrade.Miss) == 1, "A released key cannot be reused for a chord.");

                judgement.ResetRun();
                judgement.PressKey(lane, first, .966);
                judgement.PressKey(lane, second, .99);
                Check(judgement.Statistics.Score == 50, "The less accurate chord edge determines the grade.");

                judgement.ResetRun();
                judgement.PressKey(lane, first, 1);
                judgement.SuspendInputs();
                judgement.PressKey(lane, second, 1);
                Check(judgement.Statistics.Score == 0, "Suspending input must discard a partial chord.");

                judgement.ResetRun();
                judgement.AdvanceAutoplay(1.1, null);
                Check(judgement.IsResolved && judgement.Statistics.Score == 100, "Autoplay must play both chord keys.");

                var hold = new SpinTrack.Note(1, lane, NoteKind.Hold, durationBeats: 2);
                Check(!Track(hold, new SpinTrack.Note(2, lane, NoteKind.Chord)).TryValidate(out _),
                    "A chord cannot share an orbit with a hold.");
                Check(Track(hold, new SpinTrack.Note(2, 1 - lane, NoteKind.Chord)).TryValidate(out _),
                    "A hold can coexist with a chord on the opposite orbit.");
            }
        }

        private static void EditorPreviewUsesGameplayJudgement()
        {
            var session = Create(new SpinTrack.Note(1, 0), new SpinTrack.Note(2, 0, NoteKind.Hold, LaneKey.First, 2),
                new SpinTrack.Note(3, 0), new SpinTrack.Note(4.5f, 1));
            session.SaveCompletion = false;
            int feedback = 0;
            session.Judged += _ => feedback++;
            session.SetEditorPreviewPosition(1.25, automatic: true);
            Near(session.RawSongTime, 1.25, "The paused preview must use the editor cursor");
            Check(session.Notes[0].State == NoteState.Hit && session.Notes[1].State == NoteState.Holding && feedback == 0,
                "Scrubbing must reconstruct an active hold without replaying past effects.");
            session.Resume();
            Tick(session, 1.51);
            Check(feedback == 1 && session.Notes[2].State == NoteState.Hit && session.Notes[1].State == NoteState.Holding,
                "Autoplay must use the free key on an occupied orbit and publish real hit feedback.");
            session.Pause();
            session.Resume();
            Tick(session, 2.5);
            Check(feedback == 3 && session.Score == 400, "Autoplay must finish holds and the other orbit after resuming.");
            Tick(session, 4.1);
            Check(session.State == SessionState.Finished && StageProgressStore.Completions == 0,
                "Editor preview must finish without recording campaign progress.");
            session.SetEditorPreviewPosition(1.75, automatic: false);
            Check(session.Notes.Count == 1 && session.Score == 0, "Fullscreen entry must discard notes before the start position.");
            session.Resume();
            Tick(session, 2.24);
            Check(session.Notes[0].State == NoteState.Pending, "Fullscreen must wait for the player's input.");
            Check(Press(session, 1, 2.25), "Fullscreen preview must accept the actual lane input.");
            session.StartRun();
            Check(session.State == SessionState.CountIn && session.Notes.Count == 4, "Restart must restore the full chart and count-in.");
            var empty = Track();
            Check(!empty.TryValidate(out _) && session.LoadTrack(empty, allowEmptyChart: true),
                "Drafts may preview without notes while normal stage validation still requires a chart.");
        }

        private static List<SpinTrack.Note> ReadNotes(string text)
        {
            var notes = new List<SpinTrack.Note>();
            foreach (Match match in Regex.Matches(text,
                @"(?m)^  - beat: ([^\r\n]+)\r?\n    lane: (\d+)\r?\n((?:    [^\r\n]+\r?\n)*)"))
            {
                string fields = match.Groups[3].Value;
                float beat = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                int lane = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                Match kind = Regex.Match(fields, @"kind: (\d+)");
                Match key = Regex.Match(fields, @"key: (\d+)");
                Match duration = Regex.Match(fields, @"durationBeats: ([\d.]+)");
                notes.Add(new SpinTrack.Note(beat, lane,
                    kind.Success ? (NoteKind)int.Parse(kind.Groups[1].Value) : NoteKind.Tap,
                    key.Success ? (LaneKey)int.Parse(key.Groups[1].Value) : LaneKey.First,
                    duration.Success ? float.Parse(duration.Groups[1].Value, CultureInfo.InvariantCulture) : 0f));
            }
            return notes;
        }

        public static string CheckChart(string text)
        {
            List<SpinTrack.Note> notes=ReadNotes(text);
            SpinTrack track=Track(notes.ToArray());
            Set(track,"bpm",float.Parse(Regex.Match(text,@"(?m)^  bpm: ([\d.]+)").Groups[1].Value,CultureInfo.InvariantCulture));
            Match offset = Regex.Match(text, @"(?m)^  firstBeatOffset: ([\d.]+)");
            if (offset.Success) Set(track, "firstBeatOffset", float.Parse(offset.Groups[1].Value, CultureInfo.InvariantCulture));
            track.Music.length=1000;
            Check(track.TryValidate(out string error),"Serialized orbit chart is invalid: "+error);
            foreach(LaneKey preferred in new[] {LaneKey.First,LaneKey.Second})
            {
                var judgement=new RhythmJudgement(); judgement.LoadTrack(track);
                var busy=new double[2,2];
                var edges=new List<(double time,int lane,LaneKey key,bool press)>();
                foreach(ScheduledNote note in judgement.Notes)
                {
                    if (note.Kind == NoteKind.Chord)
                    {
                        foreach (LaneKey chordKey in new[] { preferred, OrbitKeyState.Other(preferred) })
                        {
                            edges.Add((note.Time,note.Lane,chordKey,true));
                            edges.Add((note.Time+.001,note.Lane,chordKey,false));
                        }
                        continue;
                    }
                    double openUntil = note.Time - SpinTrack.GoodWindowSeconds;
                    LaneKey key=busy[note.Lane,(int)preferred]>openUntil ? OrbitKeyState.Other(preferred) : preferred;
                    Check(busy[note.Lane,(int)key]<openUntil || busy[note.Lane,(int)key]==0,"Both orbit keys are occupied");
                    edges.Add((note.Time,note.Lane,key,true));
                    edges.Add((note.Kind==NoteKind.Hold ? note.EndTime : note.Time+.001,note.Lane,key,false));
                    if(note.Kind==NoteKind.Hold) busy[note.Lane,(int)key]=note.EndTime;
                }
                edges.Sort((a,b)=>a.time!=b.time ? a.time.CompareTo(b.time) : b.press.CompareTo(a.press));
                foreach(var edge in edges)
                {
                    judgement.ExpireNotes(edge.time);
                    if(edge.press) Check(judgement.PressKey(edge.lane,edge.key,edge.time),"Orbit input failed at "+edge.time);
                    else judgement.ReleaseKey(edge.lane,edge.key,edge.time);
                }
                judgement.ExpireNotes(1000);
                Check(judgement.IsResolved && judgement.Statistics.Score==notes.Count*100
                    && judgement.Statistics.GradeCount(HitGrade.Miss)==0,"Orbit chart did not clear with either key");
            }
            if (notes.Exists(note => note.Kind == NoteKind.Chord))
            {
                var autoplay = new RhythmJudgement(); autoplay.LoadTrack(track);
                autoplay.AdvanceAutoplay(1000, null);
                Check(autoplay.IsResolved && autoplay.Statistics.Score == notes.Count * 100,
                    "Autoplay must resolve all taps, holds and chords.");
            }
            return "PASS: "+notes.Count+" notes / both physical-key variants fully clear.";
        }

        private static bool Pulse(RhythmJudgement judgement, int lane, LaneKey key, double time)
        {
            bool accepted = judgement.PressKey(lane, key, time);
            judgement.ReleaseKey(lane, key, time);
            return accepted;
        }

        private static void SameOrbitCombinations()
        {
            foreach(int lane in new[] {0,1})
            foreach(LaneKey key in new[] {LaneKey.First,LaneKey.Second})
            {
                var judgement=new RhythmJudgement();
                judgement.LoadTrack(Track(new SpinTrack.Note(2,lane,key:OrbitKeyState.Other(key))));
                Check(!Pulse(judgement,1-lane,key,1),"The other orbit hit a visible note");
                Check(Pulse(judgement,lane,key,1) && judgement.IsResolved && judgement.Statistics.Score==100,
                    "A hidden per-note key blocked the other valid orbit key");
                Check(!Track(new SpinTrack.Note(2,lane),new SpinTrack.Note(2,lane,key:LaneKey.Second)).TryValidate(out _),
                    "Two invisible judgements were allowed on a single circle");
            }
            foreach (int lane in new[] { 0, 1 })
            {
                var track = Track(new SpinTrack.Note(1, lane, NoteKind.Hold, durationBeats: 4),
                    new SpinTrack.Note(2, lane, key: LaneKey.Second),
                    new SpinTrack.Note(3, lane, key: LaneKey.Second),
                    new SpinTrack.Note(4, lane, key: LaneKey.Second));
                Check(track.TryValidate(out string error), "Hold with repeated auxiliary taps was rejected: " + error);
                var judgement = new RhythmJudgement(); judgement.LoadTrack(track);
                Check(judgement.PressKey(lane, LaneKey.First, .5), "Hold head failed");
                foreach (double time in new[] { 1.0, 1.5, 2.0 })
                {
                    Check(Pulse(judgement, lane, LaneKey.Second, time), "Auxiliary tap was blocked by the hold");
                    Check(judgement.Notes[0].State == NoteState.Holding, "Auxiliary release broke the held primary");
                }
                judgement.ReleaseKey(lane, LaneKey.First, 2.5);
                Check(judgement.IsResolved && judgement.Statistics.Score == 400, "Hold-and-tap phrase did not fully clear");
                judgement.ResetRun(); judgement.PressKey(lane, LaneKey.First, .5);
                judgement.ExpireNotes(1.051);
                Check(judgement.Statistics.GradeCount(HitGrade.Miss) == 1 && judgement.Notes[0].State == NoteState.Holding,
                    "An auxiliary miss must expire immediately while the hold continues");
                Check(Pulse(judgement, lane, LaneKey.Second, 1.5) && Pulse(judgement, lane, LaneKey.Second, 2), "Later auxiliary taps were blocked after a miss");
                judgement.ReleaseKey(lane, LaneKey.First, 2.5);
                Check(judgement.IsResolved && judgement.Statistics.Score == 300, "Auxiliary miss incorrectly damaged the hold");
                judgement.ResetRun(); judgement.PressKey(lane, LaneKey.First, .5);
                Pulse(judgement, lane, LaneKey.Second, 1); judgement.ReleaseKey(lane, LaneKey.First, 1.25);
                Check(judgement.Notes[0].State == NoteState.Missed && judgement.Statistics.Score == 100,
                    "Early primary release must miss the hold without undoing an auxiliary hit");
                Check(Pulse(judgement, lane, LaneKey.Second, 1.5), "An early hold release blocked later taps");
                Check(!Track(new SpinTrack.Note(2, lane),new SpinTrack.Note(2, lane)).TryValidate(out _), "Duplicate same-key note was accepted");
                }
        }

        private static void FixedKeysAndHolds()
        {
            foreach (int lane in new[] {0,1})
            foreach (LaneKey key in new[] {LaneKey.First,LaneKey.Second})
            {
                LaneKey other = OrbitKeyState.Other(key);
                var judgement = new RhythmJudgement();
                var track = Track(new SpinTrack.Note(2,lane,NoteKind.Hold,key,2),
                    new SpinTrack.Note(2.5f,lane,NoteKind.Hold,other,.5f),
                    new SpinTrack.Note(3.5f,lane,key:other),
                    new SpinTrack.Note(5,lane,key:key));
                Check(track.TryValidate(out string error), "Independent holds were rejected: " + error);
                judgement.LoadTrack(track);
                Check(judgement.PressKey(lane,key,1) && judgement.PressKey(lane,other,1.25), "Two fixed keys could not hold together");
                judgement.ExpireNotes(1.5); judgement.ReleaseKey(lane,other,1.5);
                Check(Pulse(judgement,lane,other,1.75), "Other-key tap was blocked by a hold");
                Check(judgement.Notes[0].State == NoteState.Holding || judgement.Notes[1].State == NoteState.Holding,
                    "Other-key tap or release broke a hold");
                judgement.ExpireNotes(2); judgement.ReleaseKey(lane,key,2);
                Check(Pulse(judgement,lane,key,2.5) && judgement.IsResolved && judgement.Statistics.Score == 400,
                    "Fixed-key chart changed bindings, scoring or hold completion");
                judgement.ResetRun(); judgement.ExpireNotes(1.6);
                Check(Pulse(judgement,lane,other,2.5), "A miss blocked another valid orbit key");
            }
            var session = Create(new SpinTrack.Note(2,1,NoteKind.Hold,LaneKey.Second,2));
            session.StartRun(); Clock(session,1); Check(session.PressKey(1,LaneKey.Second), "Hold did not start");
            Clock(session,1.2); session.Pause(); session.Resume(); Clock(session,1.3);
            Check(session.PressKey(1,LaneKey.Second), "Paused hold did not accept the same fixed key");
            Tick(session,2); Check(session.Score == 100, "Resumed hold lost its score");
        }

        private static void HoldsUsePressedKey()
        {
            foreach (int lane in new[] { 0, 1 })
            foreach (LaneKey key in new[] { LaneKey.First, LaneKey.Second })
            foreach (bool earlyRelease in new[] { false, true })
            {
                var judgement = new RhythmJudgement();
                judgement.LoadTrack(Track(
                    new SpinTrack.Note(2, lane, NoteKind.Hold, OrbitKeyState.Other(key), 2),
                    new SpinTrack.Note(5, lane)));
                var results = new List<HitResult>();
                judgement.Judged += results.Add;
                Check(judgement.PressKey(lane, key, 1), "Either orbit key must start a hold");
                judgement.ReleaseKey(lane, key, earlyRelease ? 1.25 : 2);
                judgement.ExpireNotes(2.1);
                Check(results.Count == 1 && results[0].Key == key
                    && results[0].Grade == (earlyRelease ? HitGrade.Miss : HitGrade.Perfect),
                    "A hold resolved repeatedly or lost its physical input key");
                Check(Pulse(judgement, lane, key, 2.5), "A finished hold blocked its physical key");
                Check(judgement.IsResolved && results.Count == 2
                    && judgement.Statistics.Score == (earlyRelease ? 100 : 200),
                    "A finished hold changed later scoring or completion");
            }
            foreach (int lane in new[] { 0, 1 })
            foreach (LaneKey key in new[] { LaneKey.First, LaneKey.Second })
            {
                var session = Create(new SpinTrack.Note(2, lane, NoteKind.Hold, OrbitKeyState.Other(key), 2),
                    new SpinTrack.Note(5, lane));
                session.StartRun(); Clock(session, 1);
                Check(session.PressKey(lane, key), "Hold did not accept a key different from its metadata");
                Clock(session, 1.2); session.Pause(); session.Resume(); Clock(session, 1.3);
                Check(session.PressKey(lane, key), "Resumed hold lost its actual pressed key");
                Tick(session, 2); session.ReleaseKey(lane, key);
                Clock(session, 2.5);
                Check(session.PressKey(lane, key) && session.Score == 200,
                    "Resumed hold blocked the following note on its physical key");
                Finish(session);
            }
        }

        private static void NoteDataValidation()
        {
            SpinTrack track = Track(new SpinTrack.Note(2,0));
            Check(track.TryValidate(out _), "Fixed tap data stopped validating");
            Check(track.Lanes[0].FirstKey == "F" && track.Lanes[0].SecondKey == "E"
                && track.Lanes[1].FirstKey == "J" && track.Lanes[1].SecondKey == "I", "Fixed orbit labels changed");
            Set(track.Lanes[0], "color", new Color(.38f, .68f, 1f));
            Set(track.Lanes[1], "color", new Color(.95f, .73f, .38f));
            Check(track.Lanes[0].Color.b > track.Lanes[0].Color.r, "Inner F/E orbit must be blue");
            Check(track.Lanes[1].Color.r > track.Lanes[1].Color.b, "Outer J/I orbit must be orange");
            foreach (SpinTrack.Note invalid in new[] {
                new SpinTrack.Note(2,0,NoteKind.Hold), new SpinTrack.Note(2,0,NoteKind.Hold,durationBeats:.01f),
                new SpinTrack.Note(2,0,NoteKind.Hold,durationBeats:float.NaN),
                new SpinTrack.Note(2,0,NoteKind.Hold,durationBeats:6),
                new SpinTrack.Note(2,0,(NoteKind)99), new SpinTrack.Note(2,0,key:(LaneKey)99) })
                Check(!Track(invalid).TryValidate(out _), "Invalid note data was accepted");
            Check(Track(new SpinTrack.Note(2,0,NoteKind.Hold,durationBeats:2),new SpinTrack.Note(3,0)).TryValidate(out _),
                "A hidden finger assignment blocked a playable hold-plus-tap");
            Check(!Track(new SpinTrack.Note(1,0,NoteKind.Hold,durationBeats:4),
                new SpinTrack.Note(2,0,NoteKind.Hold,durationBeats:3),new SpinTrack.Note(3,0)).TryValidate(out _),
                "Tap was allowed while both physical keys must remain held");
            Check(Track(new SpinTrack.Note(2,0,NoteKind.Hold,durationBeats:2),new SpinTrack.Note(3,0,key:LaneKey.Second)).TryValidate(out _),
                "Other fixed key was blocked by a hold");
            Set(track.Lanes[1],"secondKey","E"); Check(!track.TryValidate(out _), "Wrong key pair was accepted");
        }

        private static void KeyboardOrbitRouting()
        {
            foreach(int lane in new[] {0,1})
            foreach(LaneKey physical in new[] {LaneKey.First,LaneKey.Second})
            {
                var session=Create(new SpinTrack.Note(2,lane,key:OrbitKeyState.Other(physical)));
                var input=new RhythmKeyboardInput(); Set(input,"session",session);
                InputAction.Created.Clear();
                var enable=typeof(RhythmKeyboardInput).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic);
                var disable=typeof(RhythmKeyboardInput).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic);
                enable.Invoke(input,null); session.StartRun();
                Clock(session,1.04);
                double timestamp=Time.realtimeSinceStartupAsDouble-.04;
                InputAction.Created[(1-lane)*2+(int)physical].Trigger(timestamp);
                InputAction.Created[(1-lane)*2+(int)physical].Release(timestamp);
                Check(session.Score==0,"Physical keyboard input crossed orbit boundaries");
                InputAction action=InputAction.Created[lane*2+(int)physical];
                string expected=new[] {"f","e","j","i"}[lane*2+(int)physical];
                Check(action.Binding=="<Keyboard>/"+expected,"Wrong physical key was bound to the orbit");
                action.Trigger(timestamp); action.Release(timestamp);
                Check(session.Score==100 && session.JudgementHistory[0].Grade==HitGrade.Perfect
                    && session.JudgementHistory[0].Key==physical,"InputAction timestamp/key did not match visible orbit judgement");
                disable.Invoke(input,null);
            }
        }

        private static void SeparatedJudgementAndStatistics()
        {
            var statistics = new RunStatistics();
            statistics.Register(new HitResult(0, HitGrade.Perfect, 0, 1));
            HitResult legacy = statistics.Register(new HitResult(1, HitGrade.Great, .02, 1));
            Near(statistics.Accuracy, 85, "Legacy Great accuracy changed during separation");
            Near(legacy.AccuracyDelta, -15, "Statistics did not include the new judgement in its denominator");
            Check(statistics.Score == 150 && statistics.Combo == 2 && statistics.MaxCombo == 2,
                "Legacy grade scoring or combo changed");
            RunResult snapshot = statistics.Snapshot("snapshot", 4);
            statistics.Register(new HitResult(0, HitGrade.Miss, double.NaN, 2));
            Check(snapshot.score == 150 && snapshot.miss == 0 && snapshot.totalNotes == 4,
                "A statistics snapshot changed with later results");
            Check(statistics.Combo == 0 && statistics.MaxCombo == 2 && statistics.History.Count == 3,
                "A miss did not preserve max combo and history");
            statistics.Reset();
            Check(statistics.History.Count == 0 && statistics.Score == 0 && statistics.GradeCount(HitGrade.Great) == 0,
                "Statistics retained a previous run");
            Near(statistics.Accuracy, 100, "Empty statistics accuracy changed");

            var judgement = new RhythmJudgement();
            int events = 0;
            judgement.Judged += result =>
            {
                events++;
                Check(judgement.Statistics.History.Count == events, "Judged fired before updating statistics");
            };
            judgement.LoadTrack(Track(new SpinTrack.Note(4, 1), new SpinTrack.Note(2, 0)));
            Check(judgement.Notes[0].Time == 1 && !judgement.IsResolved, "Chart preparation lost timing order");
            foreach (double time in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Check(!judgement.PressLane(0, time), "Non-finite input resolved a note");
                judgement.ExpireNotes(time);
            }
            Check(events == 0 && !judgement.PressLane(-1, 1) && !judgement.PressLane(2, 1),
                "Invalid lane or time emitted a judgement");
            Check(judgement.PressLane(0, 1), "Standalone judgement rejected a valid hit");
            judgement.ExpireNotes(3);
            Check(judgement.IsResolved && events == 2 && judgement.Statistics.Score == 100,
                "Standalone expiry did not finish exactly the chart notes");
            judgement.ResetRun();
            Check(!judgement.IsResolved && judgement.Statistics.History.Count == 0
                && judgement.Notes[0].State == NoteState.Pending && judgement.Notes[1].State == NoteState.Pending,
                "Restart retained note states or statistics");
            judgement.Clear();
            Check(judgement.Notes.Count == 0 && judgement.LaneCount == 0 && judgement.Statistics.Score == 0,
                "Clearing an invalid/replaced chart retained state");
        }

        private static void IgnoredInputsAndChords()
        {
            var session = Create(new SpinTrack.Note(2, 0), new SpinTrack.Note(2, 1), new SpinTrack.Note(4, 0));
            session.StartRun();
            int events = 0, presses = 0;
            session.Judged += result => events++;
            session.LanePressed += lane => presses++;
            for (int i = 0; i < 100; i++) Press(session, 0, .1 + i * .008);
            Check(!Press(session, 0, .94999), "Early input accepted");
            Check(events == 0 && session.JudgementHistory.Count == 0 && presses == 101,
                "Ignored input must animate the key without emitting judgements");
            Check(session.Notes[0].State == NoteState.Pending && session.Score == 0, "Early input consumed a note");
            Near(session.Accuracy, 100, "Ignored inputs reduced accuracy");
            Check(Press(session, 0, 1) && Press(session, 1, 1), "F/J chord rejected");
            Check(!Press(session, 1, 1), "Duplicate input accepted");
            for (int i = 0; i < 100; i++) Press(session, 1, 1.2 + i * .005);
            Check(events == 2 && session.Combo == 2 && session.Score == 200, "Empty input changed stats");
            Check(!Press(session, 1, 2), "Wrong lane accepted");
            Check(session.Notes[2].State == NoteState.Pending, "Wrong lane consumed correct note");
            Check(Press(session, 0, 2.04), "Good after wrong lane rejected");
            Near(session.Accuracy, 250.0 / 3, "Two Perfect and one Good must give 83.33 percent");
            Finish(session);
            Check(session.JudgementHistory.Count == 3 && session.GetResult().miss == 0,
                "Empty/duplicate inputs appeared in results");
        }

        private static void TimingBoundariesAndMisses()
        {
            foreach (double offset in new[] { -.05, -.03001, -.03, 0, .03, .03001, .05 })
            {
                var session = Create(new SpinTrack.Note(2, 0));
                session.StartRun();
                Check(Press(session, 0, 1 + offset), "Valid boundary rejected: " + offset);
                HitGrade expected = Math.Abs(offset) <= .0300001 ? HitGrade.Perfect : HitGrade.Good;
                HitResult result = session.JudgementHistory[0];
                Check(result.Grade == expected && result.HasTimingError, "Wrong successful grade");
                Near(result.ErrorSeconds, offset, "Signed offset lost");
                Near(result.FeedbackTime, 1, "Feedback moved away from chart note");
                Finish(session);
                Check(session.JudgementHistory.Count == 1, "Hit judged twice");
            }
            foreach (double offset in new[] { -.05001, -.075, -.1, -.15 })
            {
                var session = Create(new SpinTrack.Note(2, 0));
                session.StartRun();
                Check(!Press(session, 0, 1 + offset), "Early miss margin still accepts input");
                Check(session.JudgementHistory.Count == 0 && session.Notes[0].State == NoteState.Pending,
                    "Early input must leave the note available without feedback");
                Check(Press(session, 0, 1), "Recovery hit rejected");
                Near(session.Accuracy, 100, "Early input affected recovery accuracy");
            }
            foreach (double delay in new[] { .05001, .075, .1, .15, .4 })
            {
                var session = Create(new SpinTrack.Note(2, 0));
                session.StartRun();
                Tick(session, 1.05);
                Check(session.Notes[0].State == NoteState.Pending, "Good boundary expired too soon");
                Check(!Press(session, 0, 1 + delay), "Late input scored");
                Check(session.JudgementHistory.Count == 1 && session.GradeCount(HitGrade.Miss) == 1,
                    "Late input added a second miss beyond note expiry");
                HitResult miss = session.JudgementHistory[0];
                Check(!miss.HasTimingError && miss.Grade == HitGrade.Miss, "Miss fabricated an input offset");
                Near(miss.NoteTime, 1, "Miss lost its chart note");
                Near(miss.FeedbackTime, 1, "Miss appeared at empty input position");
                Near(miss.AccuracyDelta, -100, "Miss delta");
                Press(session, 0, 1 + delay + .01);
                Finish(session);
                Check(session.JudgementHistory.Count == 1, "Missed note judged twice");
            }
            SpinTrack fastTrack = Track(new SpinTrack.Note(2, 0));
            Set(fastTrack, "bpm", 230f);
            var fast = new RhythmJudgement();
            fast.LoadTrack(fastTrack);
            double fastNoteTime = fastTrack.TimeAtBeat(2);
            foreach (var (offset, expected) in new[] { (.03, HitGrade.Perfect), (.03001, HitGrade.Good),
                (.05, HitGrade.Good), (.05001, HitGrade.Miss) })
            {
                fast.ResetRun();
                Pulse(fast, 0, LaneKey.First, fastNoteTime + offset);
                Check(fast.Statistics.GradeCount(expected) == 1, "Unexpected timing boundary at 230 BPM");
            }

            var nearest = Create(new SpinTrack.Note(2, 0), new SpinTrack.Note(2.08f, 0));
            nearest.StartRun();
            Check(Press(nearest, 0, 1.04), "Overlapping windows rejected closest note");
            Check(nearest.Notes[0].State == NoteState.Pending && nearest.Notes[1].State == NoteState.Hit,
                "Closest pending note was not selected");
            Tick(nearest, 1.05001);
            Check(nearest.GradeCount(HitGrade.Miss) == 1 && nearest.JudgementHistory.Count == 2, "Older note expiry missing");
        }

        private static void AccuracyAndColors()
        {
            var session = Create(new SpinTrack.Note(2, 0), new SpinTrack.Note(2, 1),
                new SpinTrack.Note(4, 0), new SpinTrack.Note(6, 1));
            session.StartRun();
            float previous = 100;
            session.Judged += result =>
            {
                Near(result.AccuracyDelta, session.Accuracy - previous, "Per-event delta is stale");
                previous = session.Accuracy;
            };
            Press(session, 0, 1.04);
            Near(session.JudgementHistory[0].AccuracyDelta, -50, "First Good delta");
            Press(session, 1, 1.04);
            Near(session.JudgementHistory[1].AccuracyDelta, 0, "Same-frame chord delta");
            Press(session, 0, 2);
            Near(session.JudgementHistory[2].AccuracyDelta, 50.0 / 3, "Recovery Perfect delta");
            Press(session, 0, 2.4);
            Check(session.JudgementHistory.Count == 3, "Empty input generated an accuracy event");
            Tick(session, 3.05001);
            Near(session.JudgementHistory[3].AccuracyDelta, -50.0 / 3, "Missed note delta");
            Near(session.Accuracy, 50, "Two Good, one Perfect and one Miss must give 50 percent");
            Check(session.Score == 200 && session.Combo == 0 && session.MaxCombo == 3, "Score/combo changed");
            Finish(session);

            session = Create(new SpinTrack.Note(2, 0), new SpinTrack.Note(4, 1), new SpinTrack.Note(6, 0));
            session.StartRun();
            Press(session, 0, 1.04); Press(session, 1, 2.04); Press(session, 0, 3.04);
            Near(session.Accuracy, 50, "All-Good run must be exactly 50 percent");
            Finish(session);
            Check(!StageProgressRecord.IsConquest(session.GetResult()), "All-Good run must stay below the 70 percent boundary");
            session.StartRun();
            Press(session, 0, 1);
            Near(session.JudgementHistory[0].AccuracyDelta, 0, "Restart retained old accuracy for delta");

            var afk = Create(new SpinTrack.Note(2, 0), new SpinTrack.Note(4, 1));
            afk.StartRun();
            Finish(afk);
            Check(afk.JudgementHistory.Count == 2 && afk.GradeCount(HitGrade.Miss) == 2, "AFK misses changed");
            Near(afk.Accuracy, 0, "AFK accuracy");
            Check(!StageProgressRecord.IsConquest(afk.GetResult()), "AFK run conquered");
            Color green = JudgementPalette.For(new HitResult(0, HitGrade.Perfect, 0, 1));
            Color white = JudgementPalette.For(new HitResult(0, HitGrade.Good, .04, 1));
            Color red = JudgementPalette.For(new HitResult(0, HitGrade.Miss, double.NaN, 1));
            Check(green.g > .9f && green.g > green.b && green.b > green.r, "Perfect must be green");
            Check(white.r > .9f && white.g > .9f && white.b > .9f, "Good must be white");
            Check(red.r > .9f && red.g < .4f && red.b < .4f, "Missed note must be red");
        }

        private static void ScoringAndClearThreshold()
        {
            foreach (var sample in new (int perfect, int good, bool clear)[] { (7, 0, false), (8, 0, true),
                (5, 5, true), (4, 6, false), (3, 7, false), (0, 10, false), (0, 0, false), (10, 0, true) })
            {
                var notes = new SpinTrack.Note[10];
                for (int index = 0; index < notes.Length; index++) notes[index] = new SpinTrack.Note(1f + index * .5f, index % 2);
                var session = Create(notes);
                session.StartRun();
                Check(session.Score == 0 && session.GetResult().MaximumScore == 1000, "Score must start at zero with a fixed chart maximum.");
                for (int index = 0; index < sample.perfect + sample.good; index++)
                {
                    bool perfect = index < sample.perfect;
                    double time = session.Track.TimeAtBeat(notes[index].Beat) + (perfect ? 0 : .04);
                    int before = session.Score;
                    Check(Press(session, notes[index].Lane, time), "Scoring fixture missed a scheduled note.");
                    int points = perfect ? 100 : 50;
                    Check(session.Score - before == points && session.JudgementHistory[index].ScoreDelta == points,
                        "The session and per-hit score feedback disagree.");
                    Check(session.GetResult().MaximumScore == 1000, "Unjudged notes changed the chart maximum.");
                }
                int expected = sample.perfect * 100 + sample.good * 50;
                Finish(session);
                Check(session.Score == expected && session.GetResult().MaximumScore == 1000, "Misses reduced score or changed the chart maximum.");
                Check(StageProgressRecord.IsConquest(session.GetResult()) == sample.clear, "Wrong score-based clear at " + expected + "/1000.");
                Near(session.Accuracy, expected / 10.0, "Final accuracy was not retained independently.");
            }
        }

        private static void LifecycleAndTimestamps()
        {
            var session = Create(new SpinTrack.Note(2, 0));
            Check(!session.PressLane(0) && session.JudgementHistory.Count == 0, "Ready input judged");
            session.StartRun();
            Press(session, 0, -.5);
            Check(session.JudgementHistory.Count == 0, "Count-in input judged");
            Check(!session.PressLane(-1) && !session.PressLane(2), "Invalid lane accepted");
            Check(!session.PressLaneAtInputTime(0, double.NaN)
                && !session.PressLaneAtInputTime(0, double.PositiveInfinity)
                && !session.PressLaneAtInputTime(0, -1), "Invalid/stale timestamp accepted");
            session.Pause();
            Check(!session.PressLane(0) && session.JudgementHistory.Count == 0, "Paused input judged");
            session.Resume();
            Clock(session, 1.1);
            Check(session.PressLaneAtInputTime(0, Time.realtimeSinceStartupAsDouble - .1), "Input judged by frame time");
            Near(session.Accuracy, 100, "Timestamped perfect lost accuracy");
            Press(session, 0, 1.5);
            Finish(session);
            Check(!session.PressLane(0) && session.JudgementHistory.Count == 1, "Finished input judged");
            session.StartRun();
            Check(session.JudgementHistory.Count == 0 && session.Score == 0 && session.Combo == 0
                && session.MaxCombo == 0 && session.GradeCount(HitGrade.Miss) == 0, "Restart retained results");
            Near(session.Accuracy, 100, "Restart accuracy");
            Check(session.Notes[0].State == NoteState.Pending, "Restart did not reset note");
            Clock(session, .5);
            Check(!session.PressLaneAtInputTime(0, Time.realtimeSinceStartupAsDouble - .1)
                && session.JudgementHistory.Count == 0, "Timestamped empty input judged");
            session = Create(new SpinTrack.Note(0, 0));
            session.StartRun();
            Check(!Press(session, 0, -.1) && session.JudgementHistory.Count == 0, "Early count-in input judged");
            Check(Press(session, 0, -.02), "Valid early first note rejected");
            Near(session.Accuracy, 100, "Early first-note accuracy");
        }

        private static void PlaytestsDoNotSave()
        {
            var session = Create(new SpinTrack.Note(2, 0));
            session.SaveCompletion = false;
            session.StartRun(); Press(session, 0, 1);
            Tick(session, session.Track.Music.length);
            Check(session.State == SessionState.Finished && session.Score == 100, "Playtests must still finish and score.");
            Check(StageProgressStore.Completions == 0, "Playtests must not write progress.");
            session.SaveCompletion = true;
            session.StartRun(); Finish(session);
        }
    }
}
'@
Add-Type -TypeDefinition ($spinHarness + "`n" + ($spinSources -join "`n"))
[Spin.Rhythm.RhythmJudgementChecks]::Execute()
[Spin.Rhythm.MapEditorChecks]::Execute()
if (-not $SkipChartFiles) {
    if ($ChartFiles.Count -eq 0) {
        $ChartFiles = @(Get-ChildItem -LiteralPath (Join-Path $spinProject 'Assets/GameData/Tracks') -Filter '*.asset' -File |
            Select-Object -ExpandProperty FullName)
    }
    foreach ($chartFile in $ChartFiles) {
        [Spin.Rhythm.RhythmJudgementChecks]::CheckChart((Get-Content -Raw -LiteralPath $chartFile))
    }
}
