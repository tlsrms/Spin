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
        private const int SecondsPerLoop = 6;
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
            var pose = (Pose)Random.Range(0, (int)Pose.Thinking + 1);
            ShowPose(pose);
            ShowUpperCel(CelForFrame(0));
        }

        private void Update()
        {
            double localTime = (Time.unscaledTimeAsDouble - openedAt) % SecondsPerLoop;
            int cel = CelForFrame((int)(localTime * FramesPerSecond));
            if (cel != currentUpperCel) ShowUpperCel(cel);
        }

        private int CelForFrame(int frame)
        {
            return currentPose switch
            {
                Pose.Reading => frame % FramesPerMotion,
                Pose.Broadcasting => FramesPerMotion + (frame / FramesPerSecond) % 2,
                _ => FramesPerMotion + 2 + (frame == BlinkFrame ? 1 : 0)
            };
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
