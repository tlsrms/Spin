using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    internal static class OrbitMesh
    {
        public static Color Alpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        public static Vector2 Polar(Vector2 center, float radius, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return center + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
        }

        public static void Glow(VertexHelper mesh, Vector2 origin, float radius, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(origin, tint, Vector2.zero);
            for (int i = 0; i <= 64; i++)
                mesh.AddVert(Polar(origin, radius, i * 360f / 64), Alpha(tint, 0f), Vector2.zero);
            for (int i = 0; i < 64; i++) mesh.AddTriangle(start, start + i + 1, start + i + 2);
        }

        public static void Disc(VertexHelper mesh, Vector2 center, float radius, Color tint, int segments = 24)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= segments; i++)
                mesh.AddVert(Polar(center, radius, i * 360f / segments), tint, Vector2.zero);
            for (int i = 0; i < segments; i++) mesh.AddTriangle(start, start + i + 1, start + i + 2);
        }

        public static void Ring(VertexHelper mesh, Vector2 center, float radius, float width, Color tint,
            int segments = 128) => Arc(mesh, center, radius, width, 0f, 360f, tint, segments);

        public static void Arc(VertexHelper mesh, Vector2 center, float radius, float width,
            float fromDegrees, float toDegrees, Color tint, int segments = 16)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(fromDegrees, toDegrees, (float)i / segments);
                mesh.AddVert(Polar(center, Mathf.Max(0f, radius - width * 0.5f), angle), tint, Vector2.zero);
                mesh.AddVert(Polar(center, radius + width * 0.5f, angle), tint, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                int index = start + i * 2;
                mesh.AddTriangle(index, index + 1, index + 3);
                mesh.AddTriangle(index, index + 3, index + 2);
            }
        }

        public static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint)
        {
            Vector2 direction = (to - from).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x) * (width * 0.5f);
            int start = mesh.currentVertCount;
            mesh.AddVert(from - normal, tint, Vector2.zero);
            mesh.AddVert(from + normal, tint, Vector2.zero);
            mesh.AddVert(to + normal, tint, Vector2.zero);
            mesh.AddVert(to - normal, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        public static void Slash(VertexHelper mesh, Vector2 tail, Vector2 tip, float width, Color tint)
        {
            Vector2 direction = (tip - tail).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x) * (width * .5f);
            Vector2 shoulder = Vector2.Lerp(tail, tip, .72f);
            int start = mesh.currentVertCount;
            mesh.AddVert(tail, tint, Vector2.zero);
            mesh.AddVert(shoulder + normal, tint, Vector2.zero);
            mesh.AddVert(tip, tint, Vector2.zero);
            mesh.AddVert(shoulder - normal, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
