using System;

namespace Spin.Rhythm
{
    // Tracks physical key edges independently of timing and scoring.
    internal sealed class OrbitKeyState
    {
        private bool[,] pressed = new bool[0, 2];

        public void Load(int laneCount)
        {
            pressed = new bool[laneCount, 2];
        }

        public void Reset()
        {
            ClearPressed();
        }

        public void ClearPressed() => Array.Clear(pressed, 0, pressed.Length);
        public static LaneKey Other(LaneKey key) => key == LaneKey.First ? LaneKey.Second : LaneKey.First;
        public bool IsPressed(int lane, LaneKey key) => pressed[lane, (int)key];
        public bool Press(int lane, LaneKey key)
        {
            if (IsPressed(lane, key)) return false;
            pressed[lane, (int)key] = true;
            return true;
        }
        public void Release(int lane, LaneKey key) => pressed[lane, (int)key] = false;
    }
}
