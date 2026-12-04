using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Phase = Spin.Rhythm.BroadcastHubContent.Phase;

namespace Spin.Rhythm
{
    public sealed class BroadcastHubView : MonoBehaviour
    {
        [Serializable]
        private struct CrewFeed
        {
            public GameObject root;
            public Graphic shade;
            public BroadcastWindowGraphic window;
            public BroadcastMonitorGraphic monitor;

            public void SetPhase(Phase phase)
            {
                window.SetPhase(phase);
                monitor.SetPhase(phase);
            }
        }

        private static readonly string[] BootLines =
        {
            "> BOOT /SHIP/CORE",
            "MEMORY BANKS ........ OK",
            "CREW CAM BUS ........ OK",
            "RELAY RECEIVER ...... OK",
            "AI CONSOLE MOUNTED",
        };

        [SerializeField] private RectTransform frame;
        [SerializeField] private GameObject desktop, cameraPanel;
        [SerializeField] private CanvasGroup menu;
        [SerializeField] private CanvasGroup terminal;
        [SerializeField] private CanvasGroup subtitles;
        [SerializeField] private CanvasGroup curtain;
        [SerializeField] private Text galaxyName, broadcastStatus, nextTrack;
        [SerializeField] private Text terminalHeading, terminalBody, terminalPage, speaker, line;
        [SerializeField] private Text systemLog, cameraHeading;
        [SerializeField] private Graphic logCursor;
        [SerializeField] private Button broadcast, previousPage, nextPage;
        [SerializeField] private Graphic listenerLamp, newsLamp, onAirLamp;
        [SerializeField] private BroadcastConsoleGraphic radar, carrier;
        [SerializeField] private Button frequencies;
        [SerializeField] private AudioSource deviceAudio;
        [SerializeField] private AudioClip switchSound;
        [SerializeField] private CrewFeed blueFeed, orangeFeed;
        [SerializeField] private AudioSource machinery;
        [SerializeField] private AudioClip warningTone, cutoffTone, tuningTone;
        [SerializeField] private Color blueInk = new Color(.52f, .72f, 1f);
        [SerializeField] private Color orangeInk = new Color(1f, .68f, .43f);
        [SerializeField] private Color phosphor = new Color(.63f, .93f, .69f);

        private readonly Queue<string> transcript = new Queue<string>(7);
        private int bootLine;
        private float bootStarted;
        private float terminalTarget, subtitleTarget;
        private float terminalFade, subtitleFade;
        private bool newMessage, newNews;
        private Color newsInk;
        private Phase phase;
        private float changedAt;
        private float humVolume;

