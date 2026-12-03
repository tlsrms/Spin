using System;
using UnityEngine;

namespace Spin.Rhythm
{
    [CreateAssetMenu(menuName = "SPIN/Broadcast Hub Content", fileName = "BroadcastHubContent")]
    public sealed class BroadcastHubContent : ScriptableObject
    {
        public enum Speaker { Blue, Orange }
        public enum Phase { Normal, Preparing, Warning, Attacked, Solo, Shutdown, Awakening, Authorized, Reunion, Ending }

        [Serializable]
        public struct StoryBeat
        {
            public Phase phase;
            public SpinTrack afterClear;
            public string status;
            public Line[] lines;
        }

        [Serializable]
        public struct Line
        {
            public Speaker speaker;
            [TextArea(1, 4)] public string text;
        }

        [Serializable]
        public struct Transmission
        {
            public string id;
            public string heading;
            [TextArea(2, 5)] public string body;
            public SpinTrack unlockAfter;
            public Phase fromPhase;

            public bool IsAvailable => !string.IsNullOrWhiteSpace(id)
                && (unlockAfter == null || StageProgressStore.Get(unlockAfter).conquered);
        }

        [SerializeField] private Line[] opening = Array.Empty<Line>();
        [SerializeField] private Line[] firstClear = Array.Empty<Line>();
        [SerializeField] private StoryBeat[] story = Array.Empty<StoryBeat>();
        public StoryBeat[] Story => story;
        [SerializeField] private Transmission[] listenerMessages = Array.Empty<Transmission>();
        [SerializeField] private Transmission[] imperialNews = Array.Empty<Transmission>();

        public Line[] Opening => opening;
        public Line[] FirstClear => firstClear;
        public Transmission[] ListenerMessages => listenerMessages;
        public Transmission[] ImperialNews => imperialNews;
    }
}
