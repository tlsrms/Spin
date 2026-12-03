using UnityEngine;
using UnityEngine.UI;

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
            Vector2 focus = bounds.center + Vector2.Scale(bounds.size, new Vector2(-.17f, .035f));
            SelectionSpaceArt.Glow(mesh, focus, bounds.size * .32f, tint, opacity * .6f);
        }
    }
}
