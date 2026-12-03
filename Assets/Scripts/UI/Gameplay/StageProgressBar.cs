using System;
using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // A passive overlay on the root canvas, independent of board motion and timing debug UI.
    internal sealed class StageProgressBar : IDisposable
    {
        private readonly RhythmSession session;
        private readonly RectTransform root;
        private readonly RectTransform fill;
        private float displayedProgress = -1f;

        public StageProgressBar(RhythmSession session, RectTransform canvas)
        {
            this.session = session;
            root = CreateImage("Stage progress", canvas, OrbitMesh.Alpha(OrbitBoardGraphic.Cream, .24f));
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 1f);
            root.offsetMin = new Vector2(24f, -27f);
            root.offsetMax = new Vector2(-24f, -24f);

            fill = CreateImage("Progress fill", root, OrbitBoardGraphic.Cream);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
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

        private static RectTransform CreateImage(string name, RectTransform parent, Color color)
        {
            var element = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            element.layer = parent.gameObject.layer;
            var rect = (RectTransform)element.transform;
            rect.SetParent(parent, false);
            Image image = element.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
