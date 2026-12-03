# Run the actual HUD presentation logic with lightweight UI/clock doubles, without Unity.
# This checks event presentation and lifecycle; it does not verify rendered appearance.
$ErrorActionPreference = 'Stop'
$spinProject = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinPaths = @(
    'Assets/Scripts/Gameplay/RhythmTypes.cs',
    'Assets/Scripts/UI/Gameplay/JudgementPalette.cs',
    'Assets/Scripts/UI/Gameplay/ScoreDeltaPopupPool.cs',
    'Assets/Scripts/UI/Gameplay/TimingDebugFeedback.cs',
    'Assets/Scripts/UI/Gameplay/GameplayStatsHud.cs'
)
$spinSources = foreach ($spinPath in $spinPaths) {
    (Get-Content -Raw -LiteralPath (Join-Path $spinProject $spinPath)) -replace '(?m)^using [^;]+;\r?\n', ''
}
$spinHarness = @'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace UnityEngine
{
    public class Object { public static void Destroy(Object value) { } }
    public class Component : Object { public GameObject gameObject; }
    public sealed class RectTransform : Component
    {
        public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta;
        public Vector3 localScale = Vector3.one;
        public void SetParent(RectTransform parent, bool worldPositionStays) { }
    }
    public sealed class GameObject : Object
    {
        public static readonly List<GameObject> Created = new List<GameObject>();
        private readonly Dictionary<Type, Component> components = new Dictionary<Type, Component>();
        public string name;
        public int layer;
        public bool activeSelf = true;
        public RectTransform transform;
        public GameObject(string name, params Type[] types)
        {
            this.name = name;
            foreach (Type type in types)
            {
                var component = (Component)Activator.CreateInstance(type);
                component.gameObject = this;
                components[type] = component;
                if (component is RectTransform rect) transform = rect;
            }
            Created.Add(this);
        }
        public T GetComponent<T>() where T : Component => (T)components[typeof(T)];
        public void SetActive(bool value) { activeSelf = value; }
    }
    public class Font : Object { }
    public class CanvasRenderer : Component { }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 operator *(Vector3 v, float n) => new Vector3(v.x * n, v.y * n, v.z * n);
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color a, Color b, float t) => new Color(
            Mathf.Lerp(a.r,b.r,t), Mathf.Lerp(a.g,b.g,t), Mathf.Lerp(a.b,b.b,t), Mathf.Lerp(a.a,b.a,t));
    }
    public static class Time { public static float unscaledTime; }
    public static class Mathf
    {
        public static float Clamp01(float x) => Math.Max(0, Math.Min(1, x));
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Exp(float x) => (float)Math.Exp(x);
        public static float Sin(float x) => (float)Math.Sin(x);
        public static float Cos(float x) => (float)Math.Cos(x);
    }
    public enum TextAnchor { MiddleCenter, MiddleLeft }
    public enum HorizontalWrapMode { Overflow }
    public enum VerticalWrapMode { Truncate }
}
namespace UnityEngine.UI
{
    public sealed class Text : Component
    {
        public Font font;
        public int fontSize;
        public string text;
        public TextAnchor alignment;
        public Color color;
        public bool supportRichText, raycastTarget;
        public HorizontalWrapMode horizontalOverflow;
        public VerticalWrapMode verticalOverflow;
        public RectTransform rectTransform => gameObject.transform;
        public float preferredWidth => (text ?? "").Length * fontSize * .5f;
    }
}
namespace Spin.Rhythm
{
    public sealed class SpinTrack { public const int MaxLanes = 6; }
    public sealed class RhythmSession
    {
        public object Track = new object();
        public SessionState State = SessionState.Playing;
        public int Score;
        public int Combo;
        public bool IsRunning => State == SessionState.Playing || State == SessionState.CountIn;
    }
    public static class StatsHudChecks
    {
        private static int checks;
        private static void Check(bool value, string message)
        { checks++; if (!value) throw new Exception(message); }
        private static bool SameColor(Color a, Color b) => Math.Abs(a.r - b.r) < .0001f
            && Math.Abs(a.g - b.g) < .0001f && Math.Abs(a.b - b.b) < .0001f && Math.Abs(a.a - b.a) < .0001f;
        private static GameObject Find(string name) => GameObject.Created.Find(item => item.name == name);
        private static Text Label(string name) => Find(name).GetComponent<Text>();
        private static List<GameObject> Popups() => GameObject.Created.FindAll(
            item => item.name.StartsWith("Score change ") && item.activeSelf);

