# Compile production background and selection drawing against math/mesh doubles, without Unity.
$ErrorActionPreference = 'Stop'
$spinProject = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinPaths = @(
    'Assets/Scripts/Data/SpinStageShow.cs',
    'Assets/Scripts/Data/MapEffectCue.cs',
    'Assets/Scripts/Rendering/Orbit/OrbitMesh.cs',
    'Assets/Scripts/Rendering/Backgrounds/OrbitBackdrop.cs',
    'Assets/Scripts/Rendering/Backgrounds/StageBackdropHits.cs',
    'Assets/Scripts/Rendering/Backgrounds/DawnNebulaBackdrop.cs',
    'Assets/Scripts/Rendering/Backgrounds/GravityDriveBackdrop.cs',
    'Assets/Scripts/Rendering/Backgrounds/LunarCurrentBackdrop.cs',
    'Assets/Scripts/Rendering/Backgrounds/PrismCityBackdrop.cs',
    'Assets/Scripts/Rendering/Backgrounds/PulsarRiftBackdrop.cs',
    'Assets/Scripts/Rendering/Backgrounds/StageBackdropGraphic.cs',
    'Assets/Scripts/UI/StageSelection/SelectionSpaceArt.cs',
    'Assets/Scripts/UI/StageSelection/SelectionSystemArt.cs',
    'Assets/Scripts/UI/StageSelection/SelectionStarArt.cs'
)
$spinSources = foreach ($spinPath in $spinPaths) {
    (Get-Content -Raw -LiteralPath (Join-Path $spinProject $spinPath)) -replace '(?m)^using [^;]+;\r?\n', ''
}
$spinHarness = @'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;
#pragma warning disable CS0649, CS0169
namespace UnityEngine
{
    public class ScriptableObject { }
    public sealed class CanvasRenderer { }
    public sealed class SerializeField : Attribute { }
    public sealed class Header : Attribute { public Header(string text) { } }
    public sealed class Tooltip : Attribute { public Tooltip(string text) { } }
    public sealed class Min : Attribute { public Min(float value) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public sealed class RequireComponent : Attribute { public RequireComponent(Type type) { } }
    public sealed class CreateAssetMenu : Attribute { public string menuName, fileName; }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 up => new Vector2(0, 1);
        public static Vector2 down => new Vector2(0, -1);
        public static Vector2 right => new Vector2(1, 0);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector2 normalized => magnitude > 0f ? this * (1f / magnitude) : zero;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
    }
    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    }
    public struct Matrix4x4
    {
        public static Matrix4x4 identity => new Matrix4x4();
        public Vector2 MultiplyPoint3x4(Vector2 point) => point;
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color Lerp(Color a, Color b, float t) => new Color(Mathf.Lerp(a.r, b.r, t),
            Mathf.Lerp(a.g, b.g, t), Mathf.Lerp(a.b, b.b, t), Mathf.Lerp(a.a, b.a, t));
    }
    public struct Rect
    {
        public float width, height;
        public Rect(float width, float height) { this.width = width; this.height = height; }
        public float xMin => -width * .5f;
        public float xMax => width * .5f;
        public float yMin => -height * .5f;
        public float yMax => height * .5f;
        public Vector2 center => Vector2.zero;
    }
    public sealed class RectTransform { public Rect rect = new Rect(1440, 900); }
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180f;
        public static float Sin(float value) => (float)Math.Sin(value);
        public static float Cos(float value) => (float)Math.Cos(value);
        public static float Exp(float value) => (float)Math.Exp(value);
        public static float Pow(float value, float power) => (float)Math.Pow(value, power);
        public static float Abs(float value) => Math.Abs(value);
        public static float Floor(float value) => (float)Math.Floor(value);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Clamp(float value, float min, float max) => Max(min, Min(max, value));
        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float value) => a == b ? 0f : Clamp01((value - a) / (b - a));
        public static float Repeat(float value, float length) => value - Floor(value / length) * length;
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return Lerp(a, b, t * t * (3f - 2f * t)); }
        public static int RoundToInt(float value) => (int)Math.Round(value);
        public static int CeilToInt(float value) => (int)Math.Ceiling(value);
        public static int FloorToInt(float value) => (int)Math.Floor(value);
    }
}
namespace UnityEngine.UI
{
    public class Graphic
    {
        public readonly RectTransform rectTransform = new RectTransform();
        public bool raycastTarget;
        public void SetVerticesDirty() { }
        protected virtual void OnPopulateMesh(VertexHelper mesh) { }
        public void Render(VertexHelper mesh) => OnPopulateMesh(mesh);
    }
    public sealed class VertexHelper
    {
        public readonly List<Vector2> Positions = new List<Vector2>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Indices = new List<int>();
        public int currentVertCount => Positions.Count;
        public int NebulaVertices { get; private set; }
        public void Clear() { Positions.Clear(); Colors.Clear(); Indices.Clear(); NebulaVertices = 0; }
        public void AddVert(Vector2 position, Color color, Vector2 uv) => Add(position, color);
        public void AddVert(Vector2 position, Color color, Vector4 uv)
        {
            Add(position, color);
            if (uv.x > 4.5f) NebulaVertices++;
        }
        private void Add(Vector2 position, Color color)
        {
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(color.a)
                || color.a < 0f || color.a > 1f) throw new Exception("Non-finite mesh or invalid opacity.");
            Positions.Add(position); Colors.Add(color);
        }
        public void AddTriangle(int a, int b, int c)
        {
            if (a < 0 || b < 0 || c < 0 || a >= currentVertCount || b >= currentVertCount || c >= currentVertCount)
                throw new Exception("Triangle references an absent vertex.");
            Indices.Add(a); Indices.Add(b); Indices.Add(c);
        }
    }
}
namespace Spin.Rhythm
{
    public static class StageRenderingChecks
    {
        private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
        private static ShowFrame Frame(float energy) => new ShowFrame(new Color(.42f, .6f, .9f),
            new Color(.98f, .65f, .44f), energy, .7f, .6f, .8f, .9f, 1f, 2f,
            .8f, .8f, .8f, .8f, .8f, .8f, .8f, .8f, .8f);
        private static void CheckChapterTwoMotifs()
        {
            var mesh = new VertexHelper();
            var styles = new[] { StageBackdropStyle.Orbit, StageBackdropStyle.LunarCurrent,
                StageBackdropStyle.DawnNebula, StageBackdropStyle.PrismCity };
            for (int level = 1; level <= styles.Length; level++)
            {
                StageBackdropStyle style = styles[level - 1];
                SelectionSystemArt.Ambient(mesh, Matrix4x4.identity, 208f, style, Frame(1f), 2f, .5f, 0f, 0f, level);
                Color light = mesh.Colors.Find(color => color.a > .08f);
                bool paletteMatches = level switch
                {
                    1 => light.b > light.g && light.g > light.r,
                    2 => light.g > light.r && light.g > light.b,
                    3 => light.r > light.g && light.g > light.b,
                    _ => light.b > .7f && light.r > .65f && light.g < .5f
                };
                Check(paletteMatches && mesh.NebulaVertices == 0, "Chapter two's effects must be colored and visible before any clears.");
                Vector2[] pose = mesh.Positions.ToArray();
                Color[] colors = mesh.Colors.ToArray();
                mesh.Clear();
                SelectionSystemArt.Ambient(mesh, Matrix4x4.identity, 208f, style, Frame(1f), 3f, .5f, 0f, 0f, level);
                Check(!mesh.Positions.SequenceEqual(pose) || !mesh.Colors.SequenceEqual(colors), "Each new motif must animate.");
                mesh.Clear();
            }
            SelectionSystemArt.Ambient(mesh, Matrix4x4.identity, 208f, StageBackdropStyle.PulsarRift, Frame(1f), 2f, .5f, .4f);
            Vector2[] finale = mesh.Positions.ToArray();
            Color[] finaleColors = mesh.Colors.ToArray();
            mesh.Clear();
            SelectionSystemArt.Ambient(mesh, Matrix4x4.identity, 208f, StageBackdropStyle.PulsarRift, Frame(1f), 2f, .5f, .4f, 0f, 5);
            Check(mesh.Positions.SequenceEqual(finale) && mesh.Colors.SequenceEqual(finaleColors), "The last level must retain its motif and palette.");
        }
        public static string Execute()
        {
            CheckChapterTwoMotifs();
            CheckMapEffects();
            int cases = 0;
            foreach (StageBackdropStyle style in Enum.GetValues(typeof(StageBackdropStyle)))
            foreach (Rect rect in new[] { new Rect(1440, 900), new Rect(1920, 1080), new Rect(800, 1200) })
            foreach (bool reduced in new[] { false, true })
            foreach (float energy in new[] { 0f, .5f, 1f })
            foreach (float density in new[] { 0f, 1f })
            foreach (double time in new[] { 0.0, 72.5 })
            {
                var backdrop = new StageBackdropGraphic();
                backdrop.rectTransform.rect = rect;
                backdrop.Present(Frame(energy), time, 4.5f, Vector2.zero, 300f, .8f, density, 1f, reduced, style);
                backdrop.AddHit(time - .05, 45f, 1f);
                backdrop.AddHit(time - .25, 137f, .6f);
                var mesh = new VertexHelper();
                backdrop.Render(mesh);
                Check(mesh.Indices.Count > 0 && mesh.currentVertCount < 65000, "Missing mesh or exceeded UI vertex budget: " + style);
                backdrop.Hide();
                backdrop.Render(mesh);
                Check(mesh.currentVertCount == 0, "Hidden backdrop retained geometry.");
                backdrop.Clear();
                cases++;
            }
            foreach (StageBackdropStyle style in Enum.GetValues(typeof(StageBackdropStyle)))
            {
                var hits = new StageBackdropHits();
                for (int index = 0; index < 40; index++) hits.Add(1f, index * 9f, 1f);
                var mesh = new VertexHelper();
                hits.Draw(mesh, style, 1.1, Vector2.zero, 300f, Frame(1f), .8f, 1f);
                Check(mesh.currentVertCount > 0 && mesh.currentVertCount < 65000, "Hit pool is missing or unbounded.");
                mesh.Clear();
                hits.Draw(mesh, style, .9, Vector2.zero, 300f, Frame(1f), .8f, 1f);
                Check(mesh.currentVertCount == 0, "Future hit rendered before its timestamp.");
                hits.Draw(mesh, style, 2f, Vector2.zero, 300f, Frame(1f), .8f, 1f);
                Check(mesh.currentVertCount == 0, "Expired hit remained visible.");
                hits.Clear();
                hits.Draw(mesh, style, 1.1, Vector2.zero, 300f, Frame(1f), .8f, 1f);
                Check(mesh.currentVertCount == 0, "Cleared hit pool retained entries.");
                foreach (bool main in new[] { false, true })
                foreach (bool selected in new[] { false, true })
                {
                    SelectionStarArt.Draw(mesh, Vector2.zero, 12f, main, style, Frame(1f).Primary, selected);
                    Check(mesh.Indices.Count > 0, "Stage symbol is missing.");
                    mesh.Clear();
                    cases++;
                }
                foreach (float progress in new[] { 0f, .3f, 1f })
                foreach (float cloud in new[] { 0f, 1f })
                {
                    SelectionSystemArt.Ambient(mesh, Matrix4x4.identity, 300f, style, Frame(1f), 12f, 1f, progress, cloud);
                    Check(mesh.Colors.Exists(color => color.a > .02f) && mesh.currentVertCount < 65000,
                        "Every system theme must show visible structure from its first visit without exceeding the UI vertex budget.");
                    Check((mesh.NebulaVertices > 0) == (cloud > 0f), "The completion cloud must remain a finale reward.");
                    mesh.Clear();
                    cases++;
                }
                cases++;
            }
            return "PASS: " + cases + " production rendering cases for six themes, hit lifetimes/pooling, stage symbols and restoration.";
        }

