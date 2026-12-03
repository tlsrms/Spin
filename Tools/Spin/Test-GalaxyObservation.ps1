# Exercises production galaxy selection rendering and buffered input without starting Unity or reading scenes.
$ErrorActionPreference = 'Stop'
$spinProject = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinSources = foreach ($spinPath in @(
    'Assets/Scripts/UI/StageSelection/GalaxyArt.cs',
    'Assets/Scripts/UI/StageSelection/GalaxyMapGraphic.cs',
    'Assets/Scripts/UI/StageSelection/SelectionJourney.cs',
    'Assets/Scripts/UI/Title/TitleScreenView.cs',
    'Assets/Scripts/Input/SelectionInputBuffer.cs',
    'Assets/Scripts/Input/SelectionMenuInput.cs'
)) {
    (Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $spinProject $spinPath)) -replace '(?m)^using [^;]+;\r?\n', ''
}
$spinHarness = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using static Spin.Rhythm.OrbitMesh;
#pragma warning disable CS0649
namespace UnityEngine
{
    public class Component
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : Component
            => gameObject.GetComponentsInChildren<T>(includeInactive);
    }
    public class MonoBehaviour : Component { public bool enabled = true; }
    public class Transform : Component, System.Collections.IEnumerable
    {
        public readonly List<Transform> Children = new List<Transform>();
        public Transform parent;
        public Vector3 localScale = Vector3.one;
        public void SetParent(Transform value, bool worldPositionStays)
        { parent?.Children.Remove(this); parent = value; parent?.Children.Add(this); }
        public void SetAsLastSibling() { if (parent != null) { parent.Children.Remove(this); parent.Children.Add(this); } }
        public System.Collections.IEnumerator GetEnumerator() => Children.GetEnumerator();
    }
    public sealed class GameObject
    {
        private readonly List<Component> components = new List<Component>();
        public int layer;
        public bool activeSelf = true;
        public bool activeInHierarchy => activeSelf && (transform.parent == null || transform.parent.gameObject.activeInHierarchy);
        public Transform transform;
        public GameObject(string name, params Type[] types)
        {
            foreach (Type type in types)
            {
                var component = (Component)Activator.CreateInstance(type);
                component.gameObject = this; components.Add(component);
                if (component is Transform rect) transform = rect;
            }
        }
        public void SetActive(bool value) => activeSelf = value;
        public T GetComponent<T>() where T : Component => components.Find(component => component is T) as T;
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : Component
        {
            var found = new List<T>();
            if (includeInactive || activeInHierarchy)
            {
                foreach (Component component in components) if (component is T item) found.Add(item);
                foreach (Transform child in transform.Children) found.AddRange(child.gameObject.GetComponentsInChildren<T>(includeInactive));
            }
            return found.ToArray();
        }
    }
    public sealed class SerializeField : Attribute { }
    public sealed class RequireComponent : Attribute { public RequireComponent(Type type) { } }
    public sealed class CanvasRenderer : Component { }
    public sealed class CanvasGroup : Component { public float alpha = 1f; public bool interactable, blocksRaycasts; }
    public sealed class Font { }
    public sealed class Min : Attribute { public Min(float value) { } }
    public static class Debug
    {
        public static void LogError(string message, object context) { throw new Exception(message); }
        public static void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
    }
    public static class Cursor { public static bool visible; }
    public static class Resources { public static T GetBuiltinResource<T>(string name) where T : new() => new T(); }
    public enum TextAnchor { MiddleCenter }
    public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }
    public static class Time { public static double unscaledTimeAsDouble; public static float unscaledTime, unscaledDeltaTime = 1f / 60f; }
    public sealed class RectTransform : Transform
    {
        public Rect rect = new Rect(1440, 900);
        public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta, offsetMin, offsetMax;
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector2 normalized => magnitude > 0 ? this / magnitude : zero;
        public void Normalize() { this = normalized; }
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * t;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 SmoothDamp(Vector2 current, Vector2 target, ref Vector2 velocity,
            float smoothTime, float maxSpeed, float delta) => Lerp(current, target, Math.Min(1f, delta / smoothTime));
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
        public static Vector2 operator /(Vector2 a, float b) => a * (1f / b);
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 one => new Vector3(1, 1, 1);
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
    }
    public struct Rect
    {
        public float width, height;
        public Vector2 center;
        public Rect(float width, float height) { this.width = width; this.height = height; center = Vector2.zero; }
        public float xMin => center.x - width * .5f;
        public float xMax => center.x + width * .5f;
        public float yMin => center.y - height * .5f;
        public float yMax => center.y + height * .5f;
        public bool Contains(Vector2 point) => point.x >= xMin && point.x < xMax && point.y >= yMin && point.y < yMax;
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color Lerp(Color a, Color b, float t) => a;
    }
    public static class Mathf
    {
        public const float Deg2Rad = (float)Math.PI / 180f;
        public const float Infinity = float.PositiveInfinity;
        public static float Sin(float x) => (float)Math.Sin(x);
        public static float Cos(float x) => (float)Math.Cos(x);
        public static float Sqrt(float x) => (float)Math.Sqrt(x);
        public static float Pow(float x, float y) => (float)Math.Pow(x, y);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Abs(float x) => Math.Abs(x);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int RoundToInt(float value) => (int)Math.Round(value);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Clamp(float x, float min, float max) => Math.Max(min, Math.Min(max, x));
        public static int Clamp(int x, int min, int max) => Math.Max(min, Math.Min(max, x));
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Clamp01(float x) => Clamp(x, 0, 1);
        public static float Repeat(float value, float length) => value - (float)Math.Floor(value / length) * length;
        public static float InverseLerp(float a, float b, float x) => Clamp01((x - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return Lerp(a, b, t * t * (3 - 2 * t)); }
        public static float MoveTowards(float value, float target, float delta)
            => Math.Abs(target - value) <= delta ? target : value + Math.Sign(target - value) * delta;
    }
}
namespace UnityEngine.UI
{
    public class Graphic : MonoBehaviour
    {
        private readonly RectTransform fallbackRect = new RectTransform();
        public RectTransform rectTransform => gameObject == null ? fallbackRect : (RectTransform)transform;
        public Color color;
        public object material;
        public bool raycastTarget;
        protected virtual void OnPopulateMesh(VertexHelper mesh) { }
        protected void SetVerticesDirty() { }
    }
    public enum HorizontalWrapMode { Wrap }
    public enum VerticalWrapMode { Overflow }
    public sealed class Text : Graphic
    {
        public Font font;
        public string text;
        public int fontSize;
        public bool resizeTextForBestFit;
        public TextAnchor alignment;
        public HorizontalWrapMode horizontalOverflow;
        public VerticalWrapMode verticalOverflow;
    }
    public sealed class VertexHelper
    {
        public readonly List<Vector2> Points = new List<Vector2>();
        public readonly List<Vector2> DiscCenters = new List<Vector2>();
        public int currentVertCount => Points.Count;
        public void Clear() { Points.Clear(); DiscCenters.Clear(); }
        public void AddVert(Vector2 point, Color color, Vector2 uv) => Points.Add(point);
        public void AddTriangle(int a, int b, int c) { }
    }
}
namespace UnityEngine.EventSystems
{
    public sealed class EventSystem { public bool sendNavigationEvents; public void SetSelectedGameObject(GameObject value) { } }
}
namespace UnityEngine.InputSystem
{
    public enum InputActionType { Value, Button }
    public sealed class InputAction
    {
        public struct CallbackContext
        {
            public object Value;
            public T ReadValue<T>() => (T)Value;
        }
        public sealed class Binding
        {
            public Binding With(string part, string path) => this;
        }
        public static readonly Dictionary<string, InputAction> Created = new Dictionary<string, InputAction>();
        public readonly List<string> Bindings = new List<string>();
        public bool Enabled;
        public event Action<CallbackContext> performed, canceled;
        public InputAction(string name, InputActionType type, string binding = null)
        { Created.Add(name, this); if (binding != null) Bindings.Add(binding); }
        public Binding AddCompositeBinding(string composite) => new Binding();
        public void AddBinding(string path) => Bindings.Add(path);
        public void Enable() => Enabled = true;
        public void Disable() => Enabled = false;
        public void Dispose() => Enabled = false;
        public void Press(object value = null) { if (Enabled) performed?.Invoke(new CallbackContext { Value = value }); }
        public void Release() { if (Enabled) canceled?.Invoke(new CallbackContext { Value = Vector2.zero }); }
    }
}
namespace UnityEngine.InputSystem.UI
{
    public sealed class InputSystemUIInputModule
    {
        public object actionsAsset;
        public int Assignments;
        public void AssignDefaultActions() { actionsAsset = new object(); Assignments++; }
    }
}
namespace Spin.Rhythm
{
    public sealed class SpinChapter { public int Number; public string DisplayName, Description; public Color Primary, Secondary; }
    public sealed class ChapterGalaxy { public SpinChapter Chapter; public bool Contains(object track) => false; }
    public sealed class SpinStageCatalog { public readonly List<SpinChapter> Chapters = new List<SpinChapter>(); }
    public static class StageCatalogBuilder
    {
        public static List<ChapterGalaxy> Build(SpinStageCatalog catalog)
            => catalog.Chapters.ConvertAll(chapter => new ChapterGalaxy { Chapter = chapter });
    }
    public static class StageSelectionState { public static object SelectedTrack; public static bool ConsumeReturn() => false; }
    public sealed class MapEditorController
    {
        public static int Opened;
        public static Action Closed;
        public static MapEditorController Open(SpinStageCatalog catalog, IReadOnlyList<ChapterGalaxy> galaxies, Action closed)
        { Opened++; Closed = closed; return new MapEditorController(); }
    }
    public sealed class StageSelectView
    {
        public event Action ExitChapterRequested { add { } remove { } }
        public bool OpenChapter(ChapterGalaxy galaxy, bool resume = false) => true;
        public void Present(float alpha, bool input) { }
        internal void HandleInput(SelectionInputFrame frame) { }
    }
    public sealed class SolarSystemMapGraphic
    {
        public Vector2 DestinationCenter;
        public float DestinationRadius = 357;
        public void SetEntryProgress(float progress) { }
    }
    public enum StageBackdropStyle { DawnNebula, Orbit, GravityDrive, LunarCurrent }
    internal static class OrbitMesh
    {
        public static Vector2 Polar(Vector2 center, float radius, float angle)
            => center + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * radius;
        public static Color Alpha(Color color, float alpha) => color;
        public static void Disc(VertexHelper mesh, Vector2 point, float radius, Color color, int segments)
            => mesh.DiscCenters.Add(point);
        public static void Ring(VertexHelper mesh, Vector2 point, float radius, float width, Color color, int segments) { }
        public static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color) { }
        public static void Glow(VertexHelper mesh, Vector2 point, float radius, Color color) { }
    }
    internal static class SelectionSpaceArt
    {
        public static readonly Color Starlight = new Color();
        public static readonly Color Muted = new Color();
        public static readonly Color BackgroundColor = new Color();
        public static readonly Dictionary<int, float> GalaxyRadii = new Dictionary<int, float>();
        public static readonly Dictionary<int, float> GalaxyOpacities = new Dictionary<int, float>();
        public static readonly Dictionary<int, Vector2> GalaxyCenters = new Dictionary<int, Vector2>();
        public static float Hash(int seed)
        { float value = Mathf.Sin(seed * 127.1f + 311.7f) * 43758.5453f; return value - (float)Math.Floor(value); }
        public static void Glow(VertexHelper mesh, Vector2 point, Vector2 radius, Color tint, float opacity) { }
        public static void Nebula(VertexHelper mesh, Vector2 point, Vector2 radius, Color primary, Color secondary,
            float opacity, float angle, Vector2 offset, StageBackdropStyle style = StageBackdropStyle.DawnNebula)
        {
            if (style == StageBackdropStyle.DawnNebula) return;
            int index = primary.r < 1f ? GalaxyMapGraphic.MapEditorIndex : (int)primary.r - 1;
            GalaxyRadii[index] = radius.x / 1.2f;
            GalaxyOpacities[index] = opacity;
            GalaxyCenters[index] = point;
        }
    }
    public static class GalaxyObservationChecks
    {
        private static int checks;
        private static void Check(bool condition, string message)
        { checks++; if (!condition) throw new Exception(message); }
        private static void Call(object target, string method, params object[] arguments)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, arguments);
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static T Get<T>(object target, string field)
            => (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static Dictionary<int, float> Render(GalaxyMapGraphic map, VertexHelper mesh)
        {
            SelectionSpaceArt.GalaxyRadii.Clear();
            SelectionSpaceArt.GalaxyOpacities.Clear();
            SelectionSpaceArt.GalaxyCenters.Clear();
            Call(map, "OnPopulateMesh", mesh);
            foreach (Vector2 point in mesh.Points)
                Check(!float.IsNaN(point.x) && !float.IsInfinity(point.x) && !float.IsNaN(point.y) && !float.IsInfinity(point.y),
                    "Warp trails and the galaxy row must produce finite vertices.");
            return new Dictionary<int, float>(SelectionSpaceArt.GalaxyRadii);
        }
        private static void CheckGalaxySilhouettes()
        {
            var mesh = new VertexHelper();
            var chapter = new SpinChapter { Number = 1, Primary = new Color(1, 1, 1), Secondary = new Color(1, 1, 1) };
            GalaxyArt.Draw(mesh, Vector2.zero, 1f, chapter, 0f);
            Check(mesh.DiscCenters.Exists(point => point.magnitude < .2f), "The spiral must contain dust near its core.");

            mesh.Clear();
            chapter.Number = 2;
            GalaxyArt.Draw(mesh, Vector2.zero, 1f, chapter, 0f);
            float tilt = 24f * Mathf.Deg2Rad;
            Vector2 axis = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
            Check(mesh.DiscCenters.Exists(point => Vector2.Dot(point, axis) > .32f)
                && mesh.DiscCenters.Exists(point => Vector2.Dot(point, axis) < -.32f)
                && mesh.DiscCenters.TrueForAll(point => Math.Abs(Vector2.Dot(point, axis)) > .31f),
                "The interacting galaxies must have two separate dust concentrations along their shared axis.");

            mesh.Clear();
            chapter.Number = 3;
            GalaxyArt.Draw(mesh, Vector2.zero, 1f, chapter, 0f);
            Check(mesh.DiscCenters.Count > 0 && mesh.DiscCenters.TrueForAll(point => point.magnitude > .33f),
                "The ring galaxy must leave an opening at its center.");
        }
        private static void CheckVisibleGalaxyWindow()
        {
            var galaxies = new List<ChapterGalaxy>();
            for (int index = 0; index < 8; index++)
                galaxies.Add(new ChapterGalaxy { Chapter = new SpinChapter { Number = index + 1, Primary = new Color(index + 1, 0, 0) } });
            foreach (Rect bounds in new[] { new Rect(1024, 768), new Rect(1920, 1080), new Rect(3440, 1440) })
            {
                var map = new GalaxyMapGraphic();
                map.rectTransform.rect = bounds;
                map.Configure(galaxies);
                map.Present(1f, 3, Vector2.zero, 357f, 0f);
                var mesh = new VertexHelper();
                Dictionary<int, float> radii = Render(map, mesh);
                var centers = SelectionSpaceArt.GalaxyCenters;
                Check(radii.Count == 5 && centers[1].x == bounds.xMin && centers[5].x == bounds.xMax,
                    "Only five destinations should be rendered, with the outer two centered on the screen edges.");
                for (int index = 2; index <= 4; index++)
                    Check(Math.Abs(centers[index].x - bounds.center.x) + radii[index] * 1.5f <= bounds.width * .5f,
                        "The selected galaxy and its immediate neighbors must fit inside the viewport.");

                map.Present(1f, 4, Vector2.zero, 357f, 0f);
                for (int frame = 0; frame < 18; frame++)
                {
                    Call(map, "LateUpdate");
                    Check(Render(map, mesh).Count <= 5, "Scrolling must not reveal a sixth destination.");
                }
            }
        }
        public static string Execute()
        {
            CheckGalaxySilhouettes();
            CheckVisibleGalaxyWindow();
            var buffer = new SelectionInputBuffer();
            buffer.Navigate(-1, 0, 0); buffer.Navigate(0, 0, .01);
            Check(buffer.Consume(.02).Horizontal == -1 && buffer.Consume(.03).Direction == 0,
                "A short press must be preserved exactly once.");
            buffer.Navigate(0, 1, 1);
            Check(buffer.Consume(1).Direction == -1 && buffer.Consume(1.35).Direction == 0,
                "W must retain previous-stage behavior and respect repeat delay.");
            Check(buffer.Consume(1.37).Vertical == 1 && buffer.Consume(1.4).Vertical == 0,
                "Held navigation must repeat at a controlled rate.");
            buffer.Navigate(1, -1, 2);
            SelectionInputFrame diagonal = buffer.Consume(2);
            Check(diagonal.Horizontal == 1 && diagonal.Vertical == -1, "Diagonal directions must retain both axes.");
            buffer.Start(); buffer.Confirm(); buffer.Cancel();
            SelectionInputFrame pressed = buffer.Consume(2.01);
            Check(pressed.Started && pressed.Confirmed && pressed.Cancelled, "Actions must survive until consumed.");
            Check(!buffer.Consume(2.02).Started, "Title-start must never repeat as a held action.");
            buffer.Reset();
            Check(buffer.Consume(4).Direction == 0, "Focus loss must clear held navigation.");
            for (int press = 0; press < 8; press++)
            {
                int vertical = press % 2 == 0 ? 1 : -1;
                double time = 5 + press * .05;
                buffer.Navigate(0, vertical, time); buffer.Navigate(0, 0, time + .005);
                Check(buffer.Consume(time + .01).Vertical == vertical,
                    "Rapid separate W/S presses must not wait for the held-input repeat delay.");
            }

            var input = new SelectionMenuInput();
            var pointerInput = new InputSystemUIInputModule();
            Set(input, "pointerInput", pointerInput);
            Call(input, "Awake"); Call(input, "OnEnable");
            Check(pointerInput.Assignments == 1 && pointerInput.actionsAsset != null,
                "The static UI input module must receive pointer/click actions when unconfigured.");
            var startAction = InputAction.Created["Selection Start"];
            Check(startAction.Bindings.Contains("<Keyboard>/anyKey") && startAction.Bindings.Contains("<Mouse>/leftButton"),
                "Title must accept arbitrary keyboard input and a mouse click.");
            startAction.Press();
            Check(input.Consume().Started && !input.Consume().Started, "One start press must only be consumed once.");
            InputAction.Created["Selection Navigate"].Press(new Vector2(.707f, .707f));
            SelectionInputFrame navigation = input.Consume();
            Check(navigation.Horizontal == 1 && navigation.Vertical == 1, "Input actions must preserve 2D navigation.");
            Call(input, "OnApplicationFocus", false);
            Time.unscaledTimeAsDouble = 10;
            Check(input.Consume().Direction == 0, "Losing focus must clear pending and held actions.");
            Call(input, "OnDisable");
            foreach (InputAction action in InputAction.Created.Values) Check(!action.Enabled, "Disabled menus must release actions.");
            Call(input, "OnDestroy");
            InputAction.Created.Clear();
            var configuredPointer = new InputSystemUIInputModule { actionsAsset = new object() };
            var configuredInput = new SelectionMenuInput();
            Set(configuredInput, "pointerInput", configuredPointer); Call(configuredInput, "Awake");
            Check(configuredPointer.Assignments == 0, "Existing UI input actions must be preserved.");
            Call(configuredInput, "OnDestroy");

            var galaxies = new List<ChapterGalaxy>();
            for (int index = 0; index < 3; index++)
                galaxies.Add(new ChapterGalaxy { Chapter = new SpinChapter { Number = index + 1, Primary = new Color(index + 1, 0, 0) } });
            var map = new GalaxyMapGraphic();
            map.Configure(galaxies);
            var mesh = new VertexHelper();
            int editorIndex = GalaxyMapGraphic.MapEditorIndex;
            map.Present(1, 0, Vector2.zero, 357, 0f);
            foreach (Rect bounds in new[] { new Rect(1440, 900), new Rect(1920, 1080), new Rect(1024, 768) })
            {
                map.rectTransform.rect = bounds;
                Dictionary<int, float> radii = Render(map, mesh);
                var centers = SelectionSpaceArt.GalaxyCenters;
                Check(radii.Count == 4 && centers[editorIndex].x < centers[0].x && centers[0].x == bounds.center.x
                    && centers[0].x < centers[1].x && centers[1].x < centers[2].x,
                    "The initial row must show the black hole, centered chapter one, chapter two and chapter three in order.");
                float gap = centers[1].x - centers[0].x;
                Check(gap > 320f * GalaxyArt.ViewScale(bounds) && Math.Abs(centers[0].x - centers[editorIndex].x - gap) < .001f,
                    "The spacing must be wider, with the black hole one equally spaced slot left of chapter one.");
                Check(centers[2].x == bounds.xMax, "Chapter three must peek in from the right edge at the title start.");
                foreach (Vector2 center in centers.Values)
                    Check(center.y == bounds.center.y, "All initial destinations must share the same horizontal row.");
                Check(radii[0] > 190f * GalaxyArt.ViewScale(bounds) && radii[0] > radii[editorIndex] && radii[1] == radii[2]
                    && SelectionSpaceArt.GalaxyOpacities[1] < SelectionSpaceArt.GalaxyOpacities[0] * .18f,
                    "The centered galaxy must be enlarged and its neighbors' detail must fade further.");
            }
            map.rectTransform.rect = new Rect(1440, 900);
            map.Present(1, 1, Vector2.zero, 357, 0f);
            Dictionary<int, float> previous = null;
            for (int frame = 0; frame < 30; frame++)
            {
                Dictionary<int, float> radii = Render(map, mesh);
                Check(radii.ContainsKey(0) && radii.ContainsKey(1), "Both departure and arrival galaxies must remain observable.");
                if (previous != null)
                {
                    Check(radii[0] < previous[0], "The previous galaxy must recede throughout selection travel.");
                    Check(radii[1] > previous[1] && radii[2] == previous[2],
                        "The next galaxy must grow during selection travel while other galaxies keep their size.");
                }
                previous = radii;
                if (!map.IsTravelling) break;
                Call(map, "LateUpdate");
            }
            Check(!map.IsTravelling && SelectionSpaceArt.GalaxyCenters[1].x == map.rectTransform.rect.center.x,
                "The next galaxy must land in the center.");
            map.Present(1.5f, 1, Vector2.zero, 357, 0f);
            Check(Render(map, mesh)[0] < previous[0], "Entering a chapter must send other galaxies farther away.");

            var titleSpace = new GalaxyMapGraphic(); titleSpace.Configure(galaxies);
            titleSpace.Present(0, 0, Vector2.zero, 357, 1f);
            for (int frame = 0; frame < 120; frame++) Call(titleSpace, "LateUpdate");
            Render(titleSpace, mesh);
            Check(Get<float>(titleSpace, "driftSpeed") > 50 && mesh.currentVertCount > 4,
                "Title travel must reach high speed and draw extended light trails.");
            titleSpace.Present(1, 0, Vector2.zero, 357, 0f);
            for (int frame = 0; frame < 60; frame++) Call(titleSpace, "LateUpdate");
            float stoppedAt = Get<float>(titleSpace, "driftDistance");
            for (int frame = 0; frame < 60; frame++) Call(titleSpace, "LateUpdate");
            Render(titleSpace, mesh);
            Check(Get<float>(titleSpace, "driftSpeed") == 0 && Get<float>(titleSpace, "driftDistance") == stoppedAt,
                "Observation must stop travel completely after title exit.");
            Check(mesh.currentVertCount == 4, "Title light trails must disappear during galaxy observation.");
            var resumed = new GalaxyMapGraphic(); resumed.Configure(galaxies);
            resumed.Present(2, 2, Vector2.zero, 357, 0f);
            Check(!resumed.IsTravelling && Get<float>(resumed, "driftSpeed") == 0,
                "Gameplay return must restore its galaxy without title travel.");

            var root = new GameObject("Shared design", typeof(RectTransform), typeof(SelectionJourney));
            var oldTitle = new GameObject("Title content", typeof(RectTransform), typeof(CanvasGroup));
            oldTitle.transform.SetParent(root.transform, false);
            var observationObject = new GameObject("Observation", typeof(RectTransform), typeof(GalaxyMapGraphic));
            observationObject.transform.SetParent(root.transform, false);
            var info = new GameObject("Galaxy details", typeof(RectTransform), typeof(CanvasGroup));
            info.transform.SetParent(root.transform, false);
            var number = new GameObject("Number", typeof(RectTransform), typeof(Text));
            var name = new GameObject("Name", typeof(RectTransform), typeof(Text));
            var description = new GameObject("Description", typeof(RectTransform), typeof(Text));
            foreach (GameObject label in new[] { number, name, description })
                label.transform.SetParent(info.transform, false);
            var prompt = new GameObject("Start prompt", typeof(RectTransform), typeof(Text));
            prompt.transform.SetParent(oldTitle.transform, false);
            var title = new TitleScreenView();
            Set(title, "host", root.transform); Set(title, "design", root.transform);
            Set(title, "content", oldTitle.GetComponent<CanvasGroup>());
            Set(title, "prompt", prompt.GetComponent<Text>());
            Check(title.Initialize(), "The bound title overlay must initialize.");
            Check(title.Initialize() && oldTitle.transform.Children.Count == 1,
                "Initializing the title must retain its authored labels without creating duplicates.");
            var journey = root.GetComponent<SelectionJourney>();
            var catalog = new SpinStageCatalog();
            catalog.Chapters.AddRange(new[] { galaxies[2].Chapter, galaxies[0].Chapter, galaxies[1].Chapter });
            Set(journey, "catalog", catalog);
            InputAction.Created.Clear();
            var journeyInput = new SelectionMenuInput(); Call(journeyInput, "Awake"); Call(journeyInput, "OnEnable");
            Set(journey, "menuInput", journeyInput);
            Set(journey, "space", observationObject.GetComponent<GalaxyMapGraphic>());
            Set(journey, "chapterInfo", info.GetComponent<CanvasGroup>());
            Set(journey, "chapterNumber", number.GetComponent<Text>());
            Set(journey, "chapterName", name.GetComponent<Text>());
            Set(journey, "chapterDescription", description.GetComponent<Text>());
            Set(journey, "title", title);
            Set(journey, "stages", new StageSelectView());
            Set(journey, "levelMap", new SolarSystemMapGraphic());
            galaxies[0].Chapter.Description = "First galaxy description";
            galaxies[1].Chapter.Description = "Second galaxy description";
            title.Present(0);
            Check(info.transform.parent == root.transform && description.activeInHierarchy && description.GetComponent<Text>().enabled,
                "Authored galaxy descriptions must stay visible when the title overlay is hidden.");
            Call(journey, "Start");
            Check(description.GetComponent<Text>().text == "First galaxy description",
                "The lowest chapter number must be first even if the catalog arrives in a different order.");
            Set(journey, "chapterIndex", 1); Call(journey, "RefreshChapterInfo");
            Check(description.GetComponent<Text>().text == "Second galaxy description", "Toggling galaxies must refresh their descriptions.");
            Call(journey, "Apply");
            Check(!info.activeSelf && info.GetComponent<CanvasGroup>().alpha == 0f,
                "The title page must hide galaxy information.");
            Type pageType = typeof(SelectionJourney).GetNestedType("Page", BindingFlags.NonPublic);
            var observation = observationObject.GetComponent<GalaxyMapGraphic>();
            for (int frame = 0; frame < 120; frame++)
            { Call(journey, "Apply"); Call(observation, "LateUpdate"); }
            var journeyBuffer = Get<SelectionInputBuffer>(journeyInput, "buffer");
            journeyBuffer.Start(); Call(journey, "Update");
            Check(Get<int>(journey, "chapterIndex") == 0 && description.GetComponent<Text>().text == "First galaxy description",
                "Starting from the title must recenter chapter one and restore its description.");
            float layoutGone = -1, warpGone = -1, galaxyVisible = -1, galaxyReadable = -1;
            float descriptionVisible = -1;
            bool sawGalaxyFade = false;
            float transitionFinished = -1;
            for (int frame = 0; frame <= 300; frame++)
            {
                Call(journey, "Update"); Call(observation, "LateUpdate");
                float elapsed = (frame + 1) * Time.unscaledDeltaTime;
                if (transitionFinished < 0 && Get<float>(journey, "travel") >= 1f) transitionFinished = elapsed;
                Dictionary<int, float> renderedGalaxies = Render(observation, mesh);
                if (galaxyReadable < 0 && SelectionSpaceArt.GalaxyOpacities.TryGetValue(0, out float opacity) && opacity >= .16f)
                    galaxyReadable = elapsed;
                if (SelectionSpaceArt.GalaxyOpacities.TryGetValue(0, out float fadingOpacity)
                    && fadingOpacity > .001f && fadingOpacity < .799f) sawGalaxyFade = true;
                if (layoutGone < 0 && oldTitle.GetComponent<CanvasGroup>().alpha == 0f) layoutGone = elapsed;
                if (warpGone < 0 && mesh.currentVertCount == 4) warpGone = elapsed;
                if (renderedGalaxies.Count > 0)
                {
                    if (galaxyVisible < 0) galaxyVisible = elapsed;
                    Check(oldTitle.GetComponent<CanvasGroup>().alpha == 0f && mesh.currentVertCount == 4,
                        "Galaxies must not appear before the title and warp have disappeared.");
                }
                if (info.activeSelf)
                {
                    if (descriptionVisible < 0) descriptionVisible = elapsed;
                    Check(!observation.IsTravelling && Math.Abs(info.GetComponent<CanvasGroup>().alpha - observation.RevealProgress) < .0001f,
                        "Settled galaxy descriptions must follow the galaxy fade without a separate page-entry delay.");
                }
                if (observation.RevealProgress == 0f) Check(!info.activeSelf, "Descriptions must stay hidden before the galaxies appear.");
            }
            Check(layoutGone >= 0f && layoutGone <= .15f && warpGone >= layoutGone
                && galaxyVisible >= warpGone && galaxyVisible <= .45f && transitionFinished <= .75f,
                "Title, warp and galaxy phases must remain ordered without a long entry delay.");
            Check(sawGalaxyFade && galaxyReadable > galaxyVisible,
                "The galaxy must fade in smoothly rather than appear at full brightness in one frame.");
            Check(descriptionVisible >= galaxyVisible && descriptionVisible <= galaxyVisible + .05f,
                "Galaxy information must appear with the first galaxy without a slide delay.");

            foreach (float delta in new[] { 1f / 30f, 1f / 60f, 1f / 144f })
            foreach (bool confirmGalaxy in new[] { false, true })
            {
                Time.unscaledDeltaTime = delta;
                Set(journey, "page", Enum.Parse(pageType, "Title"));
                Set(journey, "depth", 0f); Set(journey, "travel", 1f);
                Set(journey, "chapterIndex", 0); Call(journey, "RefreshChapterInfo");
                journeyBuffer.Reset(); Call(journey, "Apply");
                journeyBuffer.Start(); journeyBuffer.Confirm(); Call(journey, "Update");
                Check(Get<object>(journey, "page").ToString() == "Chapters",
                    "The title-start key must not also confirm the first galaxy");
                float elapsed = 0f;
                while (observation.RevealProgress < .12f && elapsed < 1f)
                {
                    Call(journey, "Update"); Call(observation, "LateUpdate");
                    elapsed += delta;
                }
                Check(elapsed <= .5f && Get<float>(journey, "travel") < 1f && !observation.IsTravelling,
                    "The first visible galaxy must be ready before the intro fade finishes");
                if (confirmGalaxy)
                {
                    journeyBuffer.Confirm(); Call(journey, "Update");
                    Check(Get<object>(journey, "page").ToString() == "Stages",
                        "A visible galaxy ignored confirmation during the remaining intro fade");
                }
                else
                {
                    journeyBuffer.Navigate(1, 0, 30); journeyBuffer.Navigate(0, 0, 30.01);
                    Call(journey, "Update");
                    Check(Get<int>(journey, "chapterIndex") == 1,
                        "A visible galaxy ignored navigation during the remaining intro fade");
                }
            }
            Time.unscaledDeltaTime = 1f / 60f;
            Set(journey, "page", Enum.Parse(pageType, "Chapters"));

            Set(journey, "chapterIndex", 0); Set(journey, "depth", .75f); Set(journey, "travel", .7f);
            observation.Present(0f, 0, Vector2.zero, 357, 0f);
            Call(journey, "RefreshChapterInfo"); Call(journey, "Apply");
            Check(info.activeSelf && info.GetComponent<CanvasGroup>().alpha > 0f && info.GetComponent<CanvasGroup>().alpha < 1f
                && Math.Abs(info.GetComponent<CanvasGroup>().alpha - observation.RevealProgress) < .0001f,
                "The first galaxy's description must fade with it while the page-entry timeline is still finishing.");
            Set(journey, "depth", 1f); Set(journey, "travel", 1f);

            Set(journey, "chapterIndex", 0); Call(journey, "RefreshChapterInfo");
            for (int frame = 0; frame < 240; frame++)
            { Call(journey, "Apply"); Call(observation, "LateUpdate"); }
            journeyBuffer.Navigate(0, 1, 20); journeyBuffer.Navigate(0, 0, 20.005); Call(journey, "Update");
            Check(Get<int>(journey, "chapterIndex") == 0 && !observation.IsTravelling,
                "Vertical input must leave the horizontal selection in place.");
            journeyBuffer.Navigate(1, 0, 20.02); journeyBuffer.Navigate(0, 0, 20.025); Call(journey, "Update");
            Check(Get<int>(journey, "chapterIndex") == 1 && observation.IsTravelling,
                "Moving right from chapter one must select chapter two.");
            Call(observation, "LateUpdate");
            float atReversal = Get<float>(observation, "scrollPosition");
            journeyBuffer.Navigate(-1, 0, 20.05); journeyBuffer.Navigate(0, 0, 20.055); Call(journey, "Update");
            Check(Get<int>(journey, "chapterIndex") == 0 && Get<float>(observation, "scrollPosition") == atReversal,
                "Moving left must retarget an unfinished slide without jumping its current position.");
            journeyBuffer.Confirm(); Call(journey, "Update");
            Check(Get<object>(journey, "page").ToString() == "Chapters", "Confirmation must still wait for the galaxy to settle.");
            Set(journey, "page", Enum.Parse(pageType, "Chapters"));
            Set(journey, "depth", 1f);
            foreach ((int horizontal, int selectedGalaxy) in new[] { (1, 1), (1, 2), (1, 2), (-1, 1) })
            {
                journeyBuffer.Navigate(horizontal, 0, 21); journeyBuffer.Navigate(0, 0, 21.005); Call(journey, "Update");
                Check(Get<int>(journey, "chapterIndex") == selectedGalaxy,
                    "Horizontal navigation must move one slot at a time and stop at the right edge.");
                bool reachedObservation = false;
                for (int frame = 0; frame < 240; frame++)
                {
                    Call(journey, "Apply"); Call(title, "LateUpdate");
                    bool arrived = !observation.IsTravelling;
                    reachedObservation |= arrived;
                    Check(description.activeInHierarchy == arrived && description.GetComponent<Text>().enabled
                        && info.GetComponent<CanvasGroup>().alpha == (arrived ? 1f : 0f)
                        && oldTitle.GetComponent<CanvasGroup>().alpha == 0f,
                        "Descriptions must appear only after the galaxy row finishes moving.");
                    Check(description.GetComponent<Text>().text == galaxies[selectedGalaxy].Chapter.Description,
                        "The fully toggled galaxy must show its own description.");
                    Call(observation, "LateUpdate");
                }
                Check(reachedObservation, "Every selected galaxy must settle and reveal its description.");
            }
            Set(journey, "page", Enum.Parse(pageType, "Stages"));
            for (int frame = 0; frame <= 60; frame++)
            {
                Set(journey, "travel", frame / 60f);
                Set(journey, "depth", 1f + frame / 60f); Call(journey, "Apply");
                Check(!info.activeSelf && info.GetComponent<CanvasGroup>().alpha == 0f,
                    "Confirming a galaxy must not briefly flash its description during stage entry.");
                Check(Cursor.visible == (frame == 60), "Debug pointer must only appear after stage entry finishes.");
            }
            Set(journey, "page", Enum.Parse(pageType, "Chapters"));
            bool sawGalaxyBeforeDescription = false;
            for (int frame = 0; frame <= 60; frame++)
            {
                float progress = frame / 60f;
                Set(journey, "travel", progress);
                Set(journey, "depth", 2f - Mathf.SmoothStep(0f, 1f, progress)); Call(journey, "Apply");
                Dictionary<int, float> visibleGalaxies = Render(observationObject.GetComponent<GalaxyMapGraphic>(), mesh);
                if (visibleGalaxies.ContainsKey(1) && info.GetComponent<CanvasGroup>().alpha == 0f)
                    sawGalaxyBeforeDescription = true;
                Check(info.activeSelf == (frame == 60) && info.GetComponent<CanvasGroup>().alpha == (frame == 60 ? 1f : 0f),
                    "Returning from levels must show the galaxy before revealing its description.");
                Check(!Cursor.visible, "The debug pointer must disappear when returning to galaxy observation.");
            }
            Check(sawGalaxyBeforeDescription, "The return transition must contain a visible galaxy without a description.");
            Check(description.activeInHierarchy && info.GetComponent<CanvasGroup>().alpha == 1f,
                "Returning from stages must restore the galaxy description.");
            foreach (int expected in new[] { 0, editorIndex, editorIndex })
            {
                journeyBuffer.Navigate(-1, 0, 22); journeyBuffer.Navigate(0, 0, 22.005); Call(journey, "Update");
                Check(Get<int>(journey, "chapterIndex") == expected,
                    "Moving left must visit chapter one, then move directly to the black hole and stop there.");
            }
            Check(name.GetComponent<Text>().text == "MAP EDITOR" && number.GetComponent<Text>().text == "BLACK HOLE",
                "The leftmost destination must describe the map editor.");
            for (int frame = 0; frame < 180; frame++) Call(observation, "LateUpdate");
            Check(!observation.IsTravelling, "The black hole must settle and accept confirmation.");
            Render(observation, mesh);
            Check(SelectionSpaceArt.GalaxyCenters[editorIndex].x == observation.rectTransform.rect.center.x,
                "Selecting the black hole must also bring it to the center.");
            InputAction.Created["Selection Confirm"].Press();
            Call(journey, "Update");
            Check(MapEditorController.Opened == 1, "Confirming the black hole must open the runtime map editor.");
            InputAction.Created["Selection Confirm"].Press();
            Call(journey, "Update");
            Check(MapEditorController.Opened == 1, "Editor input must not also enter a galaxy.");
            MapEditorController.Closed();
            Check(Get<MapEditorController>(journey, "editor") == null, "Closing the editor must release galaxy navigation.");
            Call(journeyInput, "OnDisable"); Call(journeyInput, "OnDestroy");
            return "PASS: " + checks + " checks for the horizontal galaxy row, title transition, descriptions and navigation.";
        }
    }
}
'@
Add-Type -TypeDefinition ($spinHarness + [Environment]::NewLine + ($spinSources -join "`n"))
[Spin.Rhythm.GalaxyObservationChecks]::Execute()
