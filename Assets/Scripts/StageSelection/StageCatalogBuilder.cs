using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    // Validates and assembles catalog data; selection models only expose stage state and progression.
    internal static class StageCatalogBuilder
    {
        public static List<ChapterGalaxy> Build(SpinStageCatalog catalog)
        {
            var galaxies = new List<ChapterGalaxy>();
            if (catalog == null) return galaxies;
            var numbers = new HashSet<int>();
            var tracks = new HashSet<SpinTrack>();
            var progressIds = new HashSet<string>();
            foreach (SpinChapter chapter in catalog.Chapters)
            {
                if (chapter == null) continue;
                if (!numbers.Add(chapter.Number))
                {
                    Debug.LogWarning($"SPIN: Duplicate chapter number {chapter.Number}.", chapter);
                    continue;
                }
                List<StageSystem> systems = BuildSystems(chapter, tracks, progressIds);
                if (systems.Count > 0) galaxies.Add(new ChapterGalaxy(chapter, systems));
            }
            return galaxies;
        }

        internal static List<StageSystem> BuildSystems(SpinChapter chapter, HashSet<SpinTrack> seenTracks, HashSet<string> seenIds)
        {
            var systems = new List<StageSystem>();
            if (chapter == null) return systems;
            var seenLevels = new HashSet<int>();
            foreach (SpinLevel level in chapter.Levels)
            {
                if (level == null) continue;
                if (!seenLevels.Add(level.Number))
                {
                    Debug.LogWarning($"SPIN: Duplicate level number {level.Number} in {chapter.DisplayName}.", level);
                    continue;
                }
                var system = new StageSystem(level);
                for (int index = 0; index < level.Tracks.Count; index++)
                {
                    SpinTrack track = level.Tracks[index];
                    if (track == null || !seenTracks.Add(track)) continue;
                    if (!track.TryValidate(out string error))
                    {
                        Debug.LogWarning($"SPIN: Skipping {track.name}: {error}", track);
                        continue;
                    }
                    if (!seenIds.Add(track.ProgressId))
                    {
                        Debug.LogWarning($"SPIN: Duplicate progress ID on {track.name}. Give copied tracks a unique Progress Id.", track);
                        continue;
                    }
                    system.Planets.Add(new StagePlanet(track, index + 1, index == level.Tracks.Count - 1));
                }
                if (system.Planets.Count > 0) systems.Add(system);
            }
            return systems;
        }
    }
}
