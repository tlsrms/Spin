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

        [SerializeField] private RawImage upperBody;
        [SerializeField] private RawImage foregroundArms;
        [SerializeField] private Texture2D closedEyes;
        [SerializeField] private Rect[] upperCels;
        [SerializeField] private Rect[] armCels;
        [SerializeField] private GameObject restingMicrophone;
        [SerializeField] private BroadcastMicrophoneLead microphoneLead;
        [SerializeField] private Vector2 restingSocket;
        [SerializeField] private Vector2 heldSocket;

        private double openedAt;
        private int currentUpperCel;
        private Pose currentPose;
        private Texture openUpperBody;
        private Texture openArms;
        private BroadcastBlink blink;

        private void Awake()
        {
            openUpperBody = upperBody.texture;
            openArms = foregroundArms.texture;
        }

        private void OnEnable()
        {
            openedAt = Time.unscaledTimeAsDouble;
            var pose = (Pose)Random.Range(0, (int)Pose.Thinking + 1);
            blink.Reset(openedAt);
            ShowPose(pose);
            ShowUpperCel(CelForFrame(0, false));
        }

        private void OnDisable()
        {
            if (upperBody != null) upperBody.texture = openUpperBody;
            if (foregroundArms != null) foregroundArms.texture = openArms;
        }

        private void Update()
        {
            double now = Time.unscaledTimeAsDouble;
            double localTime = (now - openedAt) % SecondsPerLoop;
            bool isBlinking = currentPose != Pose.Broadcasting && blink.IsClosed(now);
            int cel = CelForFrame((int)(localTime * FramesPerSecond), isBlinking);
            if (cel != currentUpperCel) ShowUpperCel(cel);

            bool useClosedEyes = isBlinking && currentPose == Pose.Reading && closedEyes != null;
            upperBody.texture = useClosedEyes ? closedEyes : openUpperBody;
            foregroundArms.texture = useClosedEyes ? closedEyes : openArms;
        }

        private int CelForFrame(int frame, bool isBlinking)
        {
            return currentPose switch
            {
                Pose.Reading => frame % FramesPerMotion,
                Pose.Broadcasting => FramesPerMotion + (frame / FramesPerSecond) % 2,
                _ => FramesPerMotion + 2 + (isBlinking ? 1 : 0)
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
