using System;
using UnityEngine;

namespace Spin.Rhythm
{
    [DisallowMultipleComponent]
    public sealed class BroadcastBoothIdle : MonoBehaviour
    {
        private const int FrameCount = 4;
        private const int FramesPerSecond = 2;
        private const float MotionDuration = FrameCount / (float)FramesPerSecond;
        private const float RestDuration = 1f;

        [Serializable]
        private sealed class Track
        {
            public RectTransform part;
            public Vector3[] frames;

            private Vector2 position;
            private Quaternion rotation;

            internal void Capture()
            {
                position = part.anchoredPosition;
                rotation = part.localRotation;
            }

            internal void Apply(int frame)
            {
                Vector3 offset = frames[frame];
                part.anchoredPosition = position + new Vector2(offset.x, offset.y);
                part.localRotation = rotation * Quaternion.Euler(0f, 0f, offset.z);
            }
        }

        [Serializable]
        private sealed class Pose
        {
            public GameObject body;
            public BroadcastSeatedIdle drawing;
            public Vector2 drawingPose;
            public GameObject pressLight;
            public Track[] tracks = Array.Empty<Track>();
            public Vector2 microphoneSocket;
            public Vector2[] microphoneOffsets = Array.Empty<Vector2>();

            internal void SetVisible(bool visible)
            {
                body.SetActive(visible);
                if (!visible && pressLight != null) pressLight.SetActive(false);
            }

            internal void Apply(int frame)
            {
                if (drawing != null) drawing.ApplyPose(frame, drawingPose.x, drawingPose.y);
                foreach (Track track in tracks) track.Apply(frame);
                if (pressLight != null) pressLight.SetActive(frame == 2);
            }

            internal Vector2 SocketAt(int frame) => microphoneSocket
                + (frame < microphoneOffsets.Length ? microphoneOffsets[frame] : Vector2.zero);
        }

        [SerializeField] private Pose[] poses = Array.Empty<Pose>();
        [SerializeField] private BroadcastMicrophoneLead microphoneLead;

        private double enteredAt;
        private int activePose = -1;
        private int activeFrame = -1;

        private void Awake()
        {
            foreach (Pose pose in poses)
            {
                foreach (Track track in pose.tracks) track.Capture();
                pose.SetVisible(false);
            }
        }

        private void OnEnable()
        {
            enteredAt = Time.unscaledTimeAsDouble;
            if (poses.Length == 0) return;

            activePose = UnityEngine.Random.Range(0, poses.Length);
            poses[activePose].SetVisible(true);
            ApplyFrame(0);
        }

        private void Update()
        {
            if (activePose < 0) return;

            double localTime = (Time.unscaledTimeAsDouble - enteredAt) % (MotionDuration + RestDuration);
            int frame = Mathf.Min((int)(localTime * FramesPerSecond), FrameCount - 1);
            if (frame == activeFrame) return;
            ApplyFrame(frame);
        }

        private void ApplyFrame(int frame)
        {
            Pose pose = poses[activePose];
            pose.Apply(frame);
            if (microphoneLead != null) microphoneLead.SetSocket(pose.SocketAt(frame));
            activeFrame = frame;
        }

        private void OnDisable() => ResetPose();

        private void ResetPose()
        {
            if (activePose < 0) return;
            poses[activePose].Apply(0);
            poses[activePose].SetVisible(false);
            activePose = activeFrame = -1;
        }
    }
}

