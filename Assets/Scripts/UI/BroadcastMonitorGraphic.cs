using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;
using Phase = Spin.Rhythm.BroadcastHubContent.Phase;

namespace Spin.Rhythm
{
    public sealed class BroadcastMonitorGraphic : Graphic
    {
        private Phase phase;
        private float since, clock;

        public void SetPhase(Phase value)
        {
            phase = value;
            since = Time.unscaledTime;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (Time.unscaledTime - clock < .09f) return;
            clock = Time.unscaledTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float age = Mathf.Max(0f, clock - since);
            bool quiet = phase == Phase.Shutdown || phase == Phase.Awakening || phase == Phase.Solo || phase == Phase.Attacked;
            float noise = phase == Phase.Warning || phase == Phase.Attacked ? 1f - Mathf.Clamp01(age / .85f) : 0f;
            Color phosphor = new Color(.13f, .23f, .17f, .45f);

            for (int i = 1; i < 16; i++)
            {
                float y = Mathf.Lerp(r.yMin, r.yMax, i / 16f);
                Line(mesh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), .65f, Alpha(phosphor, quiet ? .16f : .09f));
            }

            if (noise > 0f)
            {
                float y = Mathf.Lerp(r.yMax - 4f, r.yMin + 4f, Mathf.Clamp01(age / .85f));
                Color band = new Color(.36f, .27f, .19f, noise * .34f);
                Line(mesh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), 3f, band);
            }

            if (quiet) return;
            const int bars = 7, segments = 7;
            float bottom = r.yMin + 11f;
            for (int i = 1; i <= bars; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, i / (bars + 1f));
                float signal = .27f + .62f * Mathf.Abs(Mathf.Sin(clock * 1.8f + i * .71f) * Mathf.Cos(clock * .85f - i));
                int level = Mathf.RoundToInt(signal * segments);
                for (int j = 0; j < segments; j++)
                {
                    float y = bottom + j * 3.2f;
                    Color ink = Alpha(phosphor, j < level ? .38f : .10f);
                    Line(mesh, new Vector2(x - 2f, y), new Vector2(x + 2f, y), 2f, ink);
                }
            }
        }
    }
}
