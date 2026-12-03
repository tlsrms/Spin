using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    public sealed class StagePlanet
    {
        public SpinTrack Track { get; }
        public int Number { get; }
        public bool IsMainStage { get; }
        public StageProgressRecord Progress => StageProgressStore.Get(Track);

        public StagePlanet(SpinTrack track, int number, bool main)
        {
            Track = track; Number = number; IsMainStage = main;
        }
    }

    public sealed class StageSystem
    {
        private int? debugClearedCount;
        public SpinLevel Level { get; }
        public List<StagePlanet> Planets { get; } = new List<StagePlanet>();
        public bool HasDebugProgress => debugClearedCount.HasValue;
        public int ConqueredCount
        {
            get
            {
                int count = 0;
                for (int index = 0; index < Planets.Count; index++)
                    if (IsStageConquered(index)) count++;
                return count;
            }
        }
        public float Conquest => Planets.Count == 0 ? 0f : (float)ConqueredCount / Planets.Count;
        public int UnlockedStageCount
        {
            get
            {
                int unlocked = 1;
                // Preserve access earned by older saves, including clears made out of order.
                for (int index = 0; index < Planets.Count; index++)
                    if (IsStageConquered(index)) unlocked = index + 2;
                return System.Math.Min(Planets.Count, unlocked);
            }
        }
        public bool IsStageUnlocked(int index) => index >= 0 && index < UnlockedStageCount;
        public StageSystem(SpinLevel level) => Level = level;

        public bool IsStageConquered(int index) => index >= 0 && index < Planets.Count
            && (debugClearedCount.HasValue ? index < debugClearedCount.Value : Planets[index].Progress.conquered);

        public bool FinaleConquered
        {
            get
            {
                for (int index = 0; index < Planets.Count; index++)
                    if (Planets[index].IsMainStage) return IsStageConquered(index);
                return false;
            }
        }

        // Preview changes are local to this selection screen; saved scores remain intact.
        public void PreviewClearedCount(int count) => debugClearedCount = Mathf.Clamp(count, 0, Planets.Count);
        public void RestoreSavedProgress() => debugClearedCount = null;

    }
}
