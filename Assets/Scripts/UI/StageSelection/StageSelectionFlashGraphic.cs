using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StageSelectionFlashGraphic : Graphic
    {
        private bool active, finale;
        private float age;
        private Color tint;
        public float PeakOpacity => finale ? .15f : .085f;
        public float Duration => finale ? .3f : .18f;
        public float Opacity => active ? PeakOpacity * Mathf.Pow(1f - Mathf.Clamp01(age / Duration), 3f) : 0f;

        public void Present(float elapsed, bool selectionChanged, bool mainStage, Color accent)
        {
            age = Mathf.Max(0f, elapsed);
            finale = mainStage;
            tint = Color.Lerp(SelectionSpaceArt.Starlight, accent, finale ? .25f : .12f);
            bool visible = selectionChanged && age < Duration;
            if (!visible && !active) return;
            active = visible;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float opacity = Opacity;
            if (opacity < .001f) return;
            Rect bounds = rectTransform.rect;
            Color color = Alpha(tint, opacity);
            mesh.AddVert(new Vector2(bounds.xMin, bounds.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMin, bounds.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMax, bounds.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMax, bounds.yMin), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
            SelectionSpaceArt.Glow(mesh, bounds.center + new Vector2(-bounds.width * .22f, -bounds.height * .12f),
                bounds.size * .7f, tint, opacity * .65f);
        }
    }
}
