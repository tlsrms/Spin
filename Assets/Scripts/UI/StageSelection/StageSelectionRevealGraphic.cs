using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // A short light sweep under the number, with an amber accent for the finale.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StageSelectionRevealGraphic : Graphic
    {
        private bool finale;
        private float age;
        public bool IsFinale => finale;
        public float Duration => finale ? .28f : .18f;
        public float Age => age;

        public void Configure(SpinTrack track, int stageNumber, bool mainStage)
        {
            finale = mainStage;
            age = 0f;
            raycastTarget = false;
            SetVerticesDirty();
        }

        public void Present(float elapsed, float time)
        {
            age = Mathf.Max(0f, elapsed);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            float progress = Mathf.Clamp01(age / Duration);
            float fade = 1f - progress;
            Vector2 start = new Vector2(bounds.xMin, bounds.yMin + 6f);
            Color tint = finale ? SelectionSpaceArt.Gold : SelectionSpaceArt.Accent;
            if (finale)
                Line(mesh, start, start + Vector2.right * 72f, 1.2f, tint);
            if (fade <= 0f) return;
            float length = Mathf.Lerp(18f, finale ? 140f : 100f, progress);
            Line(mesh, start, start + Vector2.right * length, finale ? 2f : 1.5f,
                Alpha(tint, fade));
            SelectionSpaceArt.Glow(mesh, start + Vector2.right * length, new Vector2(30f, 12f), tint, fade * .18f);
        }
    }
}
