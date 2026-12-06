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
        [SerializeField] private Texture2D closedEyes;
        [SerializeField] private RectTransform fader;
        [SerializeField] private Vector2[] faderPositions;
        [SerializeField] private GameObject cueLight;

        private double openedAt;
        private int firstFrame;
        private int currentFrame;
        private Graphic faderArtwork;
        private Texture openEyes;
        private BroadcastBlink blink;

        private void Awake() => openEyes = upperBody.texture;

        private void OnEnable()
        {
            faderArtwork = fader.GetComponent<Graphic>();
            openedAt = Time.unscaledTimeAsDouble;
            firstFrame = Random.Range(0, MotionCount) * FramesPerMotion;
            blink.Reset(openedAt);
            ShowFrame(firstFrame);
        }

        private void OnDisable()
        {
            if (upperBody != null) upperBody.texture = openEyes;
        }

        private void Update()
        {
            double now = Time.unscaledTimeAsDouble;
            double localTime = (now - openedAt) % (MotionDuration + RestDuration);
            int cel = Mathf.Min((int)(localTime * FramesPerSecond), FramesPerMotion - 1);
            int frame = firstFrame + cel;
            if (frame != currentFrame) ShowFrame(frame);
            upperBody.texture = blink.IsClosed(now) && closedEyes != null ? closedEyes : openEyes;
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
