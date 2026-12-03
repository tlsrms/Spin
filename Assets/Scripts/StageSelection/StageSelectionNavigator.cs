using System;

namespace Spin.Rhythm
{
    // Navigation is independent of rendering, animation and Unity input.
    public sealed class StageSelectionNavigator
    {
        private readonly int[] stageCounts;
        private readonly int[] rememberedStages;
        public int SystemIndex { get; private set; }
        public int StageIndex => HasSelection ? rememberedStages[SystemIndex] : 0;
        public bool IsInsideSystem { get; private set; }
        public bool HasSelection => stageCounts.Length > 0;

        public StageSelectionNavigator(int[] stageCounts)
        {
            if (stageCounts == null) throw new ArgumentNullException(nameof(stageCounts));
            this.stageCounts = (int[])stageCounts.Clone();
            rememberedStages = new int[stageCounts.Length];
            foreach (int count in stageCounts)
                if (count <= 0) throw new ArgumentOutOfRangeException(nameof(stageCounts));
        }

        public void Restore(int system, int stage, bool insideSystem)
        {
            if (!HasSelection) return;
            SystemIndex = Math.Max(0, Math.Min(stageCounts.Length - 1, system));
            rememberedStages[SystemIndex] = Math.Max(0, Math.Min(stageCounts[SystemIndex] - 1, stage));
            IsInsideSystem = insideSystem;
        }

        public bool Move(int direction)
        {
            if (!HasSelection || direction == 0) return false;
            int step = Math.Sign(direction);
            if (IsInsideSystem)
            {
                int next = WrapStep(StageIndex, step, stageCounts[SystemIndex]);
                if (next == StageIndex) return false;
                rememberedStages[SystemIndex] = next;
            }
            else
            {
                int next = WrapStep(SystemIndex, step, stageCounts.Length);
                if (next == SystemIndex) return false;
                SystemIndex = next;
            }
            return true;
        }

        public void SetStageCount(int system, int count)
        {
            if (system < 0 || system >= stageCounts.Length) throw new ArgumentOutOfRangeException(nameof(system));
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            stageCounts[system] = count;
            rememberedStages[system] = Math.Min(rememberedStages[system], count - 1);
        }

        private static int WrapStep(int index, int step, int count)
        {
            int next = index + step;
            return next < 0 ? count - 1 : next >= count ? 0 : next;
        }

        public bool EnterSystem()
        {
            if (!HasSelection || IsInsideSystem) return false;
            IsInsideSystem = true;
            return true;
        }

        public bool LeaveSystem()
        {
            if (!IsInsideSystem) return false;
            IsInsideSystem = false;
            return true;
        }
    }
}
