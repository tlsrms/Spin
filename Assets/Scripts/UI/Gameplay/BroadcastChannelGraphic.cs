using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    public sealed class BroadcastChannelGraphic : MaskableGraphic
    {
        [SerializeField] private RhythmSession session;
        [SerializeField] private int lane;
        [SerializeField] private RawImage portrait;
        [SerializeField] private Text status;
        [SerializeField] private CanvasGroup feed;
        private float openedAt;
        private float lastHit = float.NegativeInfinity;
        private bool dropout;
        private float level;

        protected override void OnEnable()
        {
            base.OnEnable();
            openedAt = Time.unscaledTime;
            if (session == null) return;
            session.Judged += OnHit;
            session.StateChanged += Refresh;
            session.TrackChanged += Refresh;
            Refresh();
        }

        protected override void OnDisable()
        {
            if (session != null)
            {
                session.Judged -= OnHit;
                session.StateChanged -= Refresh;
                session.TrackChanged -= Refresh;
            }
            base.OnDisable();
        }

        private void Refresh()
        {
            lastHit = float.NegativeInfinity;
            dropout = false;
            if (status == null) return;
            switch (session.State)
            {
                case SessionState.Playing: status.text = "ON AIR"; break;
                case SessionState.Paused: status.text = "PAUSED"; break;
                case SessionState.Finished: status.text = "OFF AIR"; break;
                default: status.text = "STANDBY"; break;
            }
        }

        private void OnHit(HitResult hit)
        {
            if (hit.Lane != lane) return;
            lastHit = Time.unscaledTime;
            dropout = hit.Grade == HitGrade.Miss;
        }

        private void LateUpdate()
        {
            if (session == null || portrait == null) return;
            if (feed != null)
                feed.alpha = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - openedAt - lane * .10f) / .22f);
            float age = Time.unscaledTime - lastHit;
            float hit = Mathf.Clamp01(1f - age / .28f);
            float next = dropout ? 0f : hit;
            if (Mathf.Abs(next - level) > .002f) { level = next; SetVerticesDirty(); }
            portrait.rectTransform.localScale = Vector3.one * (1f + (dropout ? 0f : hit * hit * .022f));
            float light = 1f - (dropout ? .22f * hit : 0f);
            portrait.color = new Color(light, light, light, 1f);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            Color tint = OrbitBoardGraphic.ChordTint(lane);
            Color ink = OrbitBoardGraphic.Ink;
            float side = lane == 0 ? -1f : 1f;
            PanelBand(mesh, new Rect(r.position + new Vector2(6f * side, -6f), r.size), Alpha(tint, .68f));
            PanelBand(mesh, r, ink);

            Rect art = Rect.MinMaxRect(r.xMin + 5f, r.yMin + 50f, r.xMax - 5f, r.yMax - 48f);
            Color shade = lane == 0 ? new Color32(57, 79, 133, 255) : new Color32(154, 78, 49, 255);
            PanelBand(mesh, art, shade);
            int start = mesh.currentVertCount;
            Color highlight = Color.Lerp(shade, tint, .38f);
            mesh.AddVert(new Vector2(art.xMin, art.yMax), highlight, Vector2.zero);
            mesh.AddVert(new Vector2(art.xMax, art.yMax), highlight, Vector2.zero);
            mesh.AddVert(new Vector2(art.xMax, art.yMin + art.height * .38f), highlight, Vector2.zero);
            mesh.AddVert(new Vector2(art.xMin, art.yMin + art.height * .72f), highlight, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);

            // Printed dots fade into the flat color toward the portrait.
            float outerEdge = side < 0f ? art.xMin : art.xMax;
            for (int row = 0; row < 12; row++)
            {
                for (int col = 0; col < 10; col++)
                {
                    float size = 2.6f - col * .17f - row * .073f;
                    Vector2 point = new Vector2(outerEdge - side * (8f + col * 9f + row % 2 * 4.5f),
                        art.yMin + 8f + row * 9f);
                    Disc(mesh, point, size, Alpha(ink, .68f), 8);
                }
            }

            PanelBand(mesh, Rect.MinMaxRect(r.xMin + 5f, r.yMax - 47f, r.xMax - 5f, r.yMax - 5f),
                Color.Lerp(ink, shade, .35f));
            float step = (r.width - 32f) / 16f;
            for (int bar = 0; bar < 16; bar++)
            {
                float x = r.xMin + 16f + step * (bar + .5f);
                Line(mesh, new Vector2(x, r.yMin + 12f), new Vector2(x, r.yMin + 20f), step * .70f,
                    bar < level * 16 ? tint : Color.Lerp(ink, shade, .43f));
            }
        }

        private static void PanelBand(VertexHelper mesh, Rect r, Color color)
        {
            Line(mesh, new Vector2(r.xMin, r.center.y), new Vector2(r.xMax, r.center.y), r.height, color);
        }
    }
}
