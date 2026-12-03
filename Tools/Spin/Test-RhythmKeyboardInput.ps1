# Exercises the production keyboard component with in-memory input and preferences, without Unity.
$ErrorActionPreference = 'Stop'
$spinProject = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinSource = @(foreach ($spinPath in @('Assets/Scripts/Gameplay/RhythmTypes.cs', 'Assets/Scripts/Gameplay/OrbitKeyState.cs', 'Assets/Scripts/Input/LaneKeyBindings.cs', 'Assets/Scripts/Input/RhythmKeyboardInput.cs')) {
    (Get-Content -Raw -LiteralPath (Join-Path $spinProject $spinPath)) -replace '(?m)^using [^;]+;\r?\n', ''
}) -join "`n"
$spinHarness = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
#pragma warning disable CS0649

namespace UnityEngine
{
    public class MonoBehaviour { public bool isActiveAndEnabled = true; }
    public sealed class SerializeField : Attribute { }
    public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }
    public static class PlayerPrefs
    {
        public static readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        public static int Saves;
        public static string GetString(string key, string fallback) => Values.TryGetValue(key, out string value) ? value : fallback;
        public static void SetString(string key, string value) => Values[key] = value;
        public static void Save() => Saves++;
    }
}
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
    public sealed class SpinTrack
    {
        public sealed class Lane
        {
            public string Id, FirstKey, SecondKey;
            public string KeyLabel(LaneKey key) => key == LaneKey.First ? FirstKey : SecondKey;
        }
        public readonly List<Lane> Lanes = new List<Lane>
        {
            new Lane { Id = "ring-1", FirstKey = "F", SecondKey = "E" },
            new Lane { Id = "ring-2", FirstKey = "J", SecondKey = "I" }
        };
    }
    public sealed class RhythmSession
    {
        public SpinTrack Track = new SpinTrack();
        public SessionState State = SessionState.Ready;
        public bool CanConfigure = true, CanAdjustTimingOffset, IsRunning;
        public int TimingOffsetMs, Controls, PressedLane = -1;
        public double PressedTime;
        public LaneKey PressedKey, ReleasedKey;
        public int ReleasedLane = -1;
        public double ReleasedTime;
        public event Action TrackChanged, StateChanged;
        public void ChangeTrack() => TrackChanged?.Invoke();
        public void ChangeState() => StateChanged?.Invoke();
        public void PressKeyAtInputTime(int lane, LaneKey key, double time)
        { PressedLane = lane; PressedKey = key; PressedTime = time; }
        public void ReleaseKeyAtInputTime(int lane, LaneKey key, double time)
        { ReleasedLane = lane; ReleasedKey = key; ReleasedTime = time; }
        public void StartRun() => Controls++;
        public void TogglePlayback() => Controls++;
        public void Pause() => Controls++;
        public void RequestExit() => Controls++;
        public void SetTimingOffset(int offset) => TimingOffsetMs = offset;
    }
    public static class KeyboardInputChecks
    {
        private static int checks;
        private static void Check(bool condition, string message)
        { checks++; if (!condition) throw new Exception(message); }
        private static void Call(RhythmKeyboardInput input, string method)
            => typeof(RhythmKeyboardInput).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(input, null);
        private static void Set(RhythmKeyboardInput input, string field, object value)
            => typeof(RhythmKeyboardInput).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(input, value);
        private static int ActiveActions => InputAction.Created.FindAll(action => action.Enabled).Count;
        private static void Tick(RhythmKeyboardInput input, Key key = Key.None)
        {
            foreach (KeyControl control in Keyboard.current.allKeys) control.wasPressedThisFrame = control.keyCode == key && key != Key.None;
            Call(input, "Update");
        }
        public static string Execute()
        {
            PlayerPrefs.Values["Spin.LaneKey.ring-1"] = "D";
            PlayerPrefs.Values["Spin.LaneKey.ring-1.Secondary"] = "S";
            PlayerPrefs.Values["Spin.LaneKey.ring-2"] = "K";
            PlayerPrefs.Values["Spin.LaneKey.ring-2.Secondary"] = "L";
            var saved = new LaneKeyBindings(); saved.Reload(new SpinTrack().Lanes, true);
            Check(saved.Label(0, LaneKey.First) == "D" && saved.Label(0, LaneKey.Second) == "S"
                && saved.Label(1, LaneKey.First) == "K" && saved.Label(1, LaneKey.Second) == "L",
                "Changing orbit pairs moved a saved binding to a different default key");
            PlayerPrefs.Values.Clear();
            var session = new RhythmSession();
            var input = new RhythmKeyboardInput();
            Set(input, "session", session);
            Set(input, "allowRebinding", true);
            int changes = 0;
            input.BindingsChanged += () => changes++;
            Call(input, "OnEnable");
            string defaultHint = input.BindingHint;
            Check(input.KeyLabel(0) == "F" && input.KeyLabel(1) == "J" && ActiveActions == 4, "Defaults were not loaded.");
            Check(input.KeyLabel(0, LaneKey.Second) == "E" && input.KeyLabel(1, LaneKey.Second) == "I",
                "Secondary key labels were not loaded");
            for (int slot = 0; slot < 4; slot++)
            {
                InputAction action = InputAction.Created[slot];
                Check(action.Binding == new[] { "<Keyboard>/f", "<Keyboard>/e", "<Keyboard>/j", "<Keyboard>/i" }[slot],
                    "Gameplay action bound a non-keyboard control or wrong key");
                action.Trigger(10 + slot);
                action.Release(10.1 + slot);
                Check(session.PressedLane == slot / 2 && session.PressedKey == (LaneKey)(slot % 2)
                    && session.PressedTime == 10 + slot && session.ReleasedLane == slot / 2
                    && session.ReleasedKey == (LaneKey)(slot % 2) && session.ReleasedTime == 10.1 + slot,
                    "Press/release lost its lane, key or timestamp");
            }
            Check(input.ResultLabel(new HitResult(0, HitGrade.Perfect, 0, 1, NoteKind.Tap, LaneKey.Second, 1)) == "E",
                "Fixed result label changed");
            Check(input.KeyLabel(-1) == "?" && input.KeyLabel(2) == "?", "Invalid lane labels changed.");
            InputAction.Created[0].Trigger(12.5);
            Check(session.PressedLane == 0 && session.PressedTime == 12.5, "Lane action lost its index or timestamp.");
            input.BeginRebind(0);
            Check(input.RebindingLane == 0 && ActiveActions == 0, "Rebinding left gameplay actions active.");
            Tick(input);
            Check(input.RebindingLane == 0 && PlayerPrefs.Saves == 0, "Waiting for a key changed bindings.");
            foreach (Key reserved in new[] { Key.Space, Key.R })
            {
                Tick(input, reserved);
                Check(input.RebindingLane == 0 && PlayerPrefs.Saves == 0 && session.Controls == 0,
                    "Reserved key escaped rebinding or triggered playback.");
            }
            Tick(input, Key.J);
            Check(input.KeyLabel(0) == "J" && input.KeyLabel(1) == "F", "Occupied key did not swap lanes.");
            Check(PlayerPrefs.Values["Spin.LaneKey.ring-1"] == "J" && PlayerPrefs.Values["Spin.LaneKey.ring-2"] == "F"
                && PlayerPrefs.Saves == 1, "Swapped bindings were not saved together.");
            Check(input.RebindingLane == -1 && ActiveActions == 4 && input.BindingHint == defaultHint, "Rebinding did not restore actions and hint.");
            input.BeginRebind(1);
            Tick(input, Key.A);
            Check(input.KeyLabel(0) == "J" && input.KeyLabel(1) == "A" && PlayerPrefs.Saves == 2, "Unused key changed another lane.");
            input.BeginRebind(0);
            Tick(input, Key.Escape);
            Check(input.KeyLabel(0) == "J" && PlayerPrefs.Saves == 2 && input.RebindingLane == -1 && ActiveActions == 4,
                "Cancel modified a binding or left actions disabled.");
            Check(session.Controls == 0, "Cancel also exited gameplay.");
            input.BeginRebind(1, LaneKey.Second);
            Tick(input, Key.E);
            Check(input.KeyLabel(1, LaneKey.Second) == "E" && input.KeyLabel(0, LaneKey.Second) == "I",
                "Rebinding a secondary key did not swap the occupied secondary slot");
            Check(PlayerPrefs.Values["Spin.LaneKey.ring-2.Secondary"] == "E"
                && PlayerPrefs.Values["Spin.LaneKey.ring-1.Secondary"] == "I", "Secondary keys were not persisted separately");
            input.BeginRebind(-1);
            input.BeginRebind(2);
            Check(input.RebindingLane == -1 && ActiveActions == 4, "Invalid lane entered rebinding.");
            input.BeginRebind(0);
            session.CanConfigure = false;
            session.ChangeState();
            Check(input.RebindingLane == -1 && ActiveActions == 4, "Starting playback did not cancel rebinding.");
            input.BeginRebind(0);
            Check(input.RebindingLane == -1, "Playback accepted rebinding.");
            Call(input, "OnDisable");
            Check(ActiveActions == 0, "Disable leaked lane actions.");
            int beforeDisable = changes;
            session.ChangeTrack();
            session.ChangeState();
            Check(changes == beforeDisable, "Disabled component remained subscribed.");
            session.CanConfigure = true;
            PlayerPrefs.Values["Spin.LaneKey.ring-1"] = "Space";
            PlayerPrefs.Values["Spin.LaneKey.ring-1.Secondary"] = "F";
            PlayerPrefs.Values.Remove("Spin.LaneKey.ring-2");
            PlayerPrefs.Values.Remove("Spin.LaneKey.ring-2.Secondary");
            Call(input, "OnEnable");
            Check(input.KeyLabel(0) == "F" && input.KeyLabel(1) == "J", "Reserved or duplicate saved keys lost fallback behavior.");
            session.Track.Lanes[0].FirstKey = "f";
            session.ChangeTrack();
            Check(input.KeyLabel(0) == "F", "Lowercase authored keys lost their saved binding identity.");
            session.State = SessionState.Invalid;
            session.ChangeTrack();
            Check(ActiveActions == 0 && input.KeyLabel(0) == "?", "Invalid track retained bindings or actions.");
            Call(input, "OnDisable");
            return "PASS: " + checks + " keyboard checks for timestamps, rebinding, swaps, reserved keys, cancellation, persistence and lifecycle.";
        }
    }
}
'@
Add-Type -TypeDefinition ($spinHarness + "`n" + $spinSource)
[Spin.Rhythm.KeyboardInputChecks]::Execute()
