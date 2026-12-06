using UnityEngine;

namespace Spin.Rhythm
{
    internal struct BroadcastBlink
    {
        private const double ClosedDuration = .13;
        private double closesAt;
        private double opensAt;

        public void Reset(double now)
        {
            closesAt = now + Random.Range(1.4f, 4.2f);
            opensAt = double.NegativeInfinity;
        }

        public bool IsClosed(double now)
        {
            if (now >= closesAt)
            {
                opensAt = now + ClosedDuration;
                closesAt = opensAt + Random.Range(1.8f, 6.2f);
            }

            return now < opensAt;
        }
    }
}
