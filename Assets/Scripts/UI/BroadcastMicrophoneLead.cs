using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BroadcastMicrophoneLead : Graphic
    {
        [SerializeField] private Vector2 deckSocket;
        [SerializeField] private Vector2 microphoneSocket;
        [SerializeField] private bool microphoneOnDesk;

        public void SetSocket(Vector2 socket, bool onDesk = false)
        {
            if (microphoneSocket == socket && microphoneOnDesk == onDesk) return;
            microphoneSocket = socket;
            microphoneOnDesk = onDesk;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (microphoneSocket == Vector2.zero) return;
            Vector2 origin = new Vector2(rectTransform.rect.xMin, rectTransform.rect.yMax);
            var start = origin + deckSocket;
            var finish = origin + microphoneSocket;
            var departure = start + (microphoneOnDesk ? new Vector2(24f, -18f) : new Vector2(22f, -26f));
            var approach = finish + (microphoneOnDesk ? new Vector2(16f, 10f) : new Vector2(-23f, -21f));
            DrawCable(mesh, start, departure, approach, finish, new Vector2(1f, -1.2f), 4.4f, new Color32(30, 10, 21, 112));
            DrawCable(mesh, start, departure, approach, finish, Vector2.zero, 3.8f, new Color32(35, 18, 26, 255));
            DrawCable(mesh, start, departure, approach, finish, Vector2.up * .35f, 1.25f, new Color32(156, 108, 118, 255));
        }

        private static void DrawCable(VertexHelper mesh, Vector2 start, Vector2 departure, Vector2 approach,
            Vector2 finish, Vector2 offset, float width, Color32 color)
        {
            const int segments = 48;
            int first = mesh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector2 point = Bezier(start, departure, approach, finish, t) + offset;
                float u = 1f - t;
                Vector2 tangent = (u * u * (departure - start) + 2f * u * t * (approach - departure)
                    + t * t * (finish - approach)).normalized;
                var side = new Vector2(-tangent.y, tangent.x) * (.5f * width);
                mesh.AddVert(point - side, color, Vector2.zero);
                mesh.AddVert(point + side, color, Vector2.zero);
                if (i == 0) continue;
                int finishPair = first + i * 2;
                mesh.AddTriangle(finishPair - 2, finishPair - 1, finishPair);
                mesh.AddTriangle(finishPair - 1, finishPair + 1, finishPair);
            }
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }
    }
}

