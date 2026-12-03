using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    internal static class ComicBackdrop
    {
        private static readonly Color Paper = new Color32(16, 16, 34, 255);
        private static readonly Color BluePanel = new Color32(39, 57, 99, 255);
        private static readonly Color OrangePanel = new Color32(86, 42, 40, 255);

        public static void Draw(VertexHelper mesh, Rect rect)
        {
            Line(mesh, new Vector2(rect.xMin, rect.center.y), new Vector2(rect.xMax, rect.center.y),
                rect.height, Paper);

            Vector2 left = new Vector2(rect.xMin, rect.yMax);
            Vector2 right = new Vector2(rect.xMax, rect.yMin);
            Vector2 diagonal = new Vector2(rect.width, -rect.height);
            DrawCorner(mesh, left, diagonal, BluePanel, OrbitBoardGraphic.ChordTint(0));
            DrawCorner(mesh, right, -diagonal, OrangePanel, OrbitBoardGraphic.ChordTint(1));
        }

        private static void DrawCorner(VertexHelper mesh, Vector2 corner, Vector2 size, Color panel, Color accent)
        {
            Quad(mesh, corner, size, new Vector2(.76f, 0f), new Vector2(.32f, .24f),
                new Vector2(0f, .88f), OrbitBoardGraphic.Ink);
            Quad(mesh, corner, size, new Vector2(.69f, 0f), new Vector2(.28f, .21f),
                new Vector2(0f, .79f), panel);
            Quad(mesh, corner, size, new Vector2(.50f, 0f), new Vector2(.14f, .19f),
                new Vector2(0f, .47f), Color.Lerp(panel, accent, .18f));

            Vector2 top = Point(corner, size, .70f, .021f);
            Vector2 elbow = Point(corner, size, .318f, .238f);
            Vector2 bottom = Point(corner, size, .015f, .81f);
            float unit = Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.y)) / 900f;
            Color edge = Alpha(accent, .34f);
            Line(mesh, top, elbow, 2.5f * unit, edge);
            Line(mesh, elbow, bottom, 2.5f * unit, edge);

            for (int row = 0; row < 16; row++)
            {
                for (int col = 0; col < 19 - row; col++)
                {
                    float x = .018f + (col + (row % 2) * .5f) * .012f;
                    float y = .024f + row * .019f;
                    float dot = (3.5f - row * .11f - col * .095f) * unit;
                    Disc(mesh, Point(corner, size, x, y), dot, Alpha(Paper, .58f), 7);
                }
            }

            Color star = Alpha(OrbitBoardGraphic.Cream, .38f);
            Vector2 a = Point(corner, size, .26f, .085f);
            Vector2 b = Point(corner, size, .07f, .44f);
            Slash(mesh, a - Vector2.up * 7f * unit, a + Vector2.up * 7f * unit, 3f * unit, star);
            Slash(mesh, a - Vector2.right * 5f * unit, a + Vector2.right * 5f * unit, 2f * unit, star);
            Disc(mesh, b, 2f * unit, star, 8);
        }

        private static Vector2 Point(Vector2 origin, Vector2 size, float x, float y)
            => origin + new Vector2(x * size.x, y * size.y);

        private static void Quad(VertexHelper mesh, Vector2 origin, Vector2 size, Vector2 b, Vector2 c, Vector2 d,
            Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(origin, color, Vector2.zero);
            mesh.AddVert(Point(origin, size, b.x, b.y), color, Vector2.zero);
            mesh.AddVert(Point(origin, size, c.x, c.y), color, Vector2.zero);
            mesh.AddVert(Point(origin, size, d.x, d.y), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
