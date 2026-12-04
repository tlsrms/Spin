using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Phase = Spin.Rhythm.BroadcastHubContent.Phase;

namespace Spin.Rhythm
{
    public sealed class BroadcastHubController : MonoBehaviour
    {
        private enum Terminal { Closed, Listeners, Empire, Archive, Settings, CrewBlue, CrewOrange }
        private const string OpeningSeen = "Spin.Hub.Opening.v1";
        private const string FirstClearSeen = "Spin.Hub.FirstClear.v1";
        private const string ReadPrefix = "Spin.Hub.Read.";
        private const int ArchivePageSize = 6;

        [SerializeField] private SpinStageCatalog catalog;
        [SerializeField] private BroadcastHubContent content;
        [SerializeField] private BroadcastHubView view;
        [SerializeField] private SelectionMenuInput input;
        [SerializeField] private EventSystem menuEvents;
        [SerializeField, Min(0f)] private float switchDelay = .25f;
        [SerializeField, Min(.01f)] private float fadeTime = .18f;

        private readonly List<string> archive = new List<string>();
        private SpinTrack openingTrack, nextTrack;
        private BroadcastHubContent.Line[] dialogue;
        private string dialogueKey;
        private bool broadcastAfterDialogue;
        private bool transitioning;
        private int dialogueIndex = -1;
        private int pageIndex;
        private Terminal terminal;
        private Phase phase;
        private int beatIndex = -1;
        private bool inStory;
        private bool preview;
        [SerializeField] private Phase previewPhase;

        [ContextMenu("Preview Hub Phase (Play Mode)")]
        private void PreviewPhase()
        {
            if (!Application.isPlaying || transitioning || !enabled) return;
            preview = true;
            dialogueIndex = -1;
            view.HideDialogue();
            CloseTerminal();
            view.SetControls(true);
            var beat = Array.Find(content.Story, item => item.phase == previewPhase);
            SetPhase(previewPhase, beat.status);
            if (beat.lines != null) BeginDialogue(beat.lines, null, false);
        }

        private void SetPhase(Phase value, string status)
        {
            phase = value;
            view.SetPhase(value, status, nextTrack != null);
            RefreshUnread();
        }

        private void ResumeStory()
        {
            var beats = content.Story;
            int latest = -1;
            for (int i = 0; i < beats.Length; i++)
                if (beats[i].afterClear != null && StageProgressStore.Get(beats[i].afterClear).conquered)
                    latest = i;
            if (latest < 0) return;
            int first = latest;
            while (first > 0 && beats[first - 1].afterClear == beats[latest].afterClear) first--;
            for (int i = first; i <= latest; i++)
            {
                var beat = beats[i];
                string key = "Spin.Hub.Story." + beat.phase;
                if (PlayerPrefs.GetInt(key) != 0) continue;
                beatIndex = i;
                SetPhase(beat.phase, beat.status);
                inStory = BeginDialogue(beat.lines, key, false);
                if (inStory) return;
            }
            if (beatIndex != latest || phase != beats[latest].phase)
                SetPhase(beats[latest].phase, beats[latest].status);
            beatIndex = latest;
        }

        private void Start()
        {
            if (catalog == null || content == null || view == null || input == null || menuEvents == null)
            {
                Debug.LogError("SPIN: Assign the broadcast hub's catalog, content, view and input.", this);
                enabled = false;
                return;
            }

            List<ChapterGalaxy> galaxies = StageCatalogBuilder.Build(catalog);
            galaxies.Sort((left, right) => left.Chapter.Number.CompareTo(right.Chapter.Number));
            SpinChapter currentChapter = null, lastChapter = null;
            SpinTrack lastCleared = null;
            foreach (ChapterGalaxy galaxy in galaxies)
            foreach (StageSystem system in galaxy.Systems)
            for (int index = 0; index < system.Planets.Count; index++)
            {
                StagePlanet planet = system.Planets[index];
                if (openingTrack == null) openingTrack = planet.Track;
                StageProgressRecord progress = planet.Progress;
                if (progress.conquered)
                {
                    archive.Add($"{galaxy.Chapter.Number}.{system.Level.Number}.{planet.Number}    {planet.Track.DisplayName}    /    {progress.bestAccuracy:0.#}%");
                    lastCleared = planet.Track;
                    lastChapter = galaxy.Chapter;
                }
                else if (nextTrack == null && system.IsStageUnlocked(index))
                {
                    nextTrack = planet.Track;
                    currentChapter = galaxy.Chapter;
                }
            }
            if (nextTrack == null)
            {
                nextTrack = lastCleared;
                currentChapter = lastChapter;
            }

            menuEvents.sendNavigationEvents = false;
            ViewFocus(null);
            view.Initialize(currentChapter, nextTrack);
            view.SetOnAir(false);
            RefreshUnread();
            Cursor.visible = true;
            StartCoroutine(EnterRoom());
        }

