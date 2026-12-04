using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BroadcastMicrophoneLead : Graphic
    {
        [SerializeField] private Vector2 deckSocket;
        [SerializeField] private Vector2 cableRest;

        private Vector2 microphoneSocket;

        public void SetSocket(Vector2 socket)
        {
            if (microphoneSocket == socket) return;
            microphoneSocket = socket;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (microphoneSocket == Vector2.zero) return;
            Vector2 origin = new Vector2(rectTransform.rect.xMin, rectTransform.rect.yMax);
            var start = origin + deckSocket;
            var bend = origin + cableRest;
            var finish = origin + microphoneSocket;
            Color outline = new Color32(15, 10, 25, 255);
            Color coil = new Color32(81, 53, 76, 255);
            Color glare = new Color32(183, 126, 105, 255);
            Vector2 previous = start;
            const int segments = 144;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector2 center = CablePoint(t, start, bend, finish);
                Vector2 tangent = (CablePoint(Mathf.Min(1f, t + .005f), start, bend, finish)
                    - CablePoint(t - .005f, start, bend, finish)).normalized;
                var normal = new Vector2(-tangent.y, tangent.x);
                float amplitude = Mathf.Clamp01(t * 18f) * Mathf.Clamp01((1f - t) * 17f) * 4.2f;
                float angle = t * 25f * Mathf.PI * 2f;
                Vector2 point = center + (normal * Mathf.Sin(angle) + tangent * (.53f * Mathf.Cos(angle))) * amplitude;
                Line(mesh, previous, point, 5.8f, outline);
                Line(mesh, previous + Vector2.up, point + Vector2.up, 3.1f, coil);
                if (Mathf.Sin(angle) > .18f)
                    Line(mesh, previous + Vector2.up * 1.65f, point + Vector2.up * 1.65f, .9f, glare);
                previous = point;
            }
        }

        private static Vector2 CablePoint(float t, Vector2 start, Vector2 bend, Vector2 finish)
        {
            if (t < .53f)
                return Bezier(start, start + new Vector2(27f, -13f),
                    bend + new Vector2(-86f, -21f), bend, t / .53f);

            return Bezier(bend, bend + new Vector2(49f, 5f),
                finish + new Vector2(-28f, -69f), finish, (t - .53f) / .47f);
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }
    }
}