        public void Initialize(SpinChapter chapter, SpinTrack track)
        {
            newsInk = newsLamp.color;
            bootStarted = Time.unscaledTime;
            if (machinery != null)
            {
                humVolume = machinery.volume;
                machinery.Play();
            }
            galaxyName.text = chapter == null ? "NO SECTOR LOCK" : chapter.DisplayName;
            nextTrack.text = track == null ? "No track queued" : track.DisplayName;
            broadcast.interactable = track != null;
            blueFeed.window.SetChapter(chapter);
            orangeFeed.window.SetChapter(chapter);
            radar.SetSector(chapter != null ? chapter.Number : 0);
            foreach (Text label in frame.GetComponentsInChildren<Text>(true))
                if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public void PresentUnread(bool messages, bool news)
        {
            newMessage = messages;
            newNews = news;
        }

        public void ShowTerminal(string heading, string body, int index, int count)
        {
            terminalHeading.text = heading;
            terminalBody.text = body;
            terminalPage.text = count > 1 ? $"{index + 1:00} / {count:00}" : string.Empty;
            previousPage.gameObject.SetActive(count > 1);
            nextPage.gameObject.SetActive(count > 1);
            previousPage.interactable = index > 0;
            nextPage.interactable = index < count - 1;
            SetPanel(terminal, ref terminalTarget, true);
        }

        public void ShowTimingOffset(int offset)
        {
            ShowTerminal("TIMING OFFSET", $"Current offset    {offset:+0;-0;0} ms", 0, 0);
            previousPage.gameObject.SetActive(true);
            nextPage.gameObject.SetActive(true);
            previousPage.interactable = offset > -250;
            nextPage.interactable = offset < 250;
        }

        public void MoveFocus(EventSystem events, int horizontal, int vertical)
        {
            GameObject current = events.currentSelectedGameObject;
            Button focused = current == null ? (broadcast.IsInteractable() ? broadcast : frequencies) : current.GetComponent<Button>();
            if (focused == null) return;
            Selectable next = horizontal < 0 ? focused.FindSelectableOnLeft()
                : horizontal > 0 ? focused.FindSelectableOnRight()
                : vertical > 0 ? focused.FindSelectableOnUp() : focused.FindSelectableOnDown();
            if (next != null) next.Select();
            else if (current == null) focused.Select();
        }

        public void HideTerminal() => SetPanel(terminal, ref terminalTarget, false);

        public void ShowCamera(BroadcastHubContent.Speaker crew)
        {
            bool blue = crew == BroadcastHubContent.Speaker.Blue;
            cameraHeading.text = blue ? "CREW CAMERA / BLUE" : "CREW CAMERA / ORANGE";
            cameraHeading.color = blue ? blueInk : orangeInk;
            desktop.SetActive(false);
            blueFeed.root.SetActive(blue);
            orangeFeed.root.SetActive(!blue);
            cameraPanel.SetActive(true);
        }

        public void HideCamera()
        {
            cameraPanel.SetActive(false);
            blueFeed.root.SetActive(false);
            orangeFeed.root.SetActive(false);
            desktop.SetActive(true);
        }

        public void LogCommand(string command)
        {
            while (bootLine < BootLines.Length) AppendLog(BootLines[bootLine++]);
            AppendLog("> " + command);
        }

        private void AppendLog(string entry)
        {
            if (transcript.Count == 7) transcript.Dequeue();
            transcript.Enqueue(entry);
            systemLog.text = string.Join("\n", transcript);
        }

        public void SubmitBroadcast() => Submit(broadcast);
        public void SubmitPage(int direction) => Submit(direction < 0 ? previousPage : nextPage);

        private static void Submit(Button key)
        {
            if (key.isActiveAndEnabled && key.IsInteractable()) key.onClick.Invoke();
        }

        public void PlaySwitchSound()
        {
            if (deviceAudio != null && switchSound != null) deviceAudio.PlayOneShot(switchSound);
        }

        public void ShowLine(BroadcastHubContent.Line entry)
        {
            bool blueSpeaking = entry.speaker == BroadcastHubContent.Speaker.Blue;
            speaker.text = blueSpeaking ? "BLUE" : "ORANGE";
            speaker.color = blueSpeaking ? blueInk : orangeInk;
            line.text = entry.text;
            SetPanel(subtitles, ref subtitleTarget, true);
        }

        public void HideDialogue()
        {
            SetPanel(subtitles, ref subtitleTarget, false);
        }

        public void SetControls(bool enabled)
        {
            menu.interactable = menu.blocksRaycasts = enabled;
        }

        public void SetOnAir(bool enabled)
        {
            broadcastStatus.text = enabled ? "ON AIR" : "STANDBY";
            broadcastStatus.color = enabled ? orangeInk : phosphor;
            onAirLamp.color = enabled ? orangeInk : phosphor;
        }

        public void SetStatus(string status) => broadcastStatus.text = status;
        public void SetPhase(Phase value, string status, bool hasTrack)
        {
            phase = value;
            changedAt = Time.unscaledTime;
            broadcast.interactable = hasTrack && value != Phase.Shutdown && value != Phase.Awakening;
            frequencies.interactable = value != Phase.Shutdown && value != Phase.Awakening;
            SetOnAir(value == Phase.Preparing);
            if (!string.IsNullOrEmpty(status)) SetStatus(status);
            bool alert = value == Phase.Warning || value == Phase.Attacked || value == Phase.Shutdown;
            if (alert) broadcastStatus.color = onAirLamp.color = orangeInk;
            newsLamp.color = alert ? orangeInk : newsInk;
            if (!string.IsNullOrEmpty(status)) LogCommand(status);
            blueFeed.SetPhase(value);
            orangeFeed.SetPhase(value);
            radar.SetPhase(value);
            carrier.SetPhase(value);
            AudioClip cue = value == Phase.Shutdown ? cutoffTone :
                value == Phase.Attacked || value == Phase.Warning ? warningTone :
                value == Phase.Preparing || value == Phase.Authorized ? tuningTone : null;
            if (deviceAudio != null && cue != null) deviceAudio.PlayOneShot(cue);
        }
        public void SetFade(float opacity) => curtain.alpha = opacity;

        private static void SetPanel(CanvasGroup group, ref float target, bool open)
        {
            target = open ? 1f : 0f;
            group.interactable = group.blocksRaycasts = open;
        }

        private void LateUpdate()
        {
            var host = (RectTransform)frame.parent;
            frame.localScale = Vector3.one * Mathf.Min(host.rect.width / frame.rect.width, host.rect.height / frame.rect.height);
            float time = Time.unscaledTime;
            float age = time - changedAt;
            while (bootLine < BootLines.Length && time >= bootStarted + .22f + bootLine * .16f)
                AppendLog(BootLines[bootLine++]);
            logCursor.canvasRenderer.SetAlpha(Mathf.Repeat(time, .9f) < .56f ? 1f : 0f);
            bool dark = phase == Phase.Shutdown || phase == Phase.Awakening;
            if (machinery != null)
                machinery.volume = Mathf.MoveTowards(machinery.volume, dark ? 0f : humVolume, Time.unscaledDeltaTime * humVolume);
            if (cameraPanel.activeInHierarchy)
            {
                float impact = phase == Phase.Attacked ? Mathf.Clamp01(1f - age / .38f) : 0f;
                float target = dark ? .64f : 1f - impact * .58f;
                float step = Time.unscaledDeltaTime * (impact > 0f ? 12f : 2.6f);
                Graphic shade = blueFeed.root.activeSelf ? blueFeed.shade : orangeFeed.shade;
                Color tint = shade.color;
                float opacity = Mathf.MoveTowards(tint.a, 1f - target, step);
                if (opacity != tint.a)
                {
                    tint.a = opacity;
                    shade.color = tint;
                }
            }
            listenerLamp.canvasRenderer.SetAlpha(newMessage ? .73f + Mathf.Sin(time * 4.1f) * .26f : .19f);
            bool alert = phase == Phase.Warning || phase == Phase.Attacked;
            newsLamp.canvasRenderer.SetAlpha(newNews || alert ? .73f + Mathf.Sin(time * 3.3f + 1f) * .26f : .19f);
            FadePanel(terminal, ref terminalFade, terminalTarget, .16f);
            FadePanel(subtitles, ref subtitleFade, subtitleTarget, .13f);
        }

        private static void FadePanel(CanvasGroup group, ref float progress, float target, float duration)
        {
            if (progress == target) return;
            progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / duration);
            group.alpha = Mathf.SmoothStep(0f, 1f, progress);
        }
    }
}