        private void Update()
        {
            SelectionInputFrame frame = input.Consume();
            if (transitioning) return;
            if (dialogueIndex >= 0)
            {
                if (frame.Cancelled) SkipDialogue();
                else if (frame.Confirmed) AdvanceDialogue();
                return;
            }
            if (terminal != Terminal.Closed)
            {
                if (frame.Cancelled) CloseTerminal();
                else if (IsCameraOpen && frame.Horizontal != 0)
                    OpenCamera(frame.Horizontal < 0 ? Terminal.CrewBlue : Terminal.CrewOrange);
                else if (frame.Horizontal != 0) view.SubmitPage(frame.Horizontal);
                return;
            }

            if (frame.Cancelled) StartCoroutine(Travel(catalog.SelectionScene));
            else if (frame.Direction != 0) view.MoveFocus(menuEvents, frame.Horizontal, frame.Vertical);
            else if (frame.Confirmed)
            {
                GameObject focus = menuEvents.currentSelectedGameObject;
                if (focus == null) view.SubmitBroadcast();
                else if (focus.TryGetComponent(out Button button) && button.IsInteractable()) button.onClick.Invoke();
            }
        }

        public void OpenFrequencies()
        {
            if (CanUseDesk && phase != Phase.Shutdown && phase != Phase.Awakening)
            {
                view.LogCommand("SCAN /FREQUENCIES");
                StartCoroutine(Travel(catalog.SelectionScene, frequencies: true));
            }
        }

        public void StartBroadcast()
        {
            if (!CanUseDesk || nextTrack == null || phase == Phase.Shutdown || phase == Phase.Awakening) return;
            if (nextTrack == openingTrack && !StageProgressStore.Get(openingTrack).conquered
                && BeginDialogue(content.Opening, OpeningSeen, true)) return;
            StartCoroutine(Travel(catalog.GameplayScene, nextTrack));
        }

        private bool BeginDialogue(BroadcastHubContent.Line[] lines, string preference, bool startBroadcast)
        {
            if (lines == null || lines.Length == 0 || (preference != null && PlayerPrefs.GetInt(preference) != 0)) return false;
            dialogue = lines;
            dialogueKey = preference;
            broadcastAfterDialogue = startBroadcast;
            dialogueIndex = 0;
            view.SetControls(false);
            ViewFocus(null);
            view.ShowLine(dialogue[0]);
            return true;
        }

        public void AdvanceDialogue()
        {
            if (dialogueIndex < 0) return;
            dialogueIndex++;
            if (dialogueIndex < dialogue.Length) view.ShowLine(dialogue[dialogueIndex]);
            else FinishDialogue();
        }

        public void SkipDialogue()
        {
            if (dialogueIndex >= 0) FinishDialogue();
        }

        private void FinishDialogue()
        {
            dialogueIndex = -1;
            dialogue = null;
            if (!preview && dialogueKey != null)
            {
                PlayerPrefs.SetInt(dialogueKey, 1);
                PlayerPrefs.Save();
            }
            view.HideDialogue();
            if (broadcastAfterDialogue) StartCoroutine(Travel(catalog.GameplayScene, nextTrack));
            else
            {
                view.SetControls(true);
                if (inStory && !preview)
                {
                    inStory = false;
                    ResumeStory();
                }
            }
        }

        public void OpenListeners() => OpenTerminal(Terminal.Listeners);
        public void OpenEmpire() => OpenTerminal(Terminal.Empire);
        public void OpenArchive() => OpenTerminal(Terminal.Archive);
        public void OpenSettings() => OpenTerminal(Terminal.Settings);
        public void OpenBlueCamera() => OpenCamera(Terminal.CrewBlue);
        public void OpenOrangeCamera() => OpenCamera(Terminal.CrewOrange);

        private bool IsCameraOpen => terminal == Terminal.CrewBlue || terminal == Terminal.CrewOrange;

        private void OpenCamera(Terminal destination)
        {
            if ((!CanUseDesk && !IsCameraOpen) || terminal == destination) return;
            terminal = destination;
            view.SetControls(false);
            ViewFocus(null);
            bool blue = destination == Terminal.CrewBlue;
            view.LogCommand(blue ? "CONNECT /CAM/BLUE" : "CONNECT /CAM/ORANGE");
            view.ShowCamera(blue ? BroadcastHubContent.Speaker.Blue : BroadcastHubContent.Speaker.Orange);
        }

        public void CloseTerminal()
        {
            if (terminal == Terminal.Closed) return;
            if (IsCameraOpen) view.HideCamera();
            else view.HideTerminal();
            terminal = Terminal.Closed;
            view.SetControls(true);
            ViewFocus(null);
        }

        public void PreviousPage() => MovePage(-1);
        public void NextPage() => MovePage(1);

        private bool CanUseDesk => !transitioning && dialogueIndex < 0 && terminal == Terminal.Closed;

        private void OpenTerminal(Terminal destination)
        {
            if (!CanUseDesk) return;
            terminal = destination;
            pageIndex = 0;
            view.SetControls(false);
            ViewFocus(null);
            view.LogCommand("OPEN /" + destination.ToString().ToUpperInvariant());
            RenderTerminal();
        }

