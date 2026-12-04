using System;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [Serializable]
    internal struct BroadcastIdleCue
    {
        [Min(0f)] public float work;
        [Min(.05f)] public float transition;
        [Min(0f)] public float hold;

        public float Duration => work + hold + transition * 2f;
        public float HoldStart => work + transition;

        public float PoseAmount(float time)
        {
            const int movementSteps = 3;
            float progress = Mathf.Min(time - work, Duration - time) / transition;
            return Mathf.Floor(Mathf.Clamp01(progress) * movementSteps) / movementSteps;
        }
    }

    [DisallowMultipleComponent]
    public sealed class BroadcastOrangeIdle : MonoBehaviour
    {
        private const int CelsPerAction = 3;
        private const int ArmCelCount = 7;

        [SerializeField] private BroadcastSeatedIdle body, micCuff, freeArm, turntable;
        [SerializeField] private int reachSortingOrder = -77;
        [SerializeField] private BroadcastIdleCue groove = new BroadcastIdleCue { work = 4.3f, transition = .54f, hold = 2.55f };
        [SerializeField] private BroadcastIdleCue adjust = new BroadcastIdleCue { work = 6.9f, transition = .66f, hold = 3f };

        private double startedAt;
        private RawImage armImage;
        private Canvas armCanvas;
        private int restingArmSortingOrder;
        private int armCel;

        private void OnEnable()
        {
            startedAt = Time.unscaledTimeAsDouble;
            armImage = freeArm.GetComponent<RawImage>();
            armCanvas = freeArm.GetComponent<Canvas>();
            if (armCanvas != null) restingArmSortingOrder = armCanvas.sortingOrder;
            armCel = -1;
            ShowArmCel(0);
        }

        private void Update()
        {
            double elapsed = Time.unscaledTimeAsDouble - startedAt;
            float time = (float)(elapsed % (groove.Duration + adjust.Duration));
            float adjustTime = time - groove.Duration;
            float groovePose = groove.PoseAmount(time);
            float adjustPose = adjust.PoseAmount(adjustTime);
            int grooveCel = Mathf.RoundToInt(groovePose * CelsPerAction);
            int adjustCel = Mathf.RoundToInt(adjustPose * CelsPerAction);
            ShowArmCel(adjustCel == 0 ? grooveCel : CelsPerAction + adjustCel);
            int idleFrame = groovePose == 0f && adjustPose == 0f ? (int)(elapsed / 1.12 % 4) : 0;
            int actionFrame = 0;
            if (groovePose >= 1f)
                actionFrame = (int)(Mathf.Max(0f, time - groove.HoldStart) / .23f % 4);
            else if (adjustPose >= 1f)
            {
                float tweak = Mathf.Repeat(Mathf.Max(0f, adjustTime - adjust.HoldStart), 1.45f);
                if (tweak < .56f) actionFrame = (int)(tweak / .14f);
            }

            body.ApplyPose(idleFrame, groovePose, adjustPose, actionFrame);
            micCuff.ApplyPose(idleFrame, groovePose, adjustPose, actionFrame);
            freeArm.ApplyPose(idleFrame, groovePose, adjustPose, actionFrame);
            turntable.ApplyPose(0, 0f, adjustPose, actionFrame);
        }

        private void OnDisable()
        {
            if (armImage != null) ShowArmCel(0);
            if (turntable != null) turntable.ApplyPose(0, 0f, 0f);
        }

        private void ShowArmCel(int cel)
        {
            if (armCel == cel) return;
            armCel = cel;
            const float cellWidth = 1f / ArmCelCount;
            armImage.uvRect = new Rect(cel * cellWidth, 0f, cellWidth, 1f);
            if (armCanvas != null)
            {
                bool overTurntable = cel > CelsPerAction + 1;
                armCanvas.sortingOrder = overTurntable ? reachSortingOrder : restingArmSortingOrder;
            }
        }
    }
}
