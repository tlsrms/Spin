using UnityEngine;
using UnityEngine.UI;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BroadcastWindowGraphic : Graphic
    {
        [SerializeField, Range(0f, 1f)] private float galaxyBrightness = .62f;
        [SerializeField] private bool relaysOnly;
        private SpinChapter chapter;
        private float clock;
        private float relayStart;
        private bool relays;
        public void SetPhase(BroadcastHubContent.Phase phase)
        {
            bool active = phase >= BroadcastHubContent.Phase.Awakening;
            if (active && (!relays || phase == BroadcastHubContent.Phase.Awakening))
                relayStart = phase == BroadcastHubContent.Phase.Awakening ? Time.unscaledTime : Time.unscaledTime - 8f;
            relays = active;
            SetVerticesDirty();
        }

        public void SetChapter(SpinChapter value) => chapter = value;

        private void LateUpdate()
        {
            if (Time.unscaledTime < clock + .08f) return;
            clock = Time.unscaledTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (relaysOnly && !relays) return;
            Rect bounds = rectTransform.rect;
            float radius = Mathf.Min(bounds.width * .20f, bounds.height * .42f);
            if (radius <= 0f) return;
            Vector2 center = bounds.center + new Vector2(Mathf.Sin(clock * .05f) * 7f, 0f);
            if (galaxyBrightness > 0f)
                GalaxyArt.Draw(mesh, center, radius, chapter, clock * .45f, galaxyBrightness, .3f);
            for (int i = 0; i < 28; i++)
            {
                float seed = SelectionSpaceArt.Hash(i * 3 + 1);
                float x = Mathf.Repeat(seed + clock * (.00045f + seed * .00035f), 1f);
                float y = SelectionSpaceArt.Hash(i * 3 + 2);
                Vector2 point = bounds.min + Vector2.Scale(bounds.size, new Vector2(x, y));
                float envelope = Mathf.Sin(x * Mathf.PI) * Mathf.Sin(y * Mathf.PI);
                float brightness = (.48f + Mathf.Sin(clock * (1.2f + seed) + i) * .18f) * envelope;
                if (!relaysOnly)
                    Disc(mesh, point, .5f + seed * .8f, Alpha(SelectionSpaceArt.Starlight, brightness), 6);
                if (!relays) continue;
                float distance = Mathf.Abs(x - .5f) * 2f;
                float elapsed = clock - relayStart - 5f * (1f - distance) * (1f - distance);
                if (elapsed < 0f) continue;
                Disc(mesh, point, 1.1f + seed, Alpha(SelectionSpaceArt.Starlight, .75f * envelope), 8);
                if (elapsed < 1.6f)
                    Ring(mesh, point, 2f + elapsed * 8f, 1f, Alpha(SelectionSpaceArt.Starlight, (.7f - elapsed * .43f) * envelope));
            }
        }
    }
}
