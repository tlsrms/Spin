using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [DisallowMultipleComponent]
    public sealed class BroadcastBlueFrames : MonoBehaviour
    {
        private const int FramesPerSecond = 2;
        private const int FramesPerMotion = 4;
        private const int MotionCount = 3;
        private const int CueContactFrame = 2 * FramesPerMotion + 2;
        private const float MotionDuration = FramesPerMotion / (float)FramesPerSecond;
        private const float RestDuration = 1f;

        [SerializeField] private RawImage upperBody;
        [SerializeField] private RectTransform fader;
        [SerializeField] private Vector2[] faderPositions;
        [SerializeField] private GameObject cueLight;

        private double openedAt;
        private int firstFrame;
        private int currentFrame;
        private Graphic faderArtwork;

        private void OnEnable()
        {
            faderArtwork = fader.GetComponent<Graphic>();
            openedAt = Time.unscaledTimeAsDouble;
            firstFrame = Random.Range(0, MotionCount) * FramesPerMotion;
            ShowFrame(firstFrame);
        }

        private void Update()
        {
            double localTime = (Time.unscaledTimeAsDouble - openedAt) % (MotionDuration + RestDuration);
            int cel = Mathf.Min((int)(localTime * FramesPerSecond), FramesPerMotion - 1);
            int frame = firstFrame + cel;
            if (frame != currentFrame) ShowFrame(frame);
        }

        private void ShowFrame(int frame)
        {
            currentFrame = frame;
            int motion = frame / FramesPerMotion;
            int cel = frame % FramesPerMotion;
            var uv = new Rect(cel / (float)FramesPerMotion, (MotionCount - 1 - motion) / (float)MotionCount,
                1f / FramesPerMotion, 1f / MotionCount);
            upperBody.uvRect = uv;
            fader.anchoredPosition = faderPositions[frame];
            faderArtwork?.SetVerticesDirty();
            cueLight.SetActive(frame == CueContactFrame);
        }
    }
}
