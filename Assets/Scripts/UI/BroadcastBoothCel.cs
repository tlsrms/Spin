using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BroadcastBoothCel : RawImage
    {
        [SerializeField] private Mesh geometry;

        private Vector3[] points;
        private Vector2[] coordinates;
        private int[] indices;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (geometry == null) return;
            if (points == null)
            {
                points = geometry.vertices;
                coordinates = geometry.uv;
                indices = geometry.triangles;
            }

            Rect bounds = rectTransform.rect;
            for (int i = 0; i < points.Length; i++)
            {
                var position = new Vector2(bounds.xMin + bounds.width * points[i].x,
                    bounds.yMax - bounds.height * points[i].y);
                mesh.AddVert(position, color, coordinates[i]);
            }

            for (int i = 0; i < indices.Length; i += 3)
                mesh.AddTriangle(indices[i], indices[i + 1], indices[i + 2]);
        }
    }
}

