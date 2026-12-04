using UnityEngine;

namespace Spin.Rhythm
{
    [DisallowMultipleComponent]
    public sealed class BroadcastBlueIdle : MonoBehaviour
    {
        [SerializeField] private BroadcastSeatedIdle body, nearHand, turntableHand, turntable;
        [SerializeField] private BroadcastIdleCue lean = new BroadcastIdleCue { work = 7f, transition = .64f, hold = 2.6f };
        [SerializeField] private BroadcastIdleCue listen = new BroadcastIdleCue { work = 8f, transition = .78f, hold = 3.2f };

        private double startedAt;

        private void OnEnable() => startedAt = Time.unscaledTimeAsDouble;

        private void Update()
        {
            double elapsed = Time.unscaledTimeAsDouble - startedAt;
            float time = (float)(elapsed % (lean.Duration + listen.Duration));
            float leanAmount = lean.PoseAmount(time);
            float headsetAmount = listen.PoseAmount(time - lean.Duration);

            const double adjustmentInterval = 1.72;
            const float adjustmentFrameTime = .135f;
            // Alternate the two controls and leave a pause after each adjustment.
            bool workingRecord = (int)(elapsed / adjustmentInterval % 2) == 0;
            float adjustment = (float)(elapsed % adjustmentInterval);
            int handFrame = adjustment < adjustmentFrameTime * 4 ? (int)(adjustment / adjustmentFrameTime) : 0;
            if (headsetAmount > 0f) handFrame = 0;

            body.ApplyPose(0, leanAmount, headsetAmount);
            nearHand.ApplyPose(workingRecord ? 0 : handFrame, leanAmount, headsetAmount);
            int recordFrame = workingRecord ? handFrame : 0;
            turntableHand.ApplyPose(recordFrame, leanAmount, 0f);
            turntable.ApplyPose(recordFrame, 0f, 0f);
        }

        private void OnDisable()
        {
            if (turntable != null) turntable.ApplyPose(0, 0f, 0f);
        }
    }
}