        private static void CheckMapEffects()
        {
            var intro = new MapEffectCue { beat = 0, style = StageBackdropStyle.DawnNebula,
                primary = "#005AFF", secondary = "#70FFE0", energy = .6f, zoom = 1f };
            var build = intro; build.beat = 4; build.blendBeats = 8; build.zoom = 1.2f;
            var drop = build; drop.beat = 8; drop.style = StageBackdropStyle.GravityDrive;
            drop.primary = "#FF5000"; drop.blendBeats = 2; drop.zoom = 1f; drop.flash = .9f; drop.flashBeats = .5f;
            var cues = new[] { intro, build, drop };
            Check(!SpinStageShow.TrySampleMap(cues, -.01, out _, out _, out _, out _), "Future effects must not show early.");
            Check(SpinStageShow.TrySampleMap(cues, 8, out var frame, out var style, out float zoom, out float flash)
                && style == StageBackdropStyle.GravityDrive && Math.Abs(zoom - 1.1f) < .0001f && flash == .9f,
                "A cut must switch the background and flash on the cue beat, keeping an interrupted zoom continuous.");
            var backdrop = new StageBackdropGraphic();
            var mesh = new VertexHelper();
            backdrop.Present(frame, 4, 8, Vector2.zero, 300f, .85f, 1, 1, false, style, flash);
            backdrop.Render(mesh);
            int flashed = mesh.currentVertCount;
            backdrop.Present(frame, 4, 8, Vector2.zero, 300f, .85f, 1, 1, false, style);
            backdrop.Render(mesh);
            Check(flashed == mesh.currentVertCount + 4, "The custom flash must reach the same gameplay backdrop mesh.");
            SpinStageShow.TrySampleMap(cues, 8.25, out _, out _, out _, out float halfway);
            SpinStageShow.TrySampleMap(cues, 10, out frame, out _, out zoom, out flash);
            Check(Math.Abs(halfway - .45f) < .0001f && flash == 0 && zoom == 1f && frame.Primary.r == 1f,
                "Seeking must sample the flash decay, end zoom and final palette from the song beat alone.");
        }
    }
}
'@
Add-Type -TypeDefinition ($spinHarness + "`n" + ($spinSources -join "`n"))
[Spin.Rhythm.StageRenderingChecks]::Execute()
