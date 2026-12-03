using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Phase = Spin.Rhythm.BroadcastHubContent.Phase;

namespace Spin.Rhythm
{
    public sealed class BroadcastHubView : MonoBehaviour
    {
        [SerializeField] private RectTransform frame;
        [SerializeField] private CanvasGroup menu;
        [SerializeField] private CanvasGroup terminal;
        [SerializeField] private CanvasGroup subtitles;
        [SerializeField] private CanvasGroup curtain;
        [SerializeField] private Text galaxyName, broadcastStatus, nextTrack;
        [SerializeField] private Text terminalHeading, terminalBody, terminalPage, speaker, line;
        [SerializeField] private Button broadcast, previousPage, nextPage;
        [SerializeField] private Graphic listenerLamp, newsLamp, onAirLamp;
        [SerializeField] private Graphic blue, orange;
        [SerializeField] private BroadcastWindowGraphic window;
        [SerializeField] private Button frequencies;
        [SerializeField] private AudioSource deviceAudio;
        [SerializeField] private AudioClip switchSound;
        [SerializeField] private RawImage room;
        [SerializeField] private BroadcastMonitorGraphic monitor;
        [SerializeField] private AudioSource machinery;
        [SerializeField] private AudioClip warningTone, cutoffTone, tuningTone;
        [SerializeField] private Color blueInk = new Color(.52f, .72f, 1f);
        [SerializeField] private Color orangeInk = new Color(1f, .68f, .43f);
        [SerializeField, Min(0f)] private float idleMotion = 1.35f;

        private Vector2 blueSeat, orangeSeat;
        private float terminalTarget, subtitleTarget;
        private float terminalFade, subtitleFade;
        private bool newMessage, newNews;
        private bool blueSpeaking, orangeSpeaking;
        private Color newsInk;
        private Phase phase;
        private float changedAt;
        private float humVolume;
        private float roomLight = 1f;

        public void Initialize(SpinChapter chapter, SpinTrack track)
        {
            newsInk = newsLamp.color;
            if (machinery != null)
            {
                humVolume = machinery.volume;
                machinery.Play();
            }
            if (blue != null) blueSeat = blue.rectTransform.anchoredPosition;
            if (orange != null) orangeSeat = orange.rectTransform.anchoredPosition;
            galaxyName.text = chapter == null ? string.Empty : chapter.DisplayName;
            nextTrack.text = track == null ? string.Empty : track.DisplayName;
            broadcast.interactable = track != null;
            window.SetChapter(chapter);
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
            blueSpeaking = entry.speaker == BroadcastHubContent.Speaker.Blue;
            orangeSpeaking = !blueSpeaking;
            speaker.text = blueSpeaking ? "BLUE" : "ORANGE";
            speaker.color = blueSpeaking ? blueInk : orangeInk;
            line.text = entry.text;
            SetPanel(subtitles, ref subtitleTarget, true);
        }

        public void HideDialogue()
        {
            blueSpeaking = orangeSpeaking = false;
            SetPanel(subtitles, ref subtitleTarget, false);
        }

        public void SetControls(bool enabled)
        {
            menu.interactable = menu.blocksRaycasts = enabled;
        }

        public void SetOnAir(bool enabled)
        {
            broadcastStatus.text = enabled ? "ON AIR" : "STANDBY";
            broadcastStatus.color = enabled ? orangeInk : blueInk;
            onAirLamp.color = enabled ? orangeInk : new Color(.25f, .12f, .08f);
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
            newsLamp.color = value == Phase.Warning || value == Phase.Attacked
                ? new Color(.96f, .29f, .16f) : newsInk;
            window.SetPhase(value);
            if (monitor != null) monitor.SetPhase(value);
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
            bool dark = phase == Phase.Shutdown || phase == Phase.Awakening;
            if (machinery != null)
                machinery.volume = Mathf.MoveTowards(machinery.volume, dark ? 0f : humVolume, Time.unscaledDeltaTime * humVolume);
            if (room != null)
            {
                float impact = phase == Phase.Attacked ? Mathf.Clamp01(1f - age / .38f) : 0f;
                float target = dark ? .64f : 1f - impact * .58f;
                roomLight = Mathf.MoveTowards(roomLight, target, Time.unscaledDeltaTime * (impact > 0f ? 12f : 2.6f));
                room.color = new Color(roomLight, roomLight, roomLight);
            }
            if (blue != null)
                blue.rectTransform.anchoredPosition = blueSeat + Vector2.up * idleMotion * Mathf.Sin(time * (blueSpeaking ? 2.2f : 1.1f));
            if (orange != null)
                orange.rectTransform.anchoredPosition = orangeSeat + Vector2.up * idleMotion * Mathf.Sin(time * (orangeSpeaking ? 2.45f : 1.35f) + 1.8f);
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
