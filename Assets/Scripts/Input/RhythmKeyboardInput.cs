using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Spin.Rhythm
{
    [DefaultExecutionOrder(-100)]
    public sealed class RhythmKeyboardInput : MonoBehaviour
    {
        private const string DefaultBindingHint = "Inner F / E. Outer J / I.";
        [SerializeField] private RhythmSession session;
        [SerializeField] private bool allowRebinding;
        private readonly LaneKeyBindings bindings = new LaneKeyBindings();
        private InputAction[] laneActions = Array.Empty<InputAction>();

        public event Action BindingsChanged;
        public int RebindingLane { get; private set; } = -1;
        public LaneKey RebindingKey { get; private set; }
        public string BindingHint { get; private set; } = DefaultBindingHint;
        internal bool EscapeHandledByEditor { get; set; }

        private void OnEnable()
        {
            if (session == null) return;
            session.TrackChanged += ReloadBindings;
            session.StateChanged += HandleStateChanged;
            ReloadBindings();
        }

        private void OnDisable()
        {
            if (session != null) session.Pause();
            DisposeLaneActions();
            if (session == null) return;
            session.TrackChanged -= ReloadBindings;
            session.StateChanged -= HandleStateChanged;
        }

        public string KeyLabel(int lane) => lane >= 0 && lane < bindings.Count
            ? KeyLabel(lane, LaneKey.First) : "?";
        public string KeyLabel(int lane, LaneKey key) => bindings.Label(lane, key);
        public string ResultLabel(HitResult result) => result.Grade == HitGrade.Miss
            ? KeyLabel(result.Lane, LaneKey.First) + "/" + KeyLabel(result.Lane, LaneKey.Second)
            : KeyLabel(result.Lane, result.Key);

        public void BeginRebind(int lane, LaneKey key = LaneKey.First)
        {
            if (!allowRebinding || !session.CanConfigure || lane < 0 || lane >= bindings.Count
                || (key != LaneKey.First && key != LaneKey.Second)) return;
            RebindingLane = lane;
            RebindingKey = key;
            DisposeLaneActions();
            BindingHint = $"Ring {lane + 1}, {KeyLabel(lane, key)}: press a key. Esc cancels.";
            BindingsChanged?.Invoke();
        }

        public void CancelRebind()
        {
            RebindingLane = -1;
            RebuildLaneActions();
            BindingHint = DefaultBindingHint;
            BindingsChanged?.Invoke();
        }

        private void HandleStateChanged()
        {
            if (!session.CanConfigure && RebindingLane >= 0) CancelRebind();
        }

        private void ReloadBindings()
        {
            DisposeLaneActions();
            RebindingLane = -1;
            if (session.Track == null || session.State == SessionState.Invalid)
            {
                bindings.Clear();
                return;
            }
            bindings.Reload(session.Track.Lanes, allowRebinding);
            BindingHint = DefaultBindingHint;
            RebuildLaneActions();
            BindingsChanged?.Invoke();
        }

        private void RebuildLaneActions()
        {
            DisposeLaneActions();
            if (!isActiveAndEnabled || RebindingLane >= 0) return;
            laneActions = new InputAction[bindings.Count * 2];
            for (int slot = 0; slot < laneActions.Length; slot++)
            {
                int capturedLane = slot / 2;
                LaneKey capturedKey = (LaneKey)(slot % 2);
                var action = new InputAction($"SpinLane{capturedLane}{capturedKey}", InputActionType.Button,
                    $"<Keyboard>/{bindings[capturedLane, capturedKey].ToString().ToLowerInvariant()}");
                action.performed += context => session.PressKeyAtInputTime(capturedLane, capturedKey, context.time);
                action.canceled += context => session.ReleaseKeyAtInputTime(capturedLane, capturedKey, context.time);
                laneActions[slot] = action;
                action.Enable();
            }
        }

        private void DisposeLaneActions()
        {
            foreach (InputAction action in laneActions) action?.Dispose();
            laneActions = Array.Empty<InputAction>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || session == null) return;
            if (RebindingLane >= 0)
            {
                UpdateRebinding(keyboard);
                return;
            }

            if (keyboard.rKey.wasPressedThisFrame) { session.StartRun(); return; }
            if (keyboard.spaceKey.wasPressedThisFrame) { session.TogglePlayback(); return; }
            if (!EscapeHandledByEditor && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (session.IsRunning) session.Pause();
                else session.RequestExit();
                return;
            }
            // The offset can change while paused, but never while notes are being played.
            if (session.CanAdjustTimingOffset)
            {
                int step = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed ? 25 : 5;
                if (keyboard.leftBracketKey.wasPressedThisFrame) session.SetTimingOffset(session.TimingOffsetMs - step);
                if (keyboard.rightBracketKey.wasPressedThisFrame) session.SetTimingOffset(session.TimingOffsetMs + step);
            }
        }

        private void UpdateRebinding(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) { CancelRebind(); return; }
            foreach (var control in keyboard.allKeys)
            {
                if (!control.wasPressedThisFrame) continue;
                if (!bindings.TryRebind(RebindingLane, RebindingKey, control.keyCode))
                {
                    BindingHint = "Space / R / Esc are reserved. Choose another key.";
                    BindingsChanged?.Invoke();
                    return;
                }
                CancelRebind();
                return;
            }
        }

    }
}
