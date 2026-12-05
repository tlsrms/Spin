using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [DisallowMultipleComponent]
    public sealed class BroadcastOrangeFrames : MonoBehaviour
    {
        private enum Pose { Reading, Broadcasting, Thinking }

        private const int FramesPerSecond = 2;
        private const int FramesPerMotion = 4;
        private const int SecondsPerPose = 6;
        private const int BlinkFrame = 6;

        [SerializeField] private RawImage upperBody;
        [SerializeField] private RawImage foregroundArms;
        [SerializeField] private Rect[] upperCels;
        [SerializeField] private Rect[] armCels;
        [SerializeField] private GameObject restingMicrophone;
        [SerializeField] private BroadcastMicrophoneLead microphoneLead;
        [SerializeField] private Vector2 restingSocket;
        [SerializeField] private Vector2 heldSocket;

        private double openedAt;
        private int currentUpperCel;
        private Pose currentPose;

        private void OnEnable()
        {
            openedAt = Time.unscaledTimeAsDouble;
            currentUpperCel = -1;
            ShowPose(Pose.Reading);
            ShowUpperCel(0);
        }

        private void Update()
        {
            double elapsed = (Time.unscaledTimeAsDouble - openedAt) % (3 * SecondsPerPose);
            var pose = (Pose)(int)(elapsed / SecondsPerPose);
            int frame = (int)((elapsed % SecondsPerPose) * FramesPerSecond);
            if (pose != currentPose) ShowPose(pose);

            int cel = pose switch
            {
                Pose.Reading => frame % FramesPerMotion,
                Pose.Broadcasting => FramesPerMotion + (frame / FramesPerSecond) % 2,
                _ => FramesPerMotion + 2 + (frame == BlinkFrame ? 1 : 0)
            };
            if (cel != currentUpperCel) ShowUpperCel(cel);
        }

        private void ShowPose(Pose pose)
        {
            currentPose = pose;
            bool onDesk = pose != Pose.Broadcasting;
            restingMicrophone.SetActive(onDesk);
            microphoneLead.SetSocket(onDesk ? restingSocket : heldSocket, onDesk);
        }

        private void ShowUpperCel(int cel)
        {
            currentUpperCel = cel;
            upperBody.uvRect = upperCels[cel];
            foregroundArms.uvRect = armCels[cel];
        }
    }
}
