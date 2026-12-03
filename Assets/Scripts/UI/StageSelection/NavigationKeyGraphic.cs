using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NavigationKeyGraphic : Graphic
    {
        private enum Mark { Action, Previous, Next, Back }
        [SerializeField] private Mark mark;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            Vector2 center = r.center;
            if (mark == Mark.Action)
            {
                float cut = 15f;
                Vector2 a = r.min;
                Vector2 b = new Vector2(r.xMin + cut, r.yMax);
                Vector2 c = r.max;
                Vector2 d = new Vector2(r.xMax - cut, r.yMin);
                Color fill = new Color(.025f, .07f, .1f, .90f);
                mesh.AddVert(a, fill, Vector2.zero);
                mesh.AddVert(b, fill, Vector2.zero);
                mesh.AddVert(c, fill, Vector2.zero);
                mesh.AddVert(d, fill, Vector2.zero);
                mesh.AddTriangle(0, 1, 2);
                mesh.AddTriangle(0, 2, 3);
                Line(mesh, a, b, 1.5f, color);
                Line(mesh, b, c, 1.5f, color);
                Line(mesh, c, d, 1.5f, color);
                Line(mesh, d, a, 1.5f, color);
                return;
            }
            if (mark == Mark.Back) center.x = r.xMin + 13f;
            float dx = mark == Mark.Next ? 7f : -7f;
            Vector2 tip = center + Vector2.right * dx * .5f;
            Line(mesh, tip + new Vector2(-dx, 8f), tip, 2f, color);
            Line(mesh, tip, tip + new Vector2(-dx, -8f), 2f, color);
            if (mark == Mark.Back)
                Line(mesh, new Vector2(r.xMax - 52f, center.y), new Vector2(r.xMax, center.y), 1f, color);
        }
    }
}