        private void MovePage(int direction)
        {
            if (terminal == Terminal.Closed) return;
            if (terminal == Terminal.Settings)
            {
                SetTimingOffset(RhythmSession.SavedTimingOffsetMs + 5 * direction);
                return;
            }
            pageIndex += direction;
            RenderTerminal();
        }

        private void SetTimingOffset(int milliseconds)
        {
            if (terminal != Terminal.Settings) return;
            RhythmSession.SaveTimingOffset(milliseconds);
            RenderTerminal();
        }

        private void RenderTerminal()
        {
            switch (terminal)
            {
                case Terminal.Listeners:
                    ShowTransmissions("LISTENER MAIL", content.ListenerMessages);
                    break;
                case Terminal.Empire:
                    ShowTransmissions("IMPERIAL WIRE", content.ImperialNews);
                    break;
                case Terminal.Archive:
                    int count = (archive.Count + ArchivePageSize - 1) / ArchivePageSize;
                    pageIndex = Mathf.Clamp(pageIndex, 0, Mathf.Max(0, count - 1));
                    int start = pageIndex * ArchivePageSize;
                    string body = count == 0 ? "No completed broadcasts." :
                        string.Join("\n", archive.GetRange(start, Mathf.Min(ArchivePageSize, archive.Count - start)));
                    view.ShowTerminal("BROADCAST ARCHIVE", body, pageIndex, count);
                    break;
                case Terminal.Settings:
                    view.ShowTimingOffset(RhythmSession.SavedTimingOffsetMs);
                    break;
            }
        }

        private void ShowTransmissions(string heading, BroadcastHubContent.Transmission[] source)
        {
            BroadcastHubContent.Transmission[] available = Array.FindAll(source, Available);
            pageIndex = Mathf.Clamp(pageIndex, 0, Mathf.Max(0, available.Length - 1));
            if (available.Length == 0)
            {
                view.ShowTerminal(heading, "No transmissions received.", 0, 0);
                return;
            }
            BroadcastHubContent.Transmission entry = available[pageIndex];
            view.ShowTerminal(heading, $"{entry.heading}\n\n{entry.body}", pageIndex, available.Length);
            if (preview || PlayerPrefs.GetInt(ReadPrefix + entry.id) != 0) return;
            PlayerPrefs.SetInt(ReadPrefix + entry.id, 1);
            PlayerPrefs.Save();
            RefreshUnread();
        }

        private void RefreshUnread() => view.PresentUnread(
            Array.Exists(content.ListenerMessages, IsUnread), Array.Exists(content.ImperialNews, IsUnread));

        private bool Available(BroadcastHubContent.Transmission entry) =>
            entry.IsAvailable && entry.fromPhase <= phase;

        private bool IsUnread(BroadcastHubContent.Transmission entry) =>
            Available(entry) && PlayerPrefs.GetInt(ReadPrefix + entry.id) == 0;

        private IEnumerator Travel(string scene, SpinTrack track = null, bool frequencies = false)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                view.SetControls(true);
                view.SetStatus("SIGNAL UNAVAILABLE");
                yield break;
            }
            transitioning = true;
            view.SetControls(false);
            ViewFocus(null);
            if (track != null)
            {
                view.SetPhase(Phase.Preparing, null, false);
                view.LogCommand("TX /CARRIER");
                yield return new WaitForSecondsRealtime(switchDelay);
                StageSelectionState.QueuePlay(track);
            }
            yield return Fade(0f, 1f);
            if (frequencies)
            {
                if (StageSelectionState.SelectedTrack == null) StageSelectionState.Select(nextTrack);
                StageSelectionState.RequestFrequencies();
            }

            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single); }
            catch (Exception error) { Debug.LogException(error, this); }
            if (operation != null)
            {
                Cursor.visible = false;
                yield break;
            }

            StageSelectionState.CancelPlay();
            StageSelectionState.ConsumeFrequencies();
            view.SetOnAir(false);
            view.SetPhase(phase, null, nextTrack != null);
            view.SetStatus("SIGNAL UNAVAILABLE");
            yield return Fade(1f, 0f);
            view.SetControls(true);
            transitioning = false;
        }

        private void ViewFocus(GameObject target) => menuEvents.SetSelectedGameObject(target);

        private IEnumerator EnterRoom()
        {
            transitioning = true;
            view.SetControls(false);
            yield return Fade(1f, 0f);
            view.SetControls(true);
            transitioning = false;
            ResumeStory();
            if (beatIndex >= 0) yield break;
            if (openingTrack != null && StageSelectionState.SelectedTrack == openingTrack
                && StageProgressStore.Get(openingTrack).conquered)
                BeginDialogue(content.FirstClear, FirstClearSeen, false);
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float elapsed = 0; elapsed < fadeTime; elapsed += Time.unscaledDeltaTime)
            {
                view.SetFade(Mathf.Lerp(from, to, elapsed / fadeTime));
                yield return null;
            }
            view.SetFade(to);
        }
    }
}
