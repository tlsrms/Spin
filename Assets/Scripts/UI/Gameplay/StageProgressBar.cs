using UnityEngine;

namespace Spin.Rhythm
{
    // A passive overlay on the root canvas, independent of board motion and timing debug UI.
    internal sealed class StageProgressBar
    {
        private readonly RhythmSession session;
        private readonly RectTransform root;
        private readonly RectTransform fill;
        private float displayedProgress = -1f;

        public StageProgressBar(RhythmSession session, RectTransform root, RectTransform fill)
        {
            this.session = session;
            this.root = root;
            this.fill = fill;
            Update();
        }

        public void Update()
        {
            bool visible = session.Track != null && session.State != SessionState.Invalid;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            float progress = session.PlaybackProgress;
            if (displayedProgress == progress) return;
            displayedProgress = progress;
            fill.anchorMax = new Vector2(progress, 1f);
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }
    }
}
