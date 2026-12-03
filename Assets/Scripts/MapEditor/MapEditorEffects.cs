using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    public sealed partial class MapEditorController
    {
        private RectTransform chartPane, effectsPane, effectsRows;
        private Button chartTab, effectsTab, addEffectButton;
        private ScrollRect effectsScroll;
        private static readonly string[] BackdropNames =
            { "Orbit", "Prism City", "Dawn Nebula", "Gravity Drive", "Lunar Current", "Pulsar Rift" };

        private void BuildEffectsTab()
        {
            effectsPane = MapEditorUI.Rect(timelinePane, "Effects tab content", 0, 0, 0, 0);
            Stretch(effectsPane);
            addEffectButton = MapEditorUI.Button(effectsPane, "Add cue at playhead", 328, 8, 174, () => ShowEffectCue(-1), true);
            var viewport = MapEditorUI.Box(effectsPane, "Effect cue list", 0, 0, 0, 0, MapEditorUI.Panel).rectTransform;
            Stretch(viewport);
            viewport.offsetMin = new Vector2(0, TimelineFooter);
            viewport.offsetMax = new Vector2(0, -TimelineHeader);
            viewport.gameObject.AddComponent<RectMask2D>();
            effectsRows = MapEditorUI.Rect(viewport, "Cues", 0, 0, 1408, 0);
            effectsScroll = viewport.gameObject.AddComponent<ScrollRect>();
            effectsScroll.viewport = viewport;
            effectsScroll.content = effectsRows;
            effectsScroll.horizontal = false;
            effectsScroll.movementType = ScrollRect.MovementType.Clamped;
            effectsScroll.scrollSensitivity = 28;
            chartTab = MapEditorUI.Button(timelinePane, "Timeline", 1152, 8, 116, () => SetEffectsTab(false));
            effectsTab = MapEditorUI.Button(timelinePane, "Effects", 1280, 8, 116, () => SetEffectsTab(true));
            SetEffectsTab(false);
        }

        private void SetEffectsTab(bool visible)
        {
            if (visible) timeline.CancelHoldPlacement();
            chartPane.gameObject.SetActive(!visible);
            effectsPane.gameObject.SetActive(visible);
            MapEditorUI.Select(chartTab, !visible);
            MapEditorUI.Select(effectsTab, visible);
            RefreshEffectsList();
        }

        private void RefreshEffectsList()
        {
            if (!effectsPane.gameObject.activeSelf) return;
            float scroll = effectsScroll.verticalNormalizedPosition;
            foreach (Transform row in effectsRows)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            var cues = History.Document.effects;
            effectsRows.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(36, cues.Count * 40 + 4));
            addEffectButton.interactable = cues.Count < MapEffectCue.MaximumCues;
            if (cues.Count == 0)
                MapEditorUI.Label(effectsRows, "No effect cues yet.", 16, 8, 500, 24, 14);
            for (int index = 0; index < cues.Count; index++)
            {
                int cueIndex = index;
                MapEffectCue cue = cues[index];
                int y = index * 40 + 4;
                string time = FormatTime(History.Document.TimeAtBeat(cue.beat));
                var jump = MapEditorUI.Button(effectsRows,
                    $"{time}   ·   Beat {cue.beat:0.##}   ·   {BackdropNames[(int)cue.style]}   ·   Zoom {cue.zoom:0.##}×"
                    + (cue.flash > 0 ? "   ·   Flash" : ""), 8, y, 1244, () => JumpToEffect(cue.beat));
                jump.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                MapEditorUI.Button(effectsRows, "Edit", 1264, y, 124, () => ShowEffectCue(cueIndex));
            }
            effectsScroll.verticalNormalizedPosition = scroll;
        }

        private void JumpToEffect(float beat)
        {
            PausePreview();
            Seek(beat);
            RevealCursor();
        }

        private void ShowEffectCue(int index)
        {
            PausePreview();
            bool editing = index >= 0;
            var cue = editing ? History.Document.effects[index] : new MapEffectCue
            {
                beat = MapEditHistory.Snap(CursorBeat, Division), style = StageBackdropStyle.DawnNebula,
                primary = "#628EDF", secondary = "#64E5CA", energy = .7f, zoom = 1f, flashBeats = .3f
            };
            var panel = Modal(editing ? "Edit effect cue" : "Add effect cue", "The background changes on this beat. Blend controls color, energy and zoom.", 510);
            MapEditorUI.Label(panel, "Background", 294, 130, 250, 20, 14).color = MapEditorUI.Muted;
            Button style = null;
            style = MapEditorUI.Button(panel, BackdropNames[(int)cue.style], 294, 154, 260, () =>
            {
                cue.style = (StageBackdropStyle)(((int)cue.style + 1) % BackdropNames.Length);
                style.GetComponentInChildren<Text>().text = BackdropNames[(int)cue.style];
            });
            InputField Number(string name, float value, int x, int y, int width) => MapEditorUI.Field(panel, name, x, y, width,
                value.ToString("R", CultureInfo.InvariantCulture));
            var beat = Number("Start beat", cue.beat, 24, 130, 250);
            var primary = MapEditorUI.Field(panel, "Primary (#RRGGBB)", 24, 210, 250, cue.primary);
            var secondary = MapEditorUI.Field(panel, "Secondary (#RRGGBB)", 294, 210, 260, cue.secondary);
            var energy = Number("Energy (0–1)", cue.energy, 24, 290, 160);
            var blend = Number("Blend (beats)", cue.blendBeats, 208, 290, 160);
            var zoom = Number("Zoom", cue.zoom, 392, 290, 162);
            var flash = Number("Flash (0–1)", cue.flash, 24, 370, 250);
            var flashBeats = Number("Flash length (beats)", cue.flashBeats, 294, 370, 260);
            MapEditorUI.Button(panel, "Apply", 424, 452, 130, () =>
            {
                if (!TryNumber(beat.text, out cue.beat) || !TryNumber(energy.text, out cue.energy)
                    || !TryNumber(blend.text, out cue.blendBeats) || !TryNumber(zoom.text, out cue.zoom)
                    || !TryNumber(flash.text, out cue.flash) || !TryNumber(flashBeats.text, out cue.flashBeats))
                {
                    SetStatus("Enter finite numbers for the effect settings.", true);
                    return;
                }
                if (clip != null && History.Document.TimeAtBeat(cue.beat) >= clip.length)
                {
                    SetStatus("The cue must start before the song ends.", true);
                    return;
                }
                cue.primary = primary.text.Trim();
                cue.secondary = secondary.text.Trim();
                var next = History.Document.Copy();
                if (editing) next.effects.RemoveAt(index);
                next.effects.Add(cue);
                next.effects.Sort((a, b) => a.beat.CompareTo(b.beat));
                if (CommitEffects(next)) JumpToEffect(cue.beat);
            }, true);
            MapEditorUI.Button(panel, "Cancel", 276, 452, 130, HideModal);
            if (editing)
                MapEditorUI.Button(panel, "Delete", 24, 452, 110, () =>
                {
                    var next = History.Document.Copy();
                    next.effects.RemoveAt(index);
                    CommitEffects(next);
                });
        }

        private bool CommitEffects(SpinMapDocument next)
        {
            if (!History.Commit(next, out string error))
            {
                SetStatus(error, true);
                return false;
            }
            HideModal();
            RefreshDocument();
            SetStatus("Effects updated. Ctrl+S to save.");
            return true;
        }
    }
}
