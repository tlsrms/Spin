using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    public sealed partial class MapEditorController : MonoBehaviour
    {
        private static MapEditorController instance;
        private static readonly int[] Divisions = { 1, 2, 3, 4, 6, 8, 12, 16 };
        private SpinStageCatalog catalog;
        private IReadOnlyList<ChapterGalaxy> galaxies;
        private Action closed;
        private const float PreviewTop = 88, WorkspaceBottom = 866, SplitterHeight = 12;
        private const float TimelineHeader = 56, TimelineFooter = 24, MinimumTimelineHeight = 192;
        private RectTransform design, previewPane, timelinePane, splitter;
        private GameObject emptyState;
        private GameObject canvasObject, modal;
        private CanvasGroup controls;
        private AudioClip clip;
        private bool ownsClip, testing, previewing, previewLoadFailed;
        private bool followPreview;
        private string audioPath = "", mapPath = "";
        private SpinTrack appearance, previewTrack;
        private SpinMapDocument previewDocument;
        private Scene previewScene;
        private MapGameplayPreview gameplayPreview;
        private MapTimelineGraphic timeline;
        private GameObject fullPreview;
        private RawImage inlineImage, fullImage;
        private AspectRatioFitter inlineFit;
        private Text status, summary, transport, snapLabel, titleLabel, modalMessage;
        private Button tapButton, holdButton, chordButton, playButton, noteButton;
        private InputField titleField;
        private int divisionIndex = 3;
        private float splitterGrabOffset;
        private Slider positionSlider;
        private float fullscreenStartBeat;
        public MapEditHistory History { get; private set; }
        public float CursorBeat { get; private set; }
        public float FirstVisibleBeat { get; private set; }
        public float VisibleBeats { get; private set; } = 16;
        public int Division => Divisions[divisionIndex];
        public NoteKind? ActiveTool { get; private set; }
        public bool HoldTool => ActiveTool == NoteKind.Hold;
        public bool Busy { get; private set; }
        public float[] Waveform { get; private set; }
        public float AudioLength => clip != null ? clip.length : 0;
        private float LastBeat => clip == null ? 64 : Mathf.Max(0, History.Document.BeatAtTime(clip.length));
        private float FirstBeat => clip == null ? 0 : History.Document.BeatAtTime(0);

        public static MapEditorController Open(SpinStageCatalog catalog, IReadOnlyList<ChapterGalaxy> galaxies, Action closed)
        {
            if (instance != null) return instance;
            instance = new GameObject("SPIN Map Editor").AddComponent<MapEditorController>();
            instance.catalog = catalog;
            instance.galaxies = galaxies;
            instance.closed = closed;
            instance.History = new MapEditHistory(new SpinMapDocument());
            instance.BuildUI();
            instance.RefreshDocument();
            Cursor.visible = true;
            return instance;
        }

        private void BuildUI()
        {
            canvasObject = new GameObject("Editor canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            controls = canvasObject.GetComponent<CanvasGroup>();
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var backdrop = MapEditorUI.Box(canvas.transform, "Backdrop", 0, 0, 1440, 900, MapEditorUI.Background);
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero;
            design = MapEditorUI.Rect(canvas.transform, "Editor layout", 0, 0, 1440, 900);
            design.anchorMin = design.anchorMax = new Vector2(.5f, .5f);
            design.pivot = new Vector2(.5f, .5f);
            MapEditorUI.Box(design, "Menu bar", 0, 0, 1440, 72, MapEditorUI.Panel).raycastTarget = false;
            titleField = MapEditorUI.Field(design, "Map name", 20, 2, 264, "", _ => ApplyTitle());
            titleField.characterLimit = 120;
            titleLabel = MapEditorUI.Label(design, "", 292, 28, 20, 30, 18);
            MapEditorUI.Button(design, "Map", 320, 26, 120, ShowLoadMenu);
            MapEditorUI.Button(design, "START", 580, 26, 136, Playtest, true);
            playButton = MapEditorUI.Button(design, "PLAY", 724, 26, 136, TogglePlayPause, true);
            MapEditorUI.Button(design, "Map settings", 1080, 26, 136, ShowSettings);
            MapEditorUI.Button(design, "Save", 1224, 26, 80, () => ShowSaveDialog());
            MapEditorUI.Button(design, "Close", 1312, 26, 108, () => AskReplace(Close));
            MapEditorUI.Box(design, "Header rule", 0, 71, 1440, 1, MapEditorUI.Divider).raycastTarget = false;

            previewPane = MapEditorUI.Box(design, "Preview", 16, PreviewTop, 1408, 392, new Color(.035f, .035f, .035f)).rectTransform;
            previewPane.GetComponent<Image>().raycastTarget = false;
            MapEditorUI.Label(previewPane, "Preview", 12, 8, 160, 22, 13).color = MapEditorUI.Muted;
            inlineImage = GameplayImage(previewPane);
            inlineFit = inlineImage.gameObject.AddComponent<AspectRatioFitter>();
            inlineFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            inlineImage.gameObject.SetActive(false);
            var emptyRect = MapEditorUI.Rect(previewPane, "Start a map", 0, 0, 460, 96);
            emptyRect.anchorMin = emptyRect.anchorMax = emptyRect.pivot = new Vector2(.5f, .5f);
            emptyState = emptyRect.gameObject;
            var hint = MapEditorUI.Label(emptyState.transform, "Choose audio or load a map to begin.", 0, 0, 460, 30, 16);
            hint.alignment = TextAnchor.MiddleCenter;
            hint.color = MapEditorUI.Muted;
            MapEditorUI.Button(emptyState.transform, "Choose audio...", 154, 48, 152, ChooseAudio);

            splitter = MapEditorUI.Box(design, "Resize preview and timeline", 16, 480, 1408, SplitterHeight, MapEditorUI.Background).rectTransform;
            MapEditorUI.Box(splitter, "Divider", 0, 5, 1408, 1, MapEditorUI.Divider).raycastTarget = false;
            MapEditorUI.Box(splitter, "Grip", 656, 4, 96, 3, MapEditorUI.Muted).raycastTarget = false;
            var drag = splitter.gameObject.AddComponent<EventTrigger>();
            var beginDrag = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
            beginDrag.callback.AddListener(data =>
            {
                var pointer = (PointerEventData)data;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(design, pointer.position, pointer.pressEventCamera, out Vector2 local);
                splitterGrabOffset = design.rect.yMax - local.y + splitter.anchoredPosition.y;
            });
            drag.triggers.Add(beginDrag);
            var resize = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            resize.callback.AddListener(data =>
            {
                if (Busy || modal != null) return;
                var pointer = (PointerEventData)data;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(design, pointer.position, pointer.pressEventCamera, out Vector2 local);
                ResizeWorkspace(design.rect.yMax - local.y - PreviewTop - splitterGrabOffset);
            });
            drag.triggers.Add(resize);

            timelinePane = MapEditorUI.Rect(design, "Timeline workspace", 16, 492, 1408, 374);
            transport = MapEditorUI.Label(timelinePane, "", 8, 9, 300, 30, 14);
            chartPane = MapEditorUI.Rect(timelinePane, "Chart tab content", 0, 0, 0, 0);
            Stretch(chartPane);
            tapButton = MapEditorUI.Button(chartPane, "Tap [T]", 328, 8, 80, () => ToggleTool(NoteKind.Tap));
            holdButton = MapEditorUI.Button(chartPane, "Hold [H]", 416, 8, 88, () => ToggleTool(NoteKind.Hold));
            MapEditorUI.Label(chartPane, "Snap", 528, 15, 40, 24, 13).color = MapEditorUI.Muted;
            snapLabel = MapEditorUI.Button(chartPane, "", 572, 8, 72, CycleSnap).GetComponentInChildren<Text>();
            noteButton = MapEditorUI.Button(chartPane, "Note...", 672, 8, 96, ShowNoteProperties);
            MapEditorUI.Button(chartPane, "Sections...", 780, 8, 116, ShowSections);
            chordButton = MapEditorUI.Button(chartPane, "Chord [C]", 912, 8, 106, () => ToggleTool(NoteKind.Chord));
            var timelineBackground = MapEditorUI.Box(chartPane, "Timeline background", 0, TimelineHeader, 1408, 294, new Color(.075f, .075f, .075f));
            timelineBackground.raycastTarget = false;
            var timelineRect = MapEditorUI.Rect(chartPane, "Timeline", 0, TimelineHeader, 1408, 294);
            foreach (RectTransform rect in new[] { timelineBackground.rectTransform, timelineRect })
            {
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(0, TimelineFooter);
                rect.offsetMax = new Vector2(0, -TimelineHeader);
            }
            timelineRect.gameObject.AddComponent<CanvasRenderer>();
            timeline = timelineRect.gameObject.AddComponent<MapTimelineGraphic>();
            timeline.Initialize(this);
            BuildEffectsTab();
            Debug.Assert(timeline.canvasRenderer != null, "SPIN: The timeline requires a CanvasRenderer for raycasting.", this);
            var rail = MapEditorUI.Box(timelinePane, "Song position", 92, 0, 1316, 8, MapEditorUI.Divider);
            rail.rectTransform.anchorMin = rail.rectTransform.anchorMax = Vector2.zero;
            rail.rectTransform.anchoredPosition = new Vector2(92, 16);
            positionSlider = rail.gameObject.AddComponent<Slider>();
            var handle = MapEditorUI.Box(rail.transform, "Handle", 0, 0, 8, 8, MapEditorUI.Muted);
            positionSlider.handleRect = handle.rectTransform;
            positionSlider.targetGraphic = handle;
            positionSlider.direction = Slider.Direction.LeftToRight;
            positionSlider.onValueChanged.AddListener(value => { PausePreview(); Seek(Mathf.Lerp(FirstBeat, LastBeat, value)); RevealCursor(); });

            ResizeWorkspace(392);
            MapEditorUI.Box(design, "Status rule", 0, 866, 1440, 1, MapEditorUI.Divider).raycastTarget = false;
            status = MapEditorUI.Label(design, "", 20, 875, 1070, 22, 13);
            summary = MapEditorUI.Label(design, "", 1120, 875, 300, 22, 13);
            summary.alignment = TextAnchor.MiddleRight;
            summary.color = MapEditorUI.Muted;
            SetStatus("Open a map or choose audio in Map settings. F1 for shortcuts.");

            var fullRect = MapEditorUI.Rect(canvas.transform, "Fullscreen gameplay preview", 0, 0, 0, 0);
            Stretch(fullRect);
            fullPreview = fullRect.gameObject;
            fullImage = GameplayImage(fullRect);
            var stop = (RectTransform)MapEditorUI.Button(fullRect, "STOP", 0, 0, 104, StopFullscreenPreview, true).transform;
            stop.anchorMin = stop.anchorMax = new Vector2(1, 1);
            stop.anchoredPosition = new Vector2(-124, -48);
            fullPreview.SetActive(false);
        }

        private static RawImage GameplayImage(Transform parent)
        {
            var rect = MapEditorUI.Rect(parent, "Gameplay image", 0, 0, 0, 0);
            Stretch(rect);
            rect.gameObject.AddComponent<CanvasRenderer>();
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void ResizeWorkspace(float previewHeight)
        {
            float maximum = WorkspaceBottom - PreviewTop - SplitterHeight - TimelineHeader - TimelineFooter - MinimumTimelineHeight;
            previewHeight = Mathf.Clamp(previewHeight, 200, maximum);
            previewPane.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, previewHeight);
            splitter.anchoredPosition = new Vector2(16, -PreviewTop - previewHeight);
            float timelineTop = PreviewTop + previewHeight + SplitterHeight;
            timelinePane.anchoredPosition = new Vector2(16, -timelineTop);
            timelinePane.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, WorkspaceBottom - timelineTop);
            Debug.Assert(previewHeight >= 200 && timelinePane.rect.height >= TimelineHeader + TimelineFooter + MinimumTimelineHeight,
                "SPIN: Resizing must keep both work areas usable.", this);
            timeline.Refresh();
        }

        private void ShowSettings()
        {
            if (Busy) return;
            PausePreview();
            var map = History.Document;
            var panel = Modal("Map settings", "Audio and timing", 438);
            MapEditorUI.Label(panel, "Audio", 24, 126, 530, 20, 14).color = MapEditorUI.Muted;
            MapEditorUI.Label(panel, clip == null ? "No audio selected" : clip.name, 24, 154, 366, 48, 16);
            var bpm = MapEditorUI.Field(panel, "BPM", 24, 222, 250, map.bpm.ToString("R", CultureInfo.InvariantCulture));
            var offset = MapEditorUI.Field(panel, "First beat / sec", 304, 222, 250, map.firstBeatOffset.ToString("R", CultureInfo.InvariantCulture));
            var revolution = MapEditorUI.Field(panel, "Beats per revolution", 24, 300, 250, map.beatsPerRevolution.ToString("R", CultureInfo.InvariantCulture));
            MapEditorUI.Button(panel, "Choose audio...", 414, 154, 140, () =>
            {
                if (ApplyTiming(bpm.text, offset.text, revolution.text)) ChooseAudio();
            });
            MapEditorUI.Button(panel, "Apply", 424, 380, 130, () =>
            {
                if (ApplyTiming(bpm.text, offset.text, revolution.text)) HideModal();
            }, true);
            MapEditorUI.Button(panel, "Cancel", 276, 380, 130, HideModal);
        }

        private void ShowNoteProperties()
        {
            if (Busy || History.Selection.Count != 1) return;
            PausePreview();
            int index = -1;
            foreach (int selected in History.Selection) index = selected;
            SpinTrack.Note note = History.Document.notes[index];
            int lane = note.Lane;
            var panel = Modal("Note properties", "Change timing, duration or orbit.", 356);
            var beat = MapEditorUI.Field(panel, "Beat", 24, 126, 250, note.Beat.ToString("R", CultureInfo.InvariantCulture));
            var duration = MapEditorUI.Field(panel, "Hold length / beats (0 = tap)", 304, 126, 250, note.DurationBeats.ToString("R", CultureInfo.InvariantCulture));
            Button orbitChoice = null;
            orbitChoice = MapEditorUI.Button(panel, lane == 0 ? "Inner  F / E" : "Outer  J / I", 24, 216, 250, () =>
            {
                lane = 1 - lane;
                orbitChoice.GetComponentInChildren<Text>().text = lane == 0 ? "Inner  F / E" : "Outer  J / I";
            });
            MapEditorUI.Button(panel, "Delete", 24, 300, 110, () => { DeleteSelection(); HideModal(); });
            MapEditorUI.Button(panel, "Apply", 424, 300, 130, () =>
            {
                if (ApplySelectedNote(index, beat.text, duration.text, lane)) HideModal();
            }, true);
            MapEditorUI.Button(panel, "Cancel", 276, 300, 130, HideModal);
        }

        private void ShowLoadMenu()
        {
            if (Busy) return;
            HideModal();
            modal = MapEditorUI.Box(design, "Menu dismiss area", 0, 0, 1440, 900, Color.clear).gameObject;
            modal.AddComponent<Button>().onClick.AddListener(HideModal);
            var menu = MapEditorUI.Box(modal.transform, "Map menu", 320, 64, 250, 148, MapEditorUI.Panel);
            var entries = new (string label, Action action)[]
            {
                ("New map", () => AskReplace(NewDocument)),
                ("Open map...", ChooseMap),
                ("Open official stage...", ShowOfficialStages)
            };
            for (int i = 0; i < entries.Length; i++)
            {
                Action action = entries[i].action;
                var item = MapEditorUI.Button(menu.transform, entries[i].label, 10, 12 + i * 44, 230, () => { HideModal(); action(); });
                item.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            }
        }

        private void ShowSections()
        {
            if (Busy) return;
            PausePreview();
            var sections = History.Document.sections;
            var panel = Modal("Song sections", "Jump to a section or mark a new starting beat.", 650);
            Transform list = ScrollList(panel, sections.Count);
            for (int index = 0; index < sections.Count; index++)
            {
                int sectionIndex = index;
                SpinMapDocument.Section section = sections[index];
                string time = FormatTime(History.Document.TimeAtBeat(section.beat));
                var jump = MapEditorUI.Button(list, $"{time}    {section.name}", 6, index * 40 + 4, 430, () =>
                {
                    HideModal();
                    Seek(section.beat);
                    RevealCursor();
                });
                jump.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                MapEditorUI.Button(list, "Edit", 444, index * 40 + 4, 80, () => ShowSection(sectionIndex));
            }
            MapEditorUI.Button(panel, "Add at cursor", 24, 596, 150, () => ShowSection(-1)).interactable =
                sections.Count < SpinMapDocument.MaximumSections;
            MapEditorUI.Button(panel, "Close", 424, 596, 130, HideModal);
        }

        private void ShowSection(int index)
        {
            var sections = History.Document.sections;
            bool editing = index >= 0;
            var section = editing ? sections[index]
                : new SpinMapDocument.Section(MapEditHistory.Snap(CursorBeat, Division), $"Section {sections.Count + 1}");
            var panel = Modal(editing ? "Edit section" : "Add section", "A section runs to the next marker or the end of the song.", 346);
            var name = MapEditorUI.Field(panel, "Name", 24, 126, 530, section.name);
            name.characterLimit = SpinMapDocument.MaximumSectionNameLength;
            var beat = MapEditorUI.Field(panel, "Start beat (0 = first beat)", 24, 206, 250,
                section.beat.ToString("R", CultureInfo.InvariantCulture));
            MapEditorUI.Button(panel, "Apply", 424, 290, 130, () =>
            {
                if (!TryNumber(beat.text, out float start) || start < 0
                    || (clip != null && History.Document.TimeAtBeat(start) >= clip.length))
                {
                    SetStatus("Choose a beat within the song.", true);
                    return;
                }
                var next = History.Document.Copy();
                if (editing) next.sections.RemoveAt(index);
                next.sections.Add(new SpinMapDocument.Section(start, name.text.Trim()));
                next.sections.Sort((a, b) => a.beat.CompareTo(b.beat));
                ApplySections(next);
            }, true);
            if (editing)
                MapEditorUI.Button(panel, "Delete", 24, 290, 110, () =>
                {
                    var next = History.Document.Copy();
                    next.sections.RemoveAt(index);
                    ApplySections(next);
                });
            MapEditorUI.Button(panel, "Back", 276, 290, 130, ShowSections);
        }

        private void ApplySections(SpinMapDocument next)
        {
            if (!History.Commit(next, out string error))
            {
                SetStatus(error, true);
                return;
            }
            RefreshDocument();
            SetStatus("Sections updated. Ctrl+S to save.");
            ShowSections();
        }

        private void ShowShortcuts()
        {
            var panel = Modal("Keyboard shortcuts", "Mouse and keyboard editing", 594);
            MapEditorUI.Label(panel, "Space     Play / pause preview\nF5          Playtest\nT / H / C   Toggle tap / hold / chord tool\nF / J       Place on inner / outer orbit\n\nCtrl+S       Save\nCtrl+Z       Undo\nCtrl+Y       Redo\nCtrl+C / V   Copy / paste at cursor\nDelete        Delete selection\n\nShift + left drag   Select across both orbits\nHold tool           Click start, then end\nMouse wheel       Zoom at pointer\nRight drag          Pan the timeline", 24, 122, 530, 392, 17);
            MapEditorUI.Button(panel, "Close", 424, 536, 130, HideModal);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (testing)
            {
                gameplayPreview.RefreshTarget();
                if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.f5Key.wasPressedThisFrame))
                    StopFullscreenPreview();
                return;
            }
            if (History == null || Busy) return;
            Cursor.visible = true;
            if (clip != null && gameplayPreview == null && !previewLoadFailed)
            {
                StartCoroutine(LoadGameplayPreview());
                return;
            }
            gameplayPreview?.RefreshTarget();
            if (modal != null)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) HideModal();
                return;
            }
            if (gameplayPreview?.Session.IsRunning == true)
            {
                CursorBeat = Mathf.Clamp(History.Document.BeatAtTime(gameplayPreview.Session.RawSongTime), FirstBeat, LastBeat);
                if (followPreview) RevealCursor();
            }
            else if (previewing)
            {
                previewing = false;
                if (gameplayPreview?.Session.State == SessionState.Finished) CursorBeat = LastBeat;
                else if (gameplayPreview?.Session.State == SessionState.Paused)
                    CursorBeat = Mathf.Clamp(History.Document.BeatAtTime(gameplayPreview.Session.RawSongTime), FirstBeat, LastBeat);
            }
            SyncPreviewTrack();
            positionSlider.SetValueWithoutNotify(Mathf.InverseLerp(FirstBeat, LastBeat, CursorBeat));
            RefreshPlaybackButtons();
            transport.text = $"{FormatTime(History.Document.TimeAtBeat(CursorBeat))} / {FormatTime(AudioLength)}     Beat {CursorBeat:0.##}";
            timeline.Refresh();
            if (keyboard == null) return;
            bool control = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            bool textFocused = EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null;
            if (control && keyboard.sKey.wasPressedThisFrame) { ShowSaveDialog(); return; }
            if (keyboard.f5Key.wasPressedThisFrame) { Playtest(); return; }
            if (textFocused) return;
            if (keyboard.escapeKey.wasPressedThisFrame) { if (!timeline.CancelHoldPlacement()) AskReplace(Close); return; }
            if (keyboard.f1Key.wasPressedThisFrame) { ShowShortcuts(); return; }
            if (control)
            {
                if (keyboard.zKey.wasPressedThisFrame) { if (shift) Redo(); else Undo(); }
                if (keyboard.yKey.wasPressedThisFrame) Redo();
                if (effectsPane.gameObject.activeSelf) return;
                if (keyboard.cKey.wasPressedThisFrame) { History.CopySelection(); SetStatus("Selection copied."); }
                if (keyboard.vKey.wasPressedThisFrame) { PausePreview(); Changed(History.Paste(MapEditHistory.Snap(CursorBeat, Division), out string error), error); }
                if (keyboard.aKey.wasPressedThisFrame) { for (int i = 0; i < History.Document.notes.Count; i++) History.Selection.Add(i); RefreshSelection(); }
                return;
            }
            if (keyboard.spaceKey.wasPressedThisFrame) TogglePlayPause();
            if (effectsPane.gameObject.activeSelf) return;
            if (keyboard.tKey.wasPressedThisFrame) ToggleTool(NoteKind.Tap);
            if (keyboard.hKey.wasPressedThisFrame) ToggleTool(NoteKind.Hold);
            if (keyboard.cKey.wasPressedThisFrame) ToggleTool(NoteKind.Chord);
            if (keyboard.deleteKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame) DeleteSelection();
            int direction = keyboard.rightArrowKey.wasPressedThisFrame ? 1 : keyboard.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            int orbitDirection = keyboard.downArrowKey.wasPressedThisFrame ? 1 : keyboard.upArrowKey.wasPressedThisFrame ? -1 : 0;
            if (History.Selection.Count > 0) MoveSelection(direction / (float)Division, orbitDirection);
            else if (direction != 0) { PausePreview(); Seek(CursorBeat + direction / (float)Division); RevealCursor(); }
            if (keyboard.fKey.wasPressedThisFrame) AddNote(MapEditHistory.Snap(CursorBeat, Division), 0, shift || HoldTool ? 1 : 0);
            if (keyboard.jKey.wasPressedThisFrame) AddNote(MapEditHistory.Snap(CursorBeat, Division), 1, shift || HoldTool ? 1 : 0);
        }

        private bool ApplyTitle()
        {
            if (Busy || History == null) return false;
            if (History.Document.title == titleField.text) return true;
            var next = History.Document.Copy();
            next.title = titleField.text;
            bool changed = History.Commit(next, out string error);
            Changed(changed, error);
            return changed;
        }

        private bool ApplyTiming(string bpmText, string offsetText, string revolutionText)
        {
            if (!TryNumber(bpmText, out float bpm) || !TryNumber(offsetText, out float offset)
                || !TryNumber(revolutionText, out float revolution))
            { SetStatus("BPM, offset and revolution must be valid numbers.", true); return false; }
            var next = History.Document.Copy();
            if (next.bpm == bpm && next.firstBeatOffset == offset && next.beatsPerRevolution == revolution) return true;
            next.bpm = bpm; next.firstBeatOffset = offset; next.beatsPerRevolution = revolution;
            PausePreview();
            bool changed = History.Commit(next, out string error);
            Changed(changed, error);
            return changed;
        }

        private static bool TryNumber(string text, out float value) => float.TryParse(text, NumberStyles.Float,
            CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);

        private static string FormatTime(double seconds) => TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(@"m\:ss\.fff", CultureInfo.InvariantCulture);

        private void RefreshDocument()
        {
            var map = History.Document;
            CursorBeat = Mathf.Clamp(CursorBeat, FirstBeat, LastBeat);
            FirstVisibleBeat = Mathf.Clamp(FirstVisibleBeat, FirstBeat, Mathf.Max(FirstBeat, LastBeat));
            titleField.SetTextWithoutNotify(map.title);
            titleLabel.text = History.IsDirty ? "*" : "";
            int holds = 0;
            foreach (SpinTrack.Note note in map.notes) if (note.Kind == NoteKind.Hold) holds++;
            summary.text = $"{map.notes.Count} notes   /   {holds} holds";
            emptyState.SetActive(clip == null);
            UpdateToolbar(); RefreshPlaybackButtons(); RefreshSelection(); timeline.Refresh();
            RefreshEffectsList();
        }

        public void RefreshSelection()
        {
            noteButton.interactable = History.Selection.Count == 1;
            timeline.SetVerticesDirty();
        }

        private bool ApplySelectedNote(int index, string beatText, string durationText, int lane)
        {
            if (History.Selection.Count != 1 || !History.Selection.Contains(index))
            { SetStatus("Select one note to edit its properties.", true); return false; }
            if (!TryNumber(beatText, out float beat) || !TryNumber(durationText, out float duration) || duration < 0)
            { SetStatus("Beat and hold duration must be non-negative numbers.", true); return false; }
            var next = History.Document.Copy();
            SpinTrack.Note note = next.notes[index];
            NoteKind kind = duration > 0 ? NoteKind.Hold : note.Kind == NoteKind.Chord ? NoteKind.Chord : NoteKind.Tap;
            next.notes[index] = new SpinTrack.Note(beat, lane, kind, note.Key, duration);
            PausePreview();
            bool changed = History.Commit(next, out string error);
            if (changed) History.Selection.Add(index);
            Changed(changed, error);
            return changed;
        }

        public bool AddNote(float beat, int lane, float duration)
        {
            if (Busy || !ActiveTool.HasValue) return false;
            if (clip != null && History.Document.TimeAtBeat(beat + duration) >= clip.length)
            { SetStatus("The note must end before the audio ends.", true); return false; }
            bool changed = History.Add(beat, lane, duration, out string error, ActiveTool == NoteKind.Chord);
            Changed(changed, error);
            return changed;
        }
        public bool SetHoldEnd(int index, float endBeat)
        {
            if (clip != null && History.Document.TimeAtBeat(endBeat) >= clip.length)
            { SetStatus("The note must end before the audio ends.", true); return false; }
            SpinMapDocument previous = History.Document;
            bool accepted = History.ResizeHold(index, endBeat, out string error);
            Changed(!ReferenceEquals(previous, History.Document), error);
            return accepted;
        }
        public void MoveSelection(float beatDelta, int laneDelta)
        {
            if (Busy || (beatDelta == 0 && laneDelta == 0)) return;
            PausePreview();
            Changed(History.Move(beatDelta, laneDelta, out string error), error);
        }
        public void DeleteSelection() { PausePreview(); Changed(History.Delete(out string error), error); }
        private void Undo() { PausePreview(); History.Undo(); RefreshDocument(); SetStatus("Undo."); }
        private void Redo() { PausePreview(); History.Redo(); RefreshDocument(); SetStatus("Redo."); }
        private void Changed(bool changed, string error)
        {
            if (changed) { RefreshDocument(); ValidateForPlay(false); }
            else if (!string.IsNullOrEmpty(error)) SetStatus(error, true);
        }
        private void ToggleTool(NoteKind tool)
        {
            timeline.CancelHoldPlacement();
            ActiveTool = ActiveTool == tool ? (NoteKind?)null : tool;
            UpdateToolbar();
        }
        private void CycleSnap() { divisionIndex = (divisionIndex + 1) % Divisions.Length; UpdateToolbar(); }
        private void UpdateToolbar()
        {
            MapEditorUI.Select(tapButton, ActiveTool == NoteKind.Tap);
            MapEditorUI.Select(holdButton, HoldTool);
            MapEditorUI.Select(chordButton, ActiveTool == NoteKind.Chord);
            snapLabel.text = "1/" + Division * 4;
        }
        public void Seek(float beat)
        {
            CursorBeat = Mathf.Clamp(beat, FirstBeat, LastBeat);
            if (SyncPreviewTrack())
                gameplayPreview.Session.SetEditorPreviewPosition(History.Document.TimeAtBeat(CursorBeat), automatic: true);
        }
        private void RefreshPlaybackButtons()
        {
            if (playButton != null)
                playButton.GetComponentInChildren<Text>().text = gameplayPreview?.Session.IsRunning == true ? "PAUSE" : "PLAY";
        }
        public void PausePreview()
        {
            var session = gameplayPreview?.Session;
            if (clip != null && session?.IsRunning == true)
            {
                CursorBeat = Mathf.Clamp(History.Document.BeatAtTime(session.RawSongTime), FirstBeat, LastBeat);
                session.Pause();
            }
            previewing = false;
            RefreshPlaybackButtons();
        }
        private void TogglePlayPause()
        {
            if (!PreviewReady()) return;
            var session = gameplayPreview.Session;
            if (session.IsRunning) { PausePreview(); return; }
            if (CursorBeat >= LastBeat - .0001f) Seek(FirstBeat);
            session.Resume();
            previewing = true;
            followPreview = true;
            RefreshPlaybackButtons();
        }
        public void Scroll(float beats)
        {
            followPreview = false;
            FirstVisibleBeat = Mathf.Clamp(FirstVisibleBeat + beats, FirstBeat, Mathf.Max(FirstBeat, LastBeat));
            timeline.Refresh();
        }
        public void Zoom(float factor, float beat)
        {
            float anchorBeat = Mathf.Clamp(beat, FirstVisibleBeat, FirstVisibleBeat + VisibleBeats);
            float anchorPosition = (anchorBeat - FirstVisibleBeat) / VisibleBeats;
            VisibleBeats = Mathf.Clamp(VisibleBeats * factor, 1f, 64f);
            FirstVisibleBeat = Mathf.Clamp(anchorBeat - VisibleBeats * anchorPosition, FirstBeat, Mathf.Max(FirstBeat, LastBeat));
            Debug.Assert(Mathf.Approximately(FirstVisibleBeat + VisibleBeats * anchorPosition, anchorBeat)
                || FirstVisibleBeat == FirstBeat || FirstVisibleBeat == Mathf.Max(FirstBeat, LastBeat),
                "SPIN: Zoom must keep the beat under the pointer fixed unless a timeline boundary is reached.", this);
            timeline.Refresh();
        }
        private void RevealCursor()
        {
            if (CursorBeat < FirstVisibleBeat || CursorBeat > FirstVisibleBeat + VisibleBeats * .93f)
                FirstVisibleBeat = Mathf.Max(FirstBeat, CursorBeat - VisibleBeats * .15f);
        }
        internal void SetStatus(string text, bool error = false)
        {
            status.text = text;
            status.color = error ? new Color(1f, .58f, .5f) : MapEditorUI.Muted;
            if (error && modalMessage != null)
            { modalMessage.text = text; modalMessage.color = status.color; }
        }
        private void SetBusy(bool value) { Busy = value; controls.interactable = !value; }

        private bool ValidateForPlay(bool announce = true)
        {
            if (clip == null) { SetStatus("Choose audio before saving or testing.", true); return false; }
            SpinTrack track = SpinTrack.FromMap(History.Document, clip, appearance);
            bool valid = track.TryValidate(out string error, allowEmptyChart: true);
            Destroy(track);
            if (!valid) SetStatus(error, true);
            else SetStatus(announce ? "Map is ready to play." : "Unsaved changes. Ctrl+S to save.");
            return valid;
        }

        private void ShowSaveDialog(Action afterSave = null)
        {
            if (Busy || !ApplyTitle()) return;
            PausePreview();
            var map = History.Document;
            var panel = Modal("Save map", "Artist and description are optional.", 414);
            var artist = MapEditorUI.Field(panel, "Artist", 24, 126, 530, map.artist);
            artist.characterLimit = 200;
            var description = MapEditorUI.Field(panel, "Description", 24, 204, 530, map.description);
            description.lineType = InputField.LineType.MultiLineNewline;
            description.textComponent.alignment = TextAnchor.UpperLeft;
            description.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
            ((RectTransform)description.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 102);
            description.textComponent.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 98);
            bool hasSavePath = !string.IsNullOrEmpty(mapPath);
            void Save(bool saveAs)
            {
                SpinMapDocument next = History.Document;
                if (next.artist != artist.text || next.description != description.text)
                {
                    next = next.Copy();
                    next.artist = artist.text; next.description = description.text;
                }
                if (!SaveDocument(next, saveAs)) return;
                HideModal();
                afterSave?.Invoke();
            }

            if (hasSavePath)
                MapEditorUI.Button(panel, "Save", 424, 358, 130, () => Save(false), true);
            MapEditorUI.Button(panel, "Save As...", hasSavePath ? 276 : 424, 358, 130, () => Save(true), !hasSavePath);
            MapEditorUI.Button(panel, "Cancel", hasSavePath ? 128 : 276, 358, 130, HideModal);
        }

        private bool SaveDocument(SpinMapDocument next, bool saveAs)
        {
            if (Busy) return false;
            if (!next.TryValidate(out string validation)) { SetStatus(validation, true); return false; }
            // Drafts with no notes can be saved; gameplay validation still gates playtesting.
            try
            {
                PausePreview();
                string destination = mapPath;
                if (saveAs)
                {
                    string directory = string.IsNullOrEmpty(mapPath) ? MapFileStore.Root : Path.GetDirectoryName(mapPath);
                    if (!Directory.Exists(directory)) directory = MapFileStore.Root;
                    Directory.CreateDirectory(directory);
                    string fileName = string.IsNullOrEmpty(mapPath) ? "map.json" : Path.GetFileName(mapPath);
                    destination = MapAudioFilePicker.SaveMap(directory, fileName);
                }
                if (string.IsNullOrEmpty(destination)) return false;
                string savedPath = MapFileStore.Save(next, clip, audioPath, out string savedAudio, destination);
                if (!ReferenceEquals(next, History.Document)) History.Commit(next, out _);
                mapPath = savedPath; audioPath = savedAudio;
                History.MarkSaved(); RefreshDocument();
                Debug.Assert(!History.IsDirty && History.Document.id == next.id
                    && History.Document.artist == next.artist && History.Document.description == next.description,
                    "SPIN: Saving must commit the dialog metadata and mark that revision as saved.", this);
                SetStatus("Saved: " + mapPath);
                return true;
            }
            catch (Exception error) when (FileError(error)) { SetStatus("Save failed: " + error.Message, true); return false; }
        }
        private static bool FileError(Exception error) => error is IOException || error is UnauthorizedAccessException
            || error is ArgumentException || error is NotSupportedException || error is System.Security.SecurityException;

        private void AskReplace(Action action)
        {
            if (Busy) return;
            bool validTitle = ApplyTitle();
            PausePreview();
            if (!History.IsDirty && validTitle) { action(); return; }
            RectTransform panel = Modal("Unsaved changes", "Save your current map before continuing?");
            MapEditorUI.Button(panel, "Save & continue", 24, 136, 180, () => ShowSaveDialog(action));
            MapEditorUI.Button(panel, "Discard", 220, 136, 134, () => { HideModal(); action(); });
            MapEditorUI.Button(panel, "Cancel", 370, 136, 134, HideModal);
        }
        private RectTransform Modal(string title, string message, float height = 210)
        {
            HideModal();
            modal = MapEditorUI.Box(design, "Modal shade", 0, 0, 1440, 900, new Color(0, 0, 0, .82f)).gameObject;
            var panel = MapEditorUI.Box(modal.transform, "Dialog", 430, (900 - height) * .5f, 580, height, MapEditorUI.Panel).rectTransform;
            MapEditorUI.Label(panel, title, 24, 22, 530, 32, 22);
            modalMessage = MapEditorUI.Label(panel, message, 24, 65, 530, 55, 16);
            modalMessage.color = MapEditorUI.Muted;
            return panel;
        }
        private void HideModal()
        {
            modalMessage = null;
            if (modal != null) { modal.SetActive(false); Destroy(modal); modal = null; }
        }
        private void ChooseAudio()
        {
            if (Busy) return;
            PausePreview();
            try
            {
                string path = MapAudioFilePicker.Open();
                if (string.IsNullOrEmpty(path)) return;
                HideModal();
                StartCoroutine(LoadAudio(path, null));
            }
            catch (Exception error) when (FileError(error)) { SetStatus("Cannot choose audio: " + error.Message, true); }
        }

        private void ChooseMap()
        {
            if (Busy) return;
            PausePreview();
            try
            {
                Directory.CreateDirectory(MapFileStore.Root);
                string directory = string.IsNullOrEmpty(mapPath) ? MapFileStore.Root : Path.GetDirectoryName(mapPath);
                if (!Directory.Exists(directory)) directory = MapFileStore.Root;
                string path = MapAudioFilePicker.OpenMap(directory);
                if (!string.IsNullOrEmpty(path)) AskReplace(() => StartCoroutine(LoadMap(path)));
            }
            catch (Exception error) when (FileError(error)) { SetStatus("Cannot open map: " + error.Message, true); }
        }

        private Transform ScrollList(RectTransform panel, int rows)
        {
            var viewport = MapEditorUI.Box(panel, "Viewport", 24, 128, 530, 450, MapEditorUI.Background);
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = MapEditorUI.Rect(viewport.transform, "Entries", 0, 0, 530, Mathf.Max(450, Mathf.Min(500, rows) * 40));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform; scroll.content = list;
            scroll.horizontal = false; scroll.scrollSensitivity = 28;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return list;
        }
        private static void AddRow(Transform list, int row, string label, Action action)
        {
            var button = MapEditorUI.Button(list, label, 6, row * 40 + 4, 518, () => action());
            button.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
        }

        private void ShowOfficialStages()
        {
            if (Busy) return;
            PausePreview();
            var choices = new List<SpinTrack>();
            var seen = new HashSet<SpinTrack>();
            foreach (ChapterGalaxy galaxy in galaxies)
                foreach (StageSystem system in galaxy.Systems)
                    foreach (StagePlanet stage in system.Planets)
                        if (seen.Add(stage.Track)) choices.Add(stage.Track);
            choices.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
            var panel = Modal("Official stages", "Choose a stage to edit a copy.", 650);
            Transform list = ScrollList(panel, choices.Count);
            for (int i = 0; i < Math.Min(500, choices.Count); i++)
            {
                SpinTrack track = choices[i];
                AddRow(list, i, track.DisplayName, () => AskReplace(() => OpenOfficial(track)));
            }
            MapEditorUI.Button(panel, "Close", 414, 596, 140, HideModal);
        }

        private void NewDocument()
        {
            HideModal(); ClearAudio(); appearance = null; mapPath = "";
            History = new MapEditHistory(new SpinMapDocument());
            CursorBeat = FirstVisibleBeat = 0;
            RefreshDocument(); SetStatus("New map. Choose audio to begin.");
        }
        private void OpenOfficial(SpinTrack track)
        {
            HideModal(); ClearAudio(); appearance = track; mapPath = "";
            History = new MapEditHistory(SpinMapDocument.FromTrack(track));
            clip = track.Music; ownsClip = false;
            CursorBeat = FirstVisibleBeat = FirstBeat;
            RefreshDocument();
            StartCoroutine(BuildWaveform());
        }
        private IEnumerator LoadMap(string path)
        {
            HideModal();
            SpinMapDocument next;
            string nextAudio;
            try { next = MapFileStore.Read(path, out nextAudio); }
            catch (Exception error) when (FileError(error)) { SetStatus("Import failed: " + error.Message, true); yield break; }
            yield return LoadAudio(nextAudio, loaded =>
            {
                History = new MapEditHistory(next, isSaved: true);
                appearance = null; mapPath = path;
                CursorBeat = FirstVisibleBeat = FirstBeat;
                RefreshDocument();
            });
        }

        private IEnumerator LoadAudio(string path, Action<AudioClip> loaded)
        {
            string url;
            AudioType type;
            try
            {
                MapFileStore.CheckAudioFile(path);
                path = Path.GetFullPath(path); url = new Uri(path).AbsoluteUri;
                string extension = Path.GetExtension(path).ToLowerInvariant();
                type = extension == ".wav" ? AudioType.WAV : extension == ".ogg" ? AudioType.OGGVORBIS : AudioType.MPEG;
            }
            catch (Exception error) when (FileError(error)) { SetStatus("Audio load failed: " + error.Message, true); yield break; }
            PausePreview(); SetBusy(true); SetStatus("Loading audio...");
            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(url, type))
            {
                ((DownloadHandlerAudioClip)request.downloadHandler).streamAudio = false;
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                { SetBusy(false); SetStatus("Audio load failed: " + request.error, true); yield break; }
                AudioClip nextClip = DownloadHandlerAudioClip.GetContent(request);
                if (nextClip == null || nextClip.length <= 0 || nextClip.length > MapFileStore.MaximumAudioSeconds)
                { if (nextClip != null) Destroy(nextClip); SetBusy(false); SetStatus("Audio must be shorter than 20 minutes.", true); yield break; }
                ClearAudio(); clip = nextClip; ownsClip = true; audioPath = path;
                clip.name = Path.GetFileName(path);
                if (loaded != null) loaded(clip);
                else
                {
                    var next = History.Document.Copy(); next.audioFile = Path.GetFileName(path);
                    // shortcut: replacing audio resets undo, retain previous clips when audio undo is needed.
                    History = new MapEditHistory(next); RefreshDocument();
                }
            }
            yield return BuildWaveform();
            SetBusy(false);
            if (Waveform != null) ValidateForPlay();
        }

        private IEnumerator BuildWaveform()
        {
            Waveform = new float[4096];
            if (clip == null) yield break;
            SetBusy(true);
            var samples = new float[4096 * clip.channels];
            bool readable = true;
            for (int frame = 0, batch = 0; frame < clip.samples; frame += 4096, batch++)
            {
                if (!clip.GetData(samples, frame)) { readable = false; break; }
                int count = Math.Min(4096, clip.samples - frame);
                for (int i = 0; i < count; i += 4)
                {
                    int bucket = (int)((long)(frame + i) * Waveform.Length / clip.samples);
                    for (int channel = 0; channel < clip.channels; channel++)
                    {
                        float sample = samples[i * clip.channels + channel];
                        if (!float.IsNaN(sample) && !float.IsInfinity(sample))
                            Waveform[bucket] = Mathf.Max(Waveform[bucket], Mathf.Clamp01(Mathf.Abs(sample)));
                    }
                }
                if (batch % 32 == 0) { timeline.Refresh(); yield return null; }
            }
            if (!readable) { Waveform = null; SetStatus("Waveform unavailable. Preview still works; load a local audio file to export.", true); }
            else SetStatus("Audio loaded. Click a lane to place a note; drag in HOLD mode to set its length.");
            SetBusy(false);
        }

        private void ClearAudio()
        {
            PausePreview();
            gameplayPreview?.Session.ClearEditorTrack();
            if (previewTrack != null) Destroy(previewTrack);
            previewTrack = null;
            previewDocument = null;
            inlineImage.gameObject.SetActive(false);
            if (ownsClip && clip != null) Destroy(clip);
            clip = null; ownsClip = false; audioPath = ""; Waveform = null;
        }

        private void OnApplicationFocus(bool focused) { if (!focused && !testing) PausePreview(); }

        private IEnumerator LoadGameplayPreview()
        {
            if (catalog == null || !Application.CanStreamedLevelBeLoaded(catalog.GameplayScene))
            {
                previewLoadFailed = true;
                SetStatus("Add the gameplay scene to the Build Profile to preview maps.", true);
                yield break;
            }
            SetBusy(true);
            SceneManager.sceneLoaded += CaptureGameplayScene;
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(catalog.GameplayScene, LoadSceneMode.Additive); }
            catch (Exception error) { Debug.LogException(error, this); }
            if (operation != null) yield return operation;
            SceneManager.sceneLoaded -= CaptureGameplayScene;
            previewLoadFailed = gameplayPreview == null;
            if (previewLoadFailed)
            {
                if (previewScene.IsValid() && previewScene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(previewScene);
                SetStatus("Could not open the gameplay preview. Check the stage scene.", true);
            }
            else SyncPreviewTrack();
            SetBusy(false);
        }

        private void CaptureGameplayScene(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != catalog.GameplayScene || mode != LoadSceneMode.Additive) return;
            previewScene = scene;
            try { gameplayPreview = new MapGameplayPreview(scene, inlineImage, fullImage, inlineFit); }
            catch (Exception error)
            {
                foreach (GameObject root in scene.GetRootGameObjects()) root.SetActive(false);
                Debug.LogException(error, this);
            }
        }

        private bool SyncPreviewTrack()
        {
            if (gameplayPreview == null || clip == null) return false;
            var session = gameplayPreview.Session;
            if (previewDocument == History.Document && previewTrack != null && previewTrack.Music == clip)
                return session.Track == previewTrack;

            var old = previewTrack;
            previewDocument = History.Document;
            previewTrack = SpinTrack.FromMap(previewDocument, clip, appearance);
            bool resume = session.IsRunning;
            if (!previewTrack.TryValidate(out string error, allowEmptyChart: true))
            {
                session.ClearEditorTrack();
                if (old != null) Destroy(old);
                inlineImage.gameObject.SetActive(false);
                SetStatus(error, true);
                return false;
            }
            session.LoadTrack(previewTrack, allowEmptyChart: true);
            if (old != null) Destroy(old);
            session.SetEditorPreviewPosition(previewDocument.TimeAtBeat(CursorBeat), automatic: true);
            if (resume) session.Resume();
            inlineImage.gameObject.SetActive(true);
            return true;
        }

        private bool PreviewReady()
        {
            if (Busy || !ApplyTitle()) return false;
            if (clip == null)
            {
                SetStatus("Choose audio before previewing the map.", true);
                return false;
            }
            if (gameplayPreview == null)
            {
                SetStatus(previewLoadFailed ? "Gameplay preview is unavailable." : "The gameplay preview is loading.", true);
                return false;
            }
            return SyncPreviewTrack();
        }

        private void Playtest()
        {
            if (!PreviewReady()) return;
            PausePreview();
            if (CursorBeat >= LastBeat - .0001f) Seek(FirstBeat);
            fullscreenStartBeat = CursorBeat;
            testing = true;
            design.gameObject.SetActive(false);
            fullPreview.SetActive(true);
            gameplayPreview.SetInteractive(true);
            var session = gameplayPreview.Session;
            double time = History.Document.TimeAtBeat(fullscreenStartBeat);
            if (fullscreenStartBeat <= 0)
                session.StartRun();
            else
            {
                session.SetEditorPreviewPosition(time, automatic: false);
                session.Resume();
            }
        }

        private void StopFullscreenPreview()
        {
            if (!testing) return;
            gameplayPreview.SetInteractive(false);
            testing = false;
            fullPreview.SetActive(false);
            design.gameObject.SetActive(true);
            Seek(fullscreenStartBeat);
            RevealCursor();
            RefreshPlaybackButtons();
            SetStatus("Returned from the fullscreen preview.");
        }
        private void Close()
        {
            HideModal(); PausePreview();
            Action callback = closed;
            closed = null; instance = null;
            gameObject.SetActive(false); Destroy(gameObject);
            callback?.Invoke();
        }
        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (ownsClip && clip != null) Destroy(clip);
            SceneManager.sceneLoaded -= CaptureGameplayScene;
            gameplayPreview?.Dispose();
            if (previewScene.IsValid() && previewScene.isLoaded) SceneManager.UnloadSceneAsync(previewScene);
            if (previewTrack != null) Destroy(previewTrack);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => instance = null;
    }
}
