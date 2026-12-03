using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    // A scene-authored circular orbit; its parent plane supplies the oblique projection.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SelectionOrbitGraphic : Graphic
    {
        private bool selected, conquered, unlocked = true;
        private float detail;
        private Color accent = new Color(.70f, .78f, .90f);
        private Color clearedAccent = SelectionSpaceArt.Gold;

        public void Present(bool active, bool complete, bool available, float zoom, Color tint, Color clearedTint)
        {
            if (selected == active && conquered == complete && unlocked == available && Mathf.Approximately(detail, zoom)
                && accent == tint && clearedAccent == clearedTint) return;
            selected = active; conquered = complete; unlocked = available; detail = zoom; accent = tint; clearedAccent = clearedTint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = rectTransform.rect.width * .5f;
            float emphasis = selected ? detail : 0f;
            Color tint = Color.Lerp(conquered ? clearedAccent : Color.Lerp(accent, SelectionSpaceArt.Gold, .7f), SelectionSpaceArt.SelectionOrange, emphasis);
            float alpha = unlocked ? Mathf.Lerp(.52f, .92f, emphasis) : .28f;
            float halfWidth = Mathf.Lerp(.52f, 1.35f, emphasis) * .5f;
            const float feather = .24f;
            const int segments = 256;
            // Transparent shoulders keep thin ellipses continuous after the plane compresses them.
            for (int index = 0; index <= segments; index++)
            {
                float angle = index * 360f / segments;
                mesh.AddVert(Polar(rectTransform.rect.center, radius - halfWidth - feather, angle), Alpha(tint, 0f), Vector2.zero);
                mesh.AddVert(Polar(rectTransform.rect.center, radius - halfWidth, angle), Alpha(tint, alpha), Vector2.zero);
                mesh.AddVert(Polar(rectTransform.rect.center, radius + halfWidth, angle), Alpha(tint, alpha), Vector2.zero);
                mesh.AddVert(Polar(rectTransform.rect.center, radius + halfWidth + feather, angle), Alpha(tint, 0f), Vector2.zero);
                if (index == 0 || (!unlocked && index % 6 == 0)) continue;
                int previous = (index - 1) * 4;
                for (int strip = 0; strip < 3; strip++)
                {
                    mesh.AddTriangle(previous + strip, previous + strip + 1, previous + strip + 5);
                    mesh.AddTriangle(previous + strip, previous + strip + 5, previous + strip + 4);
                }
            }
        }
    }
}
