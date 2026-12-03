using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Spin.Rhythm
{
    [DefaultExecutionOrder(-200)]
    public sealed class RhythmSession : MonoBehaviour
    {
        private const string OffsetPreference = "Spin.TimingOffsetMs";
        internal static int SavedTimingOffsetMs => Mathf.Clamp(PlayerPrefs.GetInt(OffsetPreference, 0), -250, 250);
        private const double SchedulingLead = 0.1;

        [Header("Content")]
        [SerializeField] private SpinTrack track;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource cueSource;
        [SerializeField] private AudioClip countInClick;
        [Tooltip("Request a 256-sample DSP buffer before playback. Disable if this device crackles.")]
        [SerializeField] private bool lowLatencyAudio = true;
        [Header("Scene connections")]
        [SerializeField] private UnityEvent onTrackCompleted = new UnityEvent();
        [SerializeField] private UnityEvent onExitRequested = new UnityEvent();

        private readonly RhythmJudgement judgement = new RhythmJudgement();
        private double dspAnchor;
        private double rawTimeAtAnchor;
        private double pausedRawTime;
        private double inputEpoch;
        private int lastCountIn = -1;
        private bool autoplay, partialRun;

        public event Action StateChanged;
        public event Action TrackChanged;
        public event Action<HitResult> Judged
        {
            add => judgement.Judged += value;
            remove => judgement.Judged -= value;
        }
        public event Action<int> LanePressed;
        public event Action<RunResult> Completed;
        public event Action ExitRequested;

        public SpinTrack Track => track;
        public bool SaveCompletion { get; set; } = true;
        public SessionState State { get; private set; } = SessionState.Invalid;
        public IReadOnlyList<ScheduledNote> Notes => judgement.Notes;
        public IReadOnlyList<HitResult> JudgementHistory => judgement.Statistics.History;
        public string Error { get; private set; }
        public int Score => judgement.Statistics.Score;
        public int Combo => judgement.Statistics.Combo;
        public int MaxCombo => judgement.Statistics.MaxCombo;
        public int TimingOffsetMs { get; private set; }
        public float Accuracy => judgement.Statistics.Accuracy;
        public bool IsRunning => State == SessionState.CountIn || State == SessionState.Playing;
        public bool CanConfigure => State == SessionState.Ready || State == SessionState.Finished;
        public bool CanAdjustTimingOffset => CanConfigure || State == SessionState.Paused;
        public double SongTime => RawSongTime - TimingOffsetMs / 1000.0;
        // Track actual playback, so changing judgement offset while paused cannot move the bar.
        public float PlaybackProgress
        {
            get
            {
                if (track == null || track.Music == null || track.Music.length <= 0f
                    || State == SessionState.Invalid || State == SessionState.Ready
                    || State == SessionState.CountIn) return 0f;
                if (State == SessionState.Finished) return 1f;
                return Mathf.Clamp01((float)(RawSongTime / track.Music.length));
            }
        }
        public int CountInRemaining => track == null ? 0 :
            Mathf.Clamp((int)Math.Ceiling(-SongTime / track.SecondsPerBeat), 0, track.CountInBeats);
        public int GradeCount(HitGrade grade) => judgement.Statistics.GradeCount(grade);

        internal double RawSongTime
        {
            get
            {
                if (State == SessionState.Paused || State == SessionState.Finished) return pausedRawTime;
                if (!IsRunning) return 0;
                return rawTimeAtAnchor + Math.Max(0.0, AudioSettings.dspTime - dspAnchor);
            }
        }

        private void Awake()
        {
            if (lowLatencyAudio)
            {
                AudioConfiguration configuration = AudioSettings.GetConfiguration();
                if (configuration.dspBufferSize > 256)
                {
                    configuration.dspBufferSize = 256;
                    if (!AudioSettings.Reset(configuration))
                        Debug.LogWarning("SPIN: Low-latency audio was unavailable; keeping the device's audio settings.", this);
                }
            }
            TimingOffsetMs = SavedTimingOffsetMs;
            LoadTrack(track);
        }

        public bool LoadTrack(SpinTrack nextTrack, bool allowEmptyChart = false)
        {
            StopAudio();
            track = nextTrack;
            autoplay = partialRun = false;
            Error = null;
            if (musicSource == null || cueSource == null) Error = "Assign both audio sources on RhythmSession.";
            else if (track == null) Error = "Assign a SpinTrack on RhythmSession.";
            else if (!track.TryValidate(out string trackError, allowEmptyChart)) Error = trackError;

            if (Error != null)
            {
                judgement.Clear();
                SetState(SessionState.Invalid);
                Debug.LogError($"SPIN: {Error}", this);
                TrackChanged?.Invoke();
                return false;
            }

            musicSource.clip = track.Music;
            musicSource.loop = false;
            judgement.LoadTrack(track);
            SetState(SessionState.Ready);
            TrackChanged?.Invoke();
            return true;
        }

        internal void ClearEditorTrack()
        {
            StopAudio();
            if (musicSource != null) musicSource.clip = null;
            track = null;
            autoplay = partialRun = false;
            judgement.Clear();
            SetState(SessionState.Invalid);
            TrackChanged?.Invoke();
        }

        public void StartRun()
        {
            if (track == null || State == SessionState.Invalid) return;
            StopAudio();
            if (partialRun) judgement.LoadTrack(track);
            else judgement.ResetRun();
            autoplay = partialRun = false;
            lastCountIn = -1;
            ScheduleFrom(-track.CountInBeats * track.SecondsPerBeat);
        }

        internal void SetEditorPreviewPosition(double rawTime, bool automatic)
        {
            if (track == null || State == SessionState.Invalid) return;
            StopAudio();
            autoplay = automatic;
            bool reloadChart = partialRun || (!automatic && rawTime > 0);
            partialRun = !automatic && rawTime > 0;
            pausedRawTime = Math.Max(0, Math.Min(rawTime, track.Music.length));
            if (reloadChart) judgement.LoadTrack(track, partialRun ? pausedRawTime : double.NegativeInfinity);
            else judgement.ResetRun();
            if (autoplay) judgement.AdvanceAutoplay(pausedRawTime - TimingOffsetMs / 1000.0 - 0.0000001, null, silent: true);
            SetState(SessionState.Paused);
        }

        public void TogglePlayback()
        {
            if (IsRunning) Pause();
            else if (State == SessionState.Paused) Resume();
            else StartRun();
        }

        public void Pause()
        {
            if (!IsRunning) return;
            pausedRawTime = RawSongTime;
            if (!autoplay) judgement.SuspendInputs();
            StopAudio();
            SetState(SessionState.Paused);
        }

        public void Resume()
        {
            if (State == SessionState.Paused) ScheduleFrom(pausedRawTime);
        }

        public void RequestExit()
        {
            Pause();
            onExitRequested.Invoke();
            ExitRequested?.Invoke();
        }

        public void SetTimingOffset(int milliseconds)
        {
            if (!CanAdjustTimingOffset) return;
            TimingOffsetMs = Mathf.Clamp(milliseconds, -250, 250);
            SaveTimingOffset(TimingOffsetMs);
        }

        internal static void SaveTimingOffset(int milliseconds)
        {
            PlayerPrefs.SetInt(OffsetPreference, Mathf.Clamp(milliseconds, -250, 250));
            PlayerPrefs.Save();
        }

        public bool PressLane(int lane) => JudgeLane(lane, SongTime);

        // InputAction timestamps use realtimeSinceStartup, not the frame in which we receive them.
        public bool PressLaneAtInputTime(int lane, double realtimeTimestamp)
        {
            return TryInputTime(realtimeTimestamp, out double inputTime) && JudgeLane(lane, inputTime);
        }

        public bool PressKey(int lane, LaneKey key) => JudgeKey(lane, key, SongTime);
        public void ReleaseKey(int lane, LaneKey key)
        {
            if (IsRunning) judgement.ReleaseKey(lane, key, SongTime);
        }

        public bool PressKeyAtInputTime(int lane, LaneKey key, double realtimeTimestamp)
            => TryInputTime(realtimeTimestamp, out double inputTime) && JudgeKey(lane, key, inputTime);

        public void ReleaseKeyAtInputTime(int lane, LaneKey key, double realtimeTimestamp)
        {
            if (TryInputTime(realtimeTimestamp, out double inputTime)) judgement.ReleaseKey(lane, key, inputTime);
        }

        private bool TryInputTime(double realtimeTimestamp, out double inputTime)
        {
            inputTime = 0;
            if (!IsRunning || realtimeTimestamp < inputEpoch || double.IsNaN(realtimeTimestamp)
                || double.IsInfinity(realtimeTimestamp)) return false;
            double eventAge = Math.Max(0.0, Time.realtimeSinceStartupAsDouble - realtimeTimestamp);
            double inputDspTime = AudioSettings.dspTime - eventAge;
            inputTime = rawTimeAtAnchor + Math.Max(0.0, inputDspTime - dspAnchor)
                - TimingOffsetMs / 1000.0;
            return true;
        }

        private bool JudgeKey(int lane, LaneKey key, double inputTime)
        {
            if (!IsRunning || lane < 0 || lane >= judgement.LaneCount
                || (key != LaneKey.First && key != LaneKey.Second)) return false;
            LanePressed?.Invoke(lane);
            return judgement.PressKey(lane, key, inputTime);
        }

        private bool JudgeLane(int lane, double inputTime)
        {
            if (!IsRunning || lane < 0 || lane >= judgement.LaneCount) return false;
            LanePressed?.Invoke(lane);
            return judgement.PressLane(lane, inputTime);
        }

        public RunResult GetResult() => judgement.Statistics.Snapshot(
            track == null ? string.Empty : track.DisplayName, judgement.Notes.Count);

        private void ScheduleFrom(double rawTime)
        {
            inputEpoch = Time.realtimeSinceStartupAsDouble;
            rawTimeAtAnchor = rawTime;
            dspAnchor = AudioSettings.dspTime + SchedulingLead;
            if (rawTime < track.Music.length)
            {
                musicSource.timeSamples = Mathf.Clamp((int)(Math.Max(0, rawTime) * track.Music.frequency),
                    0, track.Music.samples - 1);
                musicSource.PlayScheduled(dspAnchor + Math.Max(0, -rawTime));
            }
            SetState(rawTime < 0 ? SessionState.CountIn : SessionState.Playing);
        }

        private void Update()
        {
            if (!IsRunning) return;
            double time = SongTime;
            if (State == SessionState.CountIn)
            {
                int beat = CountInRemaining;
                if (beat != lastCountIn && beat > 0 && AudioSettings.dspTime >= dspAnchor)
                {
                    lastCountIn = beat;
                    if (countInClick != null) cueSource.PlayOneShot(countInClick, 0.45f);
                }
                if (time >= 0) SetState(SessionState.Playing);
            }
            if (autoplay) judgement.AdvanceAutoplay(time, LanePressed);
            else judgement.ExpireNotes(time);
            if (time >= track.Music.length && judgement.IsResolved)
            {
                pausedRawTime = RawSongTime;
                StopAudio();
                RunResult result = GetResult();
                if (SaveCompletion) StageProgressStore.RecordCompletion(track, result);
                SetState(SessionState.Finished);
                Completed?.Invoke(result);
                if (SaveCompletion) onTrackCompleted.Invoke();
            }
        }

        private void SetState(SessionState next)
        {
            State = next;
            StateChanged?.Invoke();
        }

        private void StopAudio()
        {
            if (musicSource != null) musicSource.Stop();
            if (cueSource != null) cueSource.Stop();
        }

        private void OnApplicationFocus(bool focused) { if (!focused) Pause(); }
        private void OnApplicationPause(bool paused) { if (paused) Pause(); }
        private void OnDisable() { Pause(); StopAudio(); }
    }
}