        public static string Execute()
        {
            var session = new RhythmSession();
            var canvas = new GameObject("Canvas", typeof(RectTransform));
            using (var hud = new GameplayStatsHud(session, canvas.transform, new Font()))
            {
                Check(Label("Score").text == "0" && Label("Combo").text == "0 combo", "Initial HUD text");
                RectTransform combo = Label("Combo").rectTransform;
                Check(combo.anchorMin.Equals(new Vector2(.5f, .5f)) && combo.anchorMax.Equals(combo.anchorMin)
                    && combo.pivot.Equals(combo.anchorMin) && combo.anchoredPosition.Equals(Vector2.zero),
                    "Combo must be centered independently of the score header.");
                Check(Label("Score").rectTransform.anchorMin.y == 1
                    && Label("Score").rectTransform.anchoredPosition.y == -44f, "Score must stay at the top.");
                Color rest = Label("Score").color;
                Check(Popups().Count == 0, "Popup visible before judgement");
                Time.unscaledTime = 1;
                session.Score = 50;
                session.Combo = 1;
                hud.ShowJudgement(new HitResult(0, HitGrade.Good, .04, 1).WithAccuracyDelta(-50));
                Check(Label("Score").text == "50", "Score not updated on event");
                Check(SameColor(Label("Score").color, JudgementPalette.Good), "Score flash uses wrong color");
                Check(Label("Score").rectTransform.localScale.y > 1, "Missing score punch");
                Check(Label("Score afterglow").color.a > 0, "Missing afterglow");
                Text first = Label("Score change 0");
                Check(first.text == "+50" && SameColor(first.color, JudgementPalette.Good), "Good must show +50 regardless of accuracy delta");
                Check(first.rectTransform.anchoredPosition.x > 0 && first.rectTransform.anchoredPosition.y < 0,
                    "Delta must sit below and right of score");

                session.Combo = 2;
                session.Score = 100;
                hud.ShowJudgement(new HitResult(1, HitGrade.Good, .04, 1).WithAccuracyDelta(0));
                Check(Popups().Count == 2 && Label("Score change 1").text == "+50" && Label("Score").text == "100",
                    "Same-frame chord lost its score or point delta");
                Check(first.rectTransform.anchoredPosition.y != Label("Score change 1").rectTransform.anchoredPosition.y,
                    "Chord deltas overlap");
                Check(Label("Combo").text == "2 combo", "Combo not updated");

                Time.unscaledTime = 2;
                hud.Update();
                Check(Popups().Count == 0 && SameColor(Label("Score").color, rest), "Feedback did not settle");
                Check(Label("Score").rectTransform.localScale.Equals(Vector3.one), "Accuracy scale did not settle");
                Check(Label("Score afterglow").color.a == 0, "Afterglow did not fade");
                session.Score = 200;
                session.Combo = 3;
                hud.ShowJudgement(new HitResult(0, HitGrade.Perfect, 0, 2));
                Check(Label("Score change 2").text == "+100" && Label("Score").text == "200",
                    "Perfect must show +100 points.");
                int objects = GameObject.Created.Count;
                session.Combo = 0;
                for (int i = 0; i < 30; i++) hud.ShowJudgement(new HitResult(0, HitGrade.Miss, double.NaN, 2).WithAccuracyDelta(-1));
                Check(GameObject.Created.Count == objects && Popups().Count == 8, "Rapid judgements must reuse bounded popup storage");
                Check(SameColor(Label("Score").color, JudgementPalette.Miss), "Missed note must flash red");
                Check(Label("Score").text == "200" && Popups().TrueForAll(item => item.GetComponent<Text>().text == "0"),
                    "Misses must award zero without reducing the score.");
                hud.ResetFeedback();
                session.State = SessionState.CountIn;
                session.Score = 0;
                hud.Update();
                Check(Popups().Count == 0 && Label("Score").text == "0", "Restart retained popup or value");
                Check(!Label("Combo").gameObject.activeSelf, "Combo overlaps the countdown.");
                Check(Label("Score").rectTransform.anchoredPosition.Equals(new Vector2(0f, -44f)), "Reset retained shake");
                hud.Hide();
                Check(!Find("Score and combo").activeSelf, "HUD hide failed");
                session.State = SessionState.Paused;
                hud.Update();
                Check(Find("Score and combo").activeSelf && Popups().Count == 0, "Paused HUD must show settled values");
                Check(Label("Combo").gameObject.activeSelf, "Paused HUD lost its centered combo.");
                session.Score = 1250;
                hud.Update();
                Check(Label("Score").text == "1,250", "Score grouping is incorrect.");
                session.State = SessionState.Invalid;
                hud.Update();
                Check(!Find("Score and combo").activeSelf, "Invalid track must hide HUD");
            }
            var debugLabel = new GameObject("Timing debug", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var feedback = new TimingDebugFeedback(debugLabel);
            Time.unscaledTime = 10f;
            feedback.Show(new HitResult(0, HitGrade.Perfect, .01, 1), "F");
            feedback.Show(new HitResult(1, HitGrade.Good, .04, 1), "J");
            Check(debugLabel.text == "F +10.00 ms   J +40.00 ms", "Timing feedback lost a chord lane.");
            feedback.Show(new HitResult(0, HitGrade.Miss, double.NaN, 2), "F");
            Check(debugLabel.text == "F -- ms" && SameColor(debugLabel.color, JudgementPalette.Miss),
                "A new note retained old lane errors or fabricated miss timing.");
            Time.unscaledTime = 10.4f;
            feedback.Update(true, .5f);
            Check(feedback.IsVisible && debugLabel.color.a > 0f && debugLabel.color.a < 1f, "Timing feedback did not fade.");
            Time.unscaledTime = 10.6f;
            feedback.Update(true, .5f);
            Check(!feedback.IsVisible && debugLabel.text == string.Empty, "Expired timing feedback remained visible.");
            feedback.Show(new HitResult(1, HitGrade.Perfect, 0, 3), "J");
            feedback.Update(false, 1f);
            Check(!feedback.IsVisible && debugLabel.text == string.Empty, "Disabled timing debug remained visible.");
            feedback.Clear();
            feedback.Show(new HitResult(0, HitGrade.Perfect, 0, 3), "F");
            Check(debugLabel.text == "F 0.00 ms", "Clearing timing feedback retained a previous run's chord.");
            feedback.Clear();
            Check(!feedback.IsVisible, "Timing clear did not reset its lifetime.");
            return "PASS: " + checks + " HUD and timing feedback checks for chords, lifetime, colors, pooling and reset (no rendered UI).";
        }
    }
}
'@
Add-Type -TypeDefinition ($spinHarness + "`n" + ($spinSources -join "`n"))
[Spin.Rhythm.StatsHudChecks]::Execute()
