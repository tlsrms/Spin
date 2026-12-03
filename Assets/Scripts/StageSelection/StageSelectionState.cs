using UnityEngine;

namespace Spin.Rhythm
{
    // Only data crosses the scene boundary; cameras, audio and UI stay owned by their scene.
    public static class StageSelectionState
    {
        public static SpinTrack SelectedTrack { get; private set; }
        public static bool IsInsideSystem { get; private set; }
        private static SpinTrack pendingTrack;
        private static bool frequenciesRequested;

        public static void RequestFrequencies() => frequenciesRequested = true;
        public static bool ConsumeFrequencies()
        {
            bool requested = frequenciesRequested;
            frequenciesRequested = false;
            return requested;
        }

        public static void Select(SpinTrack track) => SelectedTrack = track;

        public static void RememberView(bool insideSystem) => IsInsideSystem = insideSystem;

        public static void QueuePlay(SpinTrack track)
        {
            SelectedTrack = pendingTrack = track;
            IsInsideSystem = true;
        }

        public static bool ConsumePlay(out SpinTrack track)
        {
            track = pendingTrack;
            pendingTrack = null;
            return track != null;
        }

        public static void CancelPlay() => pendingTrack = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            SelectedTrack = pendingTrack = null;
            IsInsideSystem = false;
            frequenciesRequested = false;
        }
    }
}
