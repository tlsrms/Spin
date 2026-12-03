using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StageRecordGraphic : Graphic
    {
        private Color accent = new Color(0.95f, 0.73f, 0.38f);
        private float rotation;
        private float selectedAt = float.NegativeInfinity;

        public void ShowTrack(SpinTrack track)
        {
            accent = track != null && track.Lanes.Count > 0
                ? track.Lanes[track.Lanes.Count - 1].Color : new Color(0.95f, 0.73f, 0.38f);
            selectedAt = Time.unscaledTime;
            SetVerticesDirty();
        }

        private void Update()
        {
            rotation = (rotation - Time.unscaledDeltaTime * 9f) % 360f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 center = rectTransform.rect.center;
            float age = Time.unscaledTime - selectedAt;
            float punch = age < 0.4f ? Mathf.Exp(-12f * age) * 0.025f : 0f;
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * (0.46f + punch);
            Disc(mesh, center, radius, new Color(0.055f, 0.055f, 0.052f), 128);
            Ring(mesh, center, radius, 1f, Alpha(accent, 0.3f));
            Ring(mesh, center, radius * 0.73f, 0.8f, Alpha(accent, 0.14f));
            Ring(mesh, center, radius * 0.44f, 0.8f, Alpha(accent, 0.2f));
            Arc(mesh, center, radius * 0.73f, 1.2f, rotation, rotation + 72f, Alpha(accent, 0.75f), 40);
            Arc(mesh, center, radius * 0.44f, 1f, rotation + 150f, rotation + 196f, Alpha(accent, 0.6f), 32);
            Disc(mesh, Polar(center, radius * 0.73f, rotation), 3f, accent);
            Ring(mesh, center, 9f, 1f, Alpha(accent, 0.75f), 32);
            Disc(mesh, center, 2.5f, accent);
        }
    }
}
