# Compile and exercise production note meshes and static selection bindings; never starts Unity.
$ErrorActionPreference = 'Stop'
$spinProject = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinPaths = @(
    'Assets/Scripts/Gameplay/RhythmTypes.cs',
    'Assets/Scripts/Gameplay/OrbitKeyState.cs',
    'Assets/Scripts/Gameplay/SweepGeometry.cs',
    'Assets/Scripts/Data/SpinTrack.cs',
    'Assets/Scripts/Data/SpinMapDocument.cs',
    'Assets/Scripts/Data/MapEffectCue.cs',
    'Assets/Scripts/Data/SpinLevel.cs',
    'Assets/Scripts/Rendering/Orbit/OrbitMesh.cs',
    'Assets/Scripts/Rendering/Orbit/OrbitBoardEffects.cs',
    'Assets/Scripts/Rendering/Orbit/OrbitBoardGraphic.cs',
    'Assets/Scripts/UI/Gameplay/JudgementPalette.cs',
    'Assets/Scripts/UI/StageSelection/SelectionOrbitGraphic.cs',
    'Assets/Scripts/UI/StageSelection/SelectionStarGraphic.cs',
    'Assets/Scripts/UI/StageSelection/SelectionSystemGraphic.cs',
    'Assets/Scripts/UI/StageSelection/SolarSystemMapGraphic.cs'
)
$spinSources = foreach ($spinPath in $spinPaths) {
    (Get-Content -Raw -LiteralPath (Join-Path $spinProject $spinPath)) -replace '(?m)^using [^;]+;\r?\n', ''
}
$spinHarness = @'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;
using static Spin.Rhythm.OrbitMesh;
#pragma warning disable CS0649
namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static Func<Object, Object> Clone;
        public static T Instantiate<T>(T item, RectTransform parent, bool worldPositionStays) where T : Object => (T)Clone(item);
        public static void Destroy(Object item) { }
    }
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }
    public class Component : Object { public GameObject gameObject; }
    public sealed class SerializeField : Attribute { }
    public sealed class Header : Attribute { public Header(string text) { } }
    public sealed class Tooltip : Attribute { public Tooltip(string text) { } }
    public sealed class TextArea : Attribute { public TextArea(int min, int max) { } }
    public sealed class Min : Attribute { public Min(float value) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public sealed class RequireComponent : Attribute { public RequireComponent(Type type) { } }
    public sealed class CreateAssetMenu : Attribute { public string menuName, fileName; }
    public sealed class AudioClip { public float length = 30; }
    public sealed class Font : Object { }
    public sealed class CanvasRenderer : Component { }
    public sealed class GameObject : Object
    {
        private readonly Dictionary<Type, Component> components = new Dictionary<Type, Component>();
        public int layer;
        public bool activeSelf = true;
        public RectTransform transform;
        public GameObject(string name, params Type[] types)
        {
            foreach (Type type in types)
            {
                var component = (Component)Activator.CreateInstance(type);
                component.gameObject = this;
                components[type] = component;
                if (component is RectTransform rect) transform = rect;
            }
        }
        public T GetComponent<T>() where T : Component => (T)components[typeof(T)];
        public void SetActive(bool value) => activeSelf = value;
    }
    public sealed class RectTransform : Component
    {
        public Rect rect = new Rect(900, 900);
        public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta;
        public RectTransform parent;
        public Vector3 localScale = Vector3.one, localPosition;
        public Quaternion localRotation;
        public void SetParent(RectTransform value, bool worldPositionStays) { parent = value; }
    }
    public struct Rect
    {
        public float width, height;
        public Rect(float width, float height) { this.width = width; this.height = height; }
        public Vector2 center => Vector2.zero;
        public Vector2 size => new Vector2(width, height);
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 right => new Vector2(1, 0);
        public static Vector2 up => new Vector2(0, 1);
        public static Vector2 down => new Vector2(0, -1);
        public static Vector2 Scale(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public float magnitude => (float)Math.Sqrt(x * x + y * y);
        public Vector2 normalized => magnitude > 0 ? this * (1f / magnitude) : zero;
        public static Vector2 ClampMagnitude(Vector2 v, float max) => v.magnitude > max ? v.normalized * max : v;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3();
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 operator *(Vector3 v, float s) => new Vector3(v.x * s, v.y * s, v.z * s);
    }
    public struct Quaternion
    {
        public float Tilt;
        public static Quaternion Euler(float x, float y, float z) => new Quaternion { Tilt = z };
    }
    public struct Matrix4x4
    {
        public static Matrix4x4 TRS(Vector3 p, Quaternion r, Vector3 s) => new Matrix4x4();
        public Vector3 MultiplyVector(Vector3 v) => v;
    }
    public sealed class CanvasGroup { public float alpha; }
    public static class Application { public static bool isPlaying = true; }
    public static class Debug
    {
        public static readonly List<string> Errors = new List<string>();
        public static void LogError(string text, object context) => Errors.Add(text);
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color cyan => new Color(0, 1, 1);
        public static Color white => new Color(1, 1, 1);
        public static Color Lerp(Color a, Color b, float t) => new Color(
            a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        public override bool Equals(object other) => other is Color c && r == c.r && g == c.g && b == c.b && a == c.a;
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
        public static bool operator ==(Color a, Color b) => a.Equals(b);
        public static bool operator !=(Color a, Color b) => !a.Equals(b);
    }
    public static class ColorUtility
    {
        public static string ToHtmlStringRGB(Color c) => ((int)(c.r * 255)).ToString("X2")
            + ((int)(c.g * 255)).ToString("X2") + ((int)(c.b * 255)).ToString("X2");
    }
    public static class Time { public static float unscaledTime, unscaledDeltaTime; }
    public static class Mathf
    {
        public const float Deg2Rad = (float)Math.PI / 180f;
        public const float Rad2Deg = 180f / (float)Math.PI;
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Clamp(float x, float min, float max) => Max(min, Min(max, x));
        public static float Clamp01(float x) => Clamp(x, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Sin(float x) => (float)Math.Sin(x);
        public static float Cos(float x) => (float)Math.Cos(x);
        public static float Exp(float x) => (float)Math.Exp(x);
        public static float Pow(float x, float p) => (float)Math.Pow(x, p);
        public static float Sqrt(float x) => (float)Math.Sqrt(x);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Abs(float x) => Math.Abs(x);
        public static bool Approximately(float a, float b) => Abs(a - b) < .00001f;
        public static float Repeat(float x, float length) => x - (float)Math.Floor(x / length) * length;
        public static float InverseLerp(float a, float b, float x) => Clamp01((x-a)/(b-a));
        public static float SmoothStep(float a, float b, float x) { x = Clamp01(x); return Lerp(a,b,x*x*(3-2*x)); }
        public static float MoveTowards(float a, float b, float step) => a + Math.Sign(b-a) * Min(Abs(b-a), step);
    }
    public enum TextAnchor { MiddleCenter }
}
namespace UnityEngine.Serialization
{
    public sealed class FormerlySerializedAsAttribute : Attribute { public FormerlySerializedAsAttribute(string name) { } }
}
namespace UnityEngine.UI
{
    public class Graphic : UnityEngine.Object
    {
        public readonly RectTransform rectTransform = new RectTransform();
        public RectTransform transform => rectTransform;
        public readonly GameObject gameObject = new GameObject("Graphic", typeof(RectTransform));
        public bool raycastTarget;
        public void SetVerticesDirty() { }
        protected virtual void OnPopulateMesh(VertexHelper mesh) { }
        protected virtual void OnDisable() { }
        protected virtual void OnDestroy() { }
        public void Render(VertexHelper mesh) => OnPopulateMesh(mesh);
    }
    public sealed class Text : Component
    {
        public Font font;
        public int fontSize;
        public string text;
        public bool raycastTarget, supportRichText;
        public TextAnchor alignment;
        public RectTransform rectTransform => gameObject.transform;
    }
    public sealed class VertexHelper
    {
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<Vector2> Positions = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();
        public int currentVertCount => Colors.Count;
        public void Clear() { Colors.Clear(); Positions.Clear(); Triangles.Clear(); }
        public void AddVert(Vector2 position, Color tint, Vector2 uv)
        {
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(tint.a)
                || tint.a < 0 || tint.a > 1) throw new Exception("Invalid note mesh");
            Colors.Add(tint);
            Positions.Add(position);
        }
        public void AddTriangle(int a, int b, int c)
        {
            if (a < 0 || b < 0 || c < 0 || a >= currentVertCount || b >= currentVertCount || c >= currentVertCount)
                throw new Exception("Invalid note triangle");
            Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
        }
    }
}
namespace Spin.Rhythm
{
    public sealed class ShowFrame { public Color Secondary = new Color(1, 1, 1); }
    public sealed class SpinStageShow
    {
        public StageBackdropStyle Style;
        public float Motion = 1, Intensity = 1;
        public ShowFrame Sample(float time) => new ShowFrame();
    }
    public sealed class SpinChapter { public int Number; }
    public sealed class StagePlanet { public SpinTrack Track; public bool IsMainStage; }
    public sealed class StageSystem
    {
        public SpinLevel Level;
        public readonly List<StagePlanet> Planets = new List<StagePlanet>();
        public int UnlockedStageCount = 1;
        public float Conquest;
        public bool FinaleConquered;
        public bool IsStageConquered(int index) => false;
    }
    public static class SelectionSpaceArt
    {
        public static Color Gold => new Color(.95f, .73f, .38f);
        public static Color Starlight => Color.white;
        public static Color SelectionOrange => new Color(1f, .52f, .18f);
        public static void SelectionOrbits(VertexHelper mesh, Vector2 p, float r, float t, float e, bool front) { }
        public static void Glow(VertexHelper mesh, Vector2 p, Vector2 size, Color c, float a) { }
    }
    public static class SelectionStarArt
    { public static void Draw(VertexHelper m, Vector2 p, float r, bool main, StageBackdropStyle s, Color c, bool h) { } }
    public static class SelectionSystemArt
    {
        public static (Color Primary, Color Secondary)? ChapterTwoPalette(int level) => null;
        public static void Ambient(VertexHelper m, Matrix4x4 p, float r, StageBackdropStyle s, ShowFrame f,
            float t, float e, float restore, float cloud, int chapterTwoLevel) { }
    }
    public static class GalaxyArt
    {
        public static Vector2 EntryCenter(Rect r, Vector2 p, float e) => p;
        public static float EntryRadius(Rect r, float radius, float e) => radius;
        public static void Draw(VertexHelper mesh, Vector2 p, float r, SpinChapter c, float t, float a) { }
    }
    public sealed class RhythmSession
    {
        public SpinTrack Track;
        public SessionState State = SessionState.Playing;
        public readonly List<ScheduledNote> Notes = new List<ScheduledNote>();
        public double SongTime;
        public bool IsRunning => State == SessionState.Playing;
        public event Action<int> LanePressed;
        public event Action<HitResult> Judged;
        public event Action TrackChanged, StateChanged;
        public LaneKey RequiredKey(ScheduledNote note) => note.Key;
        public void ChangeState(SessionState state) { State = state; StateChanged?.Invoke(); }
        public void ChangeTrack() => TrackChanged?.Invoke();
        public void Press(int lane) => LanePressed?.Invoke(lane);
        public void Judge(HitResult hit) => Judged?.Invoke(hit);
    }
    public sealed class RhythmKeyboardInput
    {
        public event Action BindingsChanged;
        public string KeyLabel(int lane, LaneKey key) => lane == 0
            ? key == LaneKey.First ? "F" : "E" : key == LaneKey.First ? "J" : "I";
        public void ChangeBindings() => BindingsChanged?.Invoke();
    }
    public static class OrbitNotePresentationChecks
    {
        private static int checks;
        private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
        private static void Set(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static object Get(object target, string name)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static bool Same(Color a, Color b) => Math.Abs(a.r-b.r) < .0001 && Math.Abs(a.g-b.g) < .0001 && Math.Abs(a.b-b.b) < .0001;

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        private static Color ColorAt(VertexHelper mesh, Vector2 point)
        {
            Color result = new Color(0, 0, 0, 0);
            for (int i = 0; i < mesh.Triangles.Count; i += 3)
            {
                int index = mesh.Triangles[i];
                Vector2 a = mesh.Positions[index], b = mesh.Positions[mesh.Triangles[i + 1]],
                    c = mesh.Positions[mesh.Triangles[i + 2]];
                float area = Cross(b - a, c - a);
                if (Math.Abs(area) < .00001f) continue;
                float u = Cross(b - point, c - point) / area;
                float v = Cross(c - point, a - point) / area;
                float w = 1f - u - v;
                if (u < 0 || v < 0 || w < 0) continue;
                Color tint = mesh.Colors[index];
                result = new Color(tint.r * tint.a + result.r * (1f - tint.a),
                    tint.g * tint.a + result.g * (1f - tint.a),
                    tint.b * tint.a + result.b * (1f - tint.a), tint.a + result.a * (1f - tint.a));
            }
            return result;
        }

        private static Vector2 NoteCenter(VertexHelper mesh, Color tint)
        {
            float left = float.PositiveInfinity, right = float.NegativeInfinity;
            float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
            for (int i = 0; i < mesh.Positions.Count; i++)
            {
                if (!Same(mesh.Colors[i], tint) || mesh.Colors[i].a < .99f) continue;
                Vector2 point = mesh.Positions[i];
                left = Math.Min(left, point.x); right = Math.Max(right, point.x);
                bottom = Math.Min(bottom, point.y); top = Math.Max(top, point.y);
            }
            Check(float.IsFinite(left), "The moving note outline was not drawn");
            return new Vector2((left + right) * .5f, (bottom + top) * .5f);
        }

        private static int PreviewVertices(VertexHelper mesh, Color tint)
            => mesh.Colors.FindAll(c => Same(c, tint) && Math.Abs(c.a - .55f) < .0001f).Count;

        private static float RingRadius(VertexHelper mesh, Color tint, float alpha, Vector2 center)
        {
            int index = mesh.Colors.FindIndex(c => Same(c, tint) && Math.Abs(c.a - alpha) < .0001f);
            Check(index >= 0 && index + 1 < mesh.currentVertCount, "The expected ring was not drawn");
            return ((mesh.Positions[index] - center).magnitude
                + (mesh.Positions[index + 1] - center).magnitude) * .5f;
        }

        private static void BeatTickGuides(SpinTrack track)
        {
            var session = new RhythmSession { Track = track, State = SessionState.Ready };
            var board = new OrbitBoardGraphic(); board.Initialize(session); board.ConfigureFeedback(0, 0, 0);
            var mesh = new VertexHelper();
            Set(track, "firstBeatOffset", .37f);
            foreach (float bpm in new[] { 100f, 160f })
            foreach (float size in new[] { 600f, 900f })
            {
                Set(track, "bpm", bpm);
                board.rectTransform.rect = new Rect(size, size);
                board.Render(mesh);
                for (int lane = 0; lane < track.Lanes.Count; lane++)
                {
                    var vertices = new List<int>();
                    for (int i = 0; i < mesh.currentVertCount; i++)
                        if (Same(mesh.Colors[i], track.Lanes[lane].Color)
                            && mesh.Colors[i].a > .2f && mesh.Colors[i].a < .9f) vertices.Add(i);
                    Check(vertices.Count == 16 * 4, "Each orbit must draw sixteen tick marks");
                    var lengths = new float[16];
                    var opacities = new float[16];
                    for (int tick = 0; tick < 16; tick++)
                    {
                        int start = tick * 4;
                        Vector2 inside = (mesh.Positions[vertices[start]] + mesh.Positions[vertices[start + 1]]) * .5f;
                        Vector2 outside = (mesh.Positions[vertices[start + 2]] + mesh.Positions[vertices[start + 3]]) * .5f;
                        board.TryGetNoteGeometry(lane, track.TimeAtBeat(tick * .25f), out Vector2 target, out _);
                        Check(((inside + outside) * .5f - target).magnitude < .002f,
                            "A tick must cross its orbit at the matching quarter-beat note position");
                        lengths[tick] = (outside - inside).magnitude;
                        opacities[tick] = mesh.Colors[vertices[start]].a;
                    }
                    Check(lengths[0] > lengths[2] && lengths[2] > lengths[1]
                        && opacities[0] > opacities[2] && opacities[2] > opacities[1],
                        "Whole, half and quarter beats must have descending length and brightness");
                    Check(Array.FindAll(lengths, value => Math.Abs(value - lengths[0]) < .002f).Length == 4
                        && Array.FindAll(lengths, value => Math.Abs(value - lengths[2]) < .002f).Length == 4
                        && Array.FindAll(lengths, value => Math.Abs(value - lengths[1]) < .002f).Length == 8,
                        "Each orbit needs four whole-beat, four half-beat and eight quarter-beat marks");
                }
            }
            Set(track, "firstBeatOffset", 0f); Set(track, "bpm", 120f);
        }

        private static void FixedNoteRings(SpinTrack track)
        {
            var session = new RhythmSession { Track = track };
            var board = new OrbitBoardGraphic(); board.Initialize(session); board.ConfigureFeedback(0,0,0);
            var mesh = new VertexHelper();
            for (int lane=0;lane<2;lane++)
            foreach (LaneKey key in new[] {LaneKey.First,LaneKey.Second})
            {
                session.Notes.Clear(); session.Notes.Add(new ScheduledNote(lane,1,NoteKind.Tap,key,1));
                board.TryGetNoteGeometry(lane,1,out Vector2 target,out float radius);
                int count=0;
                foreach(double time in new[] {.4,.8,.9,.99,1.0})
                {
                    session.SongTime=time; board.Render(mesh);
                    Color tint=track.Lanes[lane].Color;
                    Check((NoteCenter(mesh,tint)-target).magnitude<.001f,"A fixed note moved radially");
                    Check(PreviewVertices(mesh,tint)==0,"A dashed preview was still generated");
                    if(count==0) count=mesh.currentVertCount;
                    Check(mesh.currentVertCount==count,"Basic ring topology changed during approach");
                }
                session.Notes.Clear(); session.Notes.Add(new ScheduledNote(lane,1,NoteKind.Chord,key,1));
                session.SongTime = .94;
                board.Render(mesh);
                Color chordTint = OrbitBoardGraphic.ChordTint(lane);
                Check(mesh.currentVertCount > count && (NoteCenter(mesh, chordTint) - target).magnitude < .001f,
                    "A chord must have an extra ring at the same target position as a tap.");
                Check(Same(ColorAt(mesh, target + Vector2.right * radius), chordTint)
                    && Same(ColorAt(mesh, target + Vector2.right * (radius * .62f)), chordTint),
                    "Both chord rings must use the saturated orbit color.");
            }
        }

        private static void OrbitTimingGeometry(SpinTrack track)
        {
            var session = new RhythmSession { Track = track };
            var board = new OrbitBoardGraphic(); board.Initialize(session); board.ConfigureFeedback(0, 0, 0);
            var mesh = new VertexHelper();
            Set(track, "firstBeatOffset", .37f);
            var baselineRadii = new float[track.Lanes.Count];
            for (int lane = 0; lane < baselineRadii.Length; lane++)
                board.TryGetNoteGeometry(lane, 0, out _, out baselineRadii[lane]);
            foreach (float bpm in new[] { 120f, 230f })
            foreach (float revolution in new[] { 2f, 4f })
            foreach (int lane in new[] { 0, 1 })
            {
                Set(track, "bpm", bpm); Set(track, "beatsPerRevolution", revolution);
                double time = track.TimeAtBeat(7.5f);
                const double window = SpinTrack.GoodWindowSeconds;
                session.Notes.Clear();
                session.Notes.Add(new ScheduledNote(lane, time, NoteKind.Tap, LaneKey.First, time));
                foreach (double error in new[] { -window - .001, -window + .001, 0, window - .001 })
                {
                    session.SongTime = time + error; board.Render(mesh);
                    Check(board.TryGetNoteGeometry(lane, time, out Vector2 target, out float radius),
                        "Visible orbit geometry was unavailable");
                    Color tint = track.Lanes[lane].Color;
                    Check((NoteCenter(mesh, tint) - target).magnitude < .02f,
                        "Displayed note and judgement feedback use different positions");
                    Check(Math.Abs(RingRadius(mesh, tint, 1f, target) - radius) < .001f
                        && Math.Abs(radius - baselineRadii[lane]) < .001f,
                        "The note radius changed with tempo or orbit speed");
                    float fillOpacity = Math.Abs(error) < window ? .13f : .025f;
                    Check(mesh.Colors.Exists(c => Same(c, tint) && Math.Abs(c.a - fillOpacity) < .0001f),
                        "The note highlight must follow the Good timing window");
                    if (error != 0) continue;
                    int hand = mesh.Colors.FindIndex(c => Same(c, new Color(.95f, .94f, .9f)));
                    Check(hand >= 0, "The judgement hand was not rendered");
                    Vector2 from = (mesh.Positions[hand] + mesh.Positions[hand + 1]) * .5f;
                    Vector2 to = (mesh.Positions[hand + 2] + mesh.Positions[hand + 3]) * .5f;
                    float distance = Math.Abs(Cross(to - from, target - from)) / (to - from).magnitude;
                    Check(distance < .001f, "The judgement hand missed the note at its exact chart time");
                }
            }
            Set(track, "firstBeatOffset", 0f); Set(track, "bpm", 120f); Set(track, "beatsPerRevolution", 4f);
        }

        private static StageSystem SystemFixture(string name, int count = 4)
        {
            var level = new SpinLevel { name = name };
            Set(level, "description", name + " lesson summary");
            var system = new StageSystem { Level = level };
            for (int i = 0; i < count; i++)
            {
                var track = new SpinTrack { name = name + i };
                Set(track, "description", name + " instructions " + i);
                system.Planets.Add(new StagePlanet { Track = track, IsMainStage = i == count - 1 });
            }
            return system;
        }

        private static SelectionSystemGraphic LayoutFixture(StageSystem original)
        {
            var view = new SelectionSystemGraphic();
            Set(view, "level", original.Level);
            Set(view, "mainStage", original.Planets[3].Track);
            Set(view, "summary", original.Level.Description);
            Set(view, "orbitPlane", new RectTransform { parent = view.transform });
            Set(view, "visibility", new CanvasGroup());
            var stars = new SelectionStarGraphic[4];
            for (int i = 0; i < 4; i++)
            {
                var star = new SelectionStarGraphic();
                Set(star, "track", original.Planets[i].Track);
                Set(star, "mainStage", i == 3);
                Set(star, "description", original.Planets[i].Track.Description);
                if (i != 3)
                {
                    var orbit = new SelectionOrbitGraphic();
                    orbit.rectTransform.rect = new Rect(400 - i * 100, 400 - i * 100);
                    Set(star, "orbit", orbit);
                    star.rectTransform.anchoredPosition = new Vector2(200 - i * 50, 0);
                }
                stars[i] = star;
            }
            // The authored array order is deliberately different from progression order.
            Set(view, "stars", new[] { stars[2], stars[3], stars[0], stars[1] });
            return view;
        }

        private static void NewLevelSelection()
        {
            var original = SystemFixture("Galaxy 1");
            var added = SystemFixture("Galaxy 2");
            Set(added.Level, "number", 2);
            var firstChapter = new SpinChapter { Number = 1 };
            var secondChapter = new SpinChapter { Number = 2 };
            SelectionSystemGraphic template = LayoutFixture(original);
            SelectionSystemGraphic authored = LayoutFixture(added);
            int clones = 0;
            UnityEngine.Object.Clone = item => { clones++; return LayoutFixture(original); };
            var map = new SolarSystemMapGraphic();
            Set(map, "systemSpace", new RectTransform());
            Set(map, "systemViews", new[] { template, authored });
            Check(map.Configure(new[] { original }, firstChapter), "Original authored level did not bind");
            map.Display(0, 0, false, true);
            var originalPlane = (RectTransform)Get(template, "orbitPlane");
            Check(map.Configure(new[] { added }, secondChapter) && clones == 0, "New galaxy must bind its authored layout without cloning");
            map.Display(0, 0, false, true);
            var views = (SelectionSystemGraphic[])Get(map, "systemViews");
            SelectionSystemGraphic copy = views[1];
            var addedPlane = (RectTransform)Get(copy, "orbitPlane");
            Check((StageBackdropStyle)Get(template, "selectionStyle") == StageBackdropStyle.DawnNebula
                && (StageBackdropStyle)Get(copy, "selectionStyle") == StageBackdropStyle.LunarCurrent
                && (int)Get(copy, "chapterTwoLevel") == 2 && (int)Get(template, "chapterTwoLevel") == 0
                && originalPlane.localScale.y != addedPlane.localScale.y
                && originalPlane.localRotation.Tilt != addedPlane.localRotation.Tilt,
                "Level themes must differ in both their motifs and their orbital projection.");
            Check(copy == authored && views.Length == 2 && copy.Level == added.Level && copy.Summary == added.Level.Description,
                "New level must retain its authored identity and description");
            var boundStars = (SelectionStarGraphic[])Get(copy, "stars");
            for (int i = 0; i < 4; i++)
            {
                SelectionStarGraphic star = Array.Find(boundStars, item => item.Track == added.Planets[i].Track);
                Check(star != null && star.IsMainStage == (i == 3),
                    "New stage was assigned to the wrong orbit or finale body");
                Check(copy.DescriptionFor(i) == added.Planets[i].Track.Description, "New stage instructions were not displayed");
                Check(star.gameObject.activeSelf == (i == 0), "Locked stage became visible before its predecessor cleared");
            }
            added.UnlockedStageCount = 2;
            var firstOrbit = (SelectionOrbitGraphic)Get(Array.Find(boundStars, star => star.Track == added.Planets[0].Track), "orbit");
            var secondOrbit = (SelectionOrbitGraphic)Get(Array.Find(boundStars, star => star.Track == added.Planets[1].Track), "orbit");
            var orbitMesh = new VertexHelper();
            firstOrbit.Render(orbitMesh);
            Color normalColor = orbitMesh.Colors[1];
            float normalWidth = orbitMesh.Positions[2].x - orbitMesh.Positions[1].x;
            map.Display(0, 0, true, true);
            firstOrbit.Render(orbitMesh);
            float highlightedWidth = orbitMesh.Positions[2].x - orbitMesh.Positions[1].x;
            Check(Same(orbitMesh.Colors[1], SelectionSpaceArt.SelectionOrange) && highlightedWidth > normalWidth,
                "The selected planet's orbit must turn orange and grow thicker.");
            map.Display(0, 1, true, true);
            firstOrbit.Render(orbitMesh);
            Check(Same(orbitMesh.Colors[1], normalColor) && orbitMesh.Positions[2].x - orbitMesh.Positions[1].x == normalWidth,
                "Moving selection away must restore the previous orbit's original color and thickness.");
            secondOrbit.Render(orbitMesh);
            Check(Same(orbitMesh.Colors[1], SelectionSpaceArt.SelectionOrange), "The highlight must follow the newly selected planet.");
            added.UnlockedStageCount = 1;
            Check(template.Level == original.Level && template.DescriptionFor(0) == original.Planets[0].Track.Description,
                "Opening another galaxy modified the original galaxy");
            Vector3 priorScale = addedPlane.localScale;
            Check(map.Configure(new[] { added }, secondChapter) && clones == 0, "Reopening the galaxy must reuse its authored objects");
            map.Display(0, 0, false, true);
            Check(addedPlane.localScale.y == priorScale.y, "Reopening a level must not compound its orbital projection.");
            Check(map.Configure(new[] { original }, firstChapter) && template.gameObject.activeSelf && !copy.gameObject.activeSelf,
                "Switching galaxies left the wrong level visible");
            Check(!map.Configure(new[] { SystemFixture("Missing", 4) }, new SpinChapter()) && clones == 0,
                "A missing authored layout must report a binding error even when a matching template exists");
            Check(map.Configure(new[] { original, added }, firstChapter), "Two authored levels must bind together");
            map.Display(0, 0, false, true);
            map.Display(1, 0, false, false, 1);
            Time.unscaledDeltaTime = .1f;
            MethodInfo update = typeof(SolarSystemMapGraphic).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            update.Invoke(map, null);
            float before = (float)Get(map, "scrollPosition");
            Check(before > 0 && before < 1 && map.IsTransitioning, "Level scroll must be partway toward its destination");
            map.Display(0, 0, false, false, -1);
            Check(Math.Abs((float)Get(map, "scrollPosition") - before) < .0001f,
                "Reversing level selection must start from the current visible position");
            update.Invoke(map, null);
            Check((float)Get(map, "scrollPosition") < before && map.IsTransitioning,
                "The next frame must already move back toward the previous level");
            float reversed = (float)Get(map, "scrollPosition");
            map.Display(1, 0, false, false, 1); update.Invoke(map, null);
            Check((float)Get(map, "scrollPosition") > reversed, "A second reversal must not wait for the first scroll to finish");
            Set(added.Level, "number", 5);
            Check(map.Configure(new[] { added }, secondChapter) && (int)Get(copy, "chapterTwoLevel") == 0
                && (StageBackdropStyle)Get(copy, "selectionStyle") == StageBackdropStyle.PulsarRift,
                "Polaris Rally must keep its original selection effects.");
        }
        public static string Execute()
        {
            Check(new SpinLevel().Number == 1, "New levels must start at one rather than zero");
            var track = new SpinTrack();
            var inner = new SpinTrack.Lane(); var outer = new SpinTrack.Lane();
            Set(inner, "firstKey", "F"); Set(inner, "secondKey", "E"); Set(inner, "radius", .48f);
            Set(inner, "color", new Color(.38f, .68f, 1f));
            Set(outer, "firstKey", "J"); Set(outer, "secondKey", "I"); Set(outer, "radius", .8f);
            Set(outer, "color", new Color(.95f, .73f, .38f));
            Set(track, "lanes", new[] { inner, outer });
            var session = new RhythmSession { Track = track };
            var board = new OrbitBoardGraphic(); board.Initialize(session);
            var mesh = new VertexHelper();
            board.Render(mesh);
            int emptyCount = mesh.currentVertCount;
            Check(!board.raycastTarget, "Board accepted pointer input");
            foreach (NoteKind kind in Enum.GetValues(typeof(NoteKind)))
            foreach (LaneKey key in Enum.GetValues(typeof(LaneKey)))
            foreach (double songTime in new[] { .4, 1.0, 1.06, 4.0 })
            {
                session.Notes.Clear();
                var note = new ScheduledNote(0, 1, kind,
                    key, kind == NoteKind.Hold ? 8 : 1);
                if (songTime > 1 && kind == NoteKind.Hold)
                { note.State = NoteState.Holding; note.InputKey = key; }
                session.Notes.Add(note); session.SongTime = songTime;
                board.Render(mesh);
                bool visible = songTime <= 1 || kind == NoteKind.Hold;
                Check((mesh.currentVertCount > emptyCount) == visible, "Note lifetime or active hold rendering changed");
                if (visible) Check(mesh.Colors.Exists(c => Same(c, inner.Color)), "Note lost its orbit color");
            }
            foreach (int lane in new[] { 0, 1 })
            {
                session.Notes.Clear(); session.SongTime = .4;
                var first = new ScheduledNote(lane, 1, NoteKind.Tap, LaneKey.First, 1);
                var second = new ScheduledNote(lane, 1, NoteKind.Tap, LaneKey.Second, 1);
                session.Notes.Add(first); session.Notes.Add(second);
                board.Render(mesh);
                Check(mesh.Colors.Exists(c => Same(c, track.Lanes[lane].Color)),
                    "A simultaneous input lost its orbit color");
                board.TryGetNoteGeometry(lane, 1, out Vector2 target, out float chordRadius);
                Check(Same(ColorAt(mesh, target - Vector2.right * (chordRadius + .35f)), track.Lanes[lane].Color)
                    && Same(ColorAt(mesh, target + Vector2.right * (chordRadius + .35f)), track.Lanes[lane].Color),
                    "A same-orbit chord must keep one orbit color around the complete ring");
                first.State = NoteState.Hit; board.Render(mesh);
                Check(mesh.Colors.Exists(c => Same(c, track.Lanes[lane].Color)),
                    "Hitting one chord key hid the other note");
            }
            session.Notes.Clear(); board.Render(mesh);
            Check(Same(mesh.Colors[0], inner.Color), "Orbit guide changed its authored color");
            Check(board.TryGetNoteGeometry(0, 1, out _, out float radius) && radius > 0,
                "Judgement geometry was disconnected");
            Check(!board.TryGetNoteGeometry(2, 1, out _, out _), "Invalid orbit geometry accepted");
            FixedNoteRings(track);
            OrbitTimingGeometry(track);
            BeatTickGuides(track);
            NewLevelSelection();
            return "PASS: " + checks + " note rendering and new-galaxy level binding checks (no rendered Unity UI).";
        }
    }
}
'@
Add-Type -TypeDefinition ($spinHarness + "`n" + ($spinSources -join "`n"))
[Spin.Rhythm.OrbitNotePresentationChecks]::Execute()
