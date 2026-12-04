using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;
using Phase = Spin.Rhythm.BroadcastHubContent.Phase;

namespace Spin.Rhythm
{
    public sealed class BroadcastConsoleGraphic : Graphic
    {
        private enum Display { Raster, Radar, Carrier }

        [SerializeField] private Display display;

        private static readonly Color Amber = new Color32(246, 184, 105, 255);
        private float clock, phaseStarted;
        private int sector;
        private Phase phase;

        private bool Jammed => phase == Phase.Warning || phase == Phase.Attacked;
        private bool Offline => phase == Phase.Shutdown;

        public void SetSector(int value)
        {
            sector = value;
            SetVerticesDirty();
        }

        public void SetPhase(Phase value)
        {
            phase = value;
            phaseStarted = Time.unscaledTime;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (display == Display.Raster || Time.unscaledTime < clock + .055f) return;
            clock = Time.unscaledTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            if (bounds.width <= 0f || bounds.height <= 0f) return;
            switch (display)
            {
                case Display.Raster:
                    for (float y = bounds.yMin + 1f; y < bounds.yMax; y += 4f)
                        Line(mesh, new Vector2(bounds.xMin, y), new Vector2(bounds.xMax, y), 1.15f, color);
                    break;
                case Display.Radar:
                    DrawRadar(mesh, bounds);
                    break;
                case Display.Carrier:
                    DrawCarrier(mesh, bounds);
                    break;
            }
        }

        private void DrawRadar(VertexHelper mesh, Rect bounds)
        {
            Vector2 center = bounds.center;
            float radius = Mathf.Min(bounds.width, bounds.height) * .41f;
            Color grid = Alpha(color, .14f);
            Color marks = Alpha(color, .42f);
            Color signal = Jammed ? Amber : color;

            for (float x = center.x % 24f + bounds.xMin + 12f; x < bounds.xMax; x += 24f)
            for (float y = center.y % 24f + bounds.yMin + 12f; y < bounds.yMax; y += 24f)
                Line(mesh, new Vector2(x - 1, y), new Vector2(x + 1, y), 2f, grid);

            Line(mesh, new Vector2(bounds.xMin + 10f, center.y), new Vector2(bounds.xMax - 10f, center.y), 1f, grid);
            Line(mesh, new Vector2(center.x, bounds.yMin + 4f), new Vector2(center.x, bounds.yMax - 4f), 1f, grid);
            for (int ring = 1; ring <= 4; ring++)
                Ring(mesh, center, radius * ring / 4f, ring == 4 ? 2f : 1.25f, ring == 4 ? marks : grid, 64);
            for (int tick = 0; tick < 48; tick++)
            {
                float a = tick * 7.5f;
                float length = tick % 4 == 0 ? 12f : 5f;
                Line(mesh, Polar(center, radius + 4f, a), Polar(center, radius + 4f + length, a), 1.5f, marks);
            }

            if (Offline) return;
            float sweep = Mathf.Repeat(134f - clock * 48f, 360f);
            for (int part = 13; part >= 0; part--)
            {
                float angle = sweep + part * 2.25f;
                Line(mesh, center, Polar(center, radius, angle), part == 0 ? 2.2f : 4f,
                    Alpha(signal, part == 0 ? .78f : .14f * (1f - part / 14f)));
            }

            for (int i = 0; i < 18; i++)
            {
                float angle = SelectionSpaceArt.Hash(i * 3 + sector * 29 + 8) * 360f;
                float distance = Mathf.Lerp(.13f, .96f, SelectionSpaceArt.Hash(i * 5 + 31));
                Vector2 point = Polar(center, radius * distance, angle);
                point = new Vector2(Mathf.Round(point.x), Mathf.Round(point.y));
                float echo = Mathf.Exp(-Mathf.Repeat(angle - sweep, 360f) / 51f);
                bool relay = phase >= Phase.Awakening && i * .25f <= clock - phaseStarted;
                float brightness = relay ? .86f : .22f + echo * .72f;
                Line(mesh, point - Vector2.right * 1.5f, point + Vector2.right * 1.5f, 3f, Alpha(signal, brightness));
            }

            if (sector == 0) return;
            Vector2 fix = Polar(center, radius * .68f, 30f + sector * 15f);
            for (int segment = 0; segment < 11; segment++)
                Line(mesh, Vector2.Lerp(center, fix, segment / 11f),
                    Vector2.Lerp(center, fix, (segment + .48f) / 11f), 1.5f, Alpha(Amber, .58f));
            for (int side = 0; side < 4; side++)
            {
                Vector2 corner = fix + new Vector2(side % 2 == 0 ? -10f : 10f, side < 2 ? -10f : 10f);
                Line(mesh, corner, new Vector2(fix.x, corner.y), 2f, Amber);
                Line(mesh, corner, new Vector2(corner.x, fix.y), 2f, Amber);
            }
            Disc(mesh, center, 3.5f, color, 4);
        }

        private void DrawCarrier(VertexHelper mesh, Rect bounds)
        {
            Color grid = Alpha(color, .15f);
            for (int column = 1; column < 12; column++)
            {
                float x = Mathf.Lerp(bounds.xMin, bounds.xMax, column / 12f);
                Line(mesh, new Vector2(x, bounds.yMin), new Vector2(x, bounds.yMax), 1f, grid);
            }
            for (int row = 1; row < 6; row++)
            {
                float y = Mathf.Lerp(bounds.yMin, bounds.yMax, row / 6f);
                Line(mesh, new Vector2(bounds.xMin, y), new Vector2(bounds.xMax, y), 1f, grid);
            }

            float strength = Offline ? 0f : phase == Phase.Preparing || Jammed ? .42f : .19f;
            Color signal = Jammed || phase == Phase.Preparing ? Amber : color;
            Vector2 previous = new Vector2(bounds.xMin, bounds.center.y);
            const int samples = 64;
            for (int sample = 0; sample <= samples; sample++)
            {
                float position = sample / (float)samples;
                float time = clock * 3.4f - position * 21f;
                float envelope = Mathf.Sin(position * Mathf.PI);
                float wave = Mathf.Sin(time * 1.4f) * Mathf.Sin(time * .24f) + .3f * Mathf.Sin(time * 3.9f);
                float height = Mathf.Round(wave * bounds.height * strength * envelope / 3f) * 3f;
                float x = Mathf.Lerp(bounds.xMin, bounds.xMax, position);
                Vector2 step = new Vector2(x, previous.y);
                Vector2 current = new Vector2(x, bounds.center.y + height);
                Line(mesh, previous, step, 2f, Alpha(signal, .9f));
                Line(mesh, step, current, 2f, Alpha(signal, .9f));
                previous = current;
            }
        }
    }
}
