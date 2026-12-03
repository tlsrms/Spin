using System.Collections.Generic;

namespace Spin.Rhythm
{
    public sealed class ChapterGalaxy
    {
        public SpinChapter Chapter { get; }
        public List<StageSystem> Systems { get; }
        public int StageCount
        {
            get
            {
                int count = 0;
                foreach (StageSystem system in Systems) count += system.Planets.Count;
                return count;
            }
        }

        internal ChapterGalaxy(SpinChapter chapter, List<StageSystem> systems)
        {
            Chapter = chapter;
            Systems = systems;
        }

        public bool Contains(SpinTrack track)
        {
            foreach (StageSystem system in Systems)
                if (system.Planets.Exists(stage => stage.Track == track)) return true;
            return false;
        }

    }
}
