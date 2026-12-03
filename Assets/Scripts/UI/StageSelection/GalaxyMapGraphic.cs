using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Spin.Rhythm.OrbitMesh;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GalaxyMapGraphic : Graphic, IPointerClickHandler
    {
        [SerializeField] private SpinStageCatalog catalog;
        private IReadOnlyList<ChapterGalaxy> galaxies;
        public event System.Action<int> GalaxyClicked;
        internal const int MapEditorIndex = -1;
        private const float WarpSpeed = 54f;
        private const float GalaxyRevealDepth = .6f;
        private const float ScrollDuration = .24f;
        private float clock, depth, driftDistance, driftSpeed;
        private int selected;
        private float scrollPosition, scrollFrom, scrollProgress = 1f;
        private Vector2 landingCenter;
        private float landingRadius;
        private float warpStrength = 1f;
        public float RevealProgress => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GalaxyRevealDepth, .85f, depth));
        public float LockAmount => Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(Mathf.Abs(selected - scrollPosition)));
        public bool IsTravelling => scrollProgress < 1f;
        private int ChapterCount => galaxies != null ? galaxies.Count : catalog == null ? 0 : catalog.Chapters.Count;
        private SpinChapter ChapterAt(int index) => galaxies != null ? galaxies[index].Chapter : catalog.Chapters[index];

        public void Configure(IReadOnlyList<ChapterGalaxy> value)
        {
            galaxies = value;
            raycastTarget = false;
        }

        public void Present(float viewDepth, int chapterIndex, Vector2 destination, float destinationRadius, float warp)
        {
            bool restoring = depth == 0f && viewDepth >= 2f;
            bool revealing = depth < GalaxyRevealDepth && viewDepth >= GalaxyRevealDepth;
            bool selectionChanged = selected != chapterIndex;
            depth = viewDepth;
            selected = chapterIndex;
            raycastTarget = viewDepth >= 1f && viewDepth < 1.001f;
            landingCenter = destination;
            landingRadius = destinationRadius;
            warpStrength = Mathf.Clamp01(warp);
            // Prepare the initial framing while hidden, so its reveal has no settling delay.
            if (restoring || revealing)
            {
                scrollPosition = scrollFrom = selected;
                scrollProgress = 1f;
                driftSpeed = 0f;
            }
            else if (selectionChanged)
            {
                scrollFrom = scrollPosition;
                scrollProgress = 0f;
            }
            SetVerticesDirty();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || IsTravelling || !raycastTarget) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position,
                eventData.pressEventCamera, out Vector2 pointer)) return;
            Rect bounds = rectTransform.rect;
            float scale = GalaxyArt.ViewScale(bounds);
            for (int index = Mathf.Max(MapEditorIndex, selected - 1); index <= Mathf.Min(ChapterCount - 1, selected + 1); index++)
            {
                Vector2 center = CarouselCenter(bounds, index - selected);
                float radius = (index == selected ? GalaxyArt.FocusRadius : 90f) * scale;
                Vector2 offset = (pointer - center) / radius;
                if (offset.x * offset.x + offset.y * offset.y * 1.6f > 1f) continue;
                GalaxyClicked?.Invoke(index);
                return;
            }
        }

        private static Vector2 CarouselCenter(Rect bounds, float offset)
            => GalaxyArt.ChapterFocus(bounds) + Vector2.right * (offset * bounds.width * .292f);

        private void LateUpdate()
        {
            float delta = Time.unscaledDeltaTime;
            clock += delta;
            float targetSpeed = WarpSpeed * warpStrength;
            driftSpeed = Mathf.MoveTowards(driftSpeed, targetSpeed, delta * (driftSpeed < targetSpeed ? 48f : 180f));
            driftDistance += driftSpeed * delta;
            scrollProgress = Mathf.MoveTowards(scrollProgress, 1f, delta / ScrollDuration);
            scrollPosition = Mathf.SmoothStep(scrollFrom, selected, scrollProgress);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            if (bounds.width <= 0f || bounds.height <= 0f) return;
            Quad(mesh, bounds, SelectionSpaceArt.BackgroundColor, SelectionSpaceArt.BackgroundColor);
            float scale = GalaxyArt.ViewScale(bounds);
            float focalLength = 585f * scale;
            float cockpit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .78f, depth));
            if (cockpit < 1f) DrawSpace(mesh, bounds, focalLength, scale);
            if (cockpit > 0f) SelectionSpaceArt.Cockpit(mesh, bounds, cockpit);
            float reveal = RevealProgress;
            if (reveal <= .001f) return;
            float entry = Mathf.Clamp01(depth - 1f);
            float destinationRadius = landingRadius > 0f ? landingRadius : 357f * scale;
            DrawTransit(mesh, bounds, scale, entry, reveal);

            for (int index = MapEditorIndex; index < ChapterCount; index++)
            {
                bool active = index == selected;
                float offset = index - scrollPosition;
                float focus = Mathf.SmoothStep(1f, 0f, Mathf.Abs(offset));
                Vector2 point = CarouselCenter(bounds, offset);
                float radius = Mathf.Lerp(90f, GalaxyArt.FocusRadius, focus) * scale;
                if (active)
                {
                    point = Vector2.Lerp(point, landingCenter, entry);
                    radius = Mathf.Lerp(radius, destinationRadius, entry);
                }
                else radius *= 1f - entry * .65f;
                if (Mathf.Abs(offset) > 1.52f && !active) continue;
                if (point.x + radius * 1.5f < bounds.xMin || point.x - radius * 1.5f > bounds.xMax
                    || point.y + radius < bounds.yMin || point.y - radius > bounds.yMax) continue;
                float fade = active ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, 1f, entry)) : 1f - entry;
                float opacity = reveal * fade * Mathf.Lerp(.34f, 1f, focus);
                float softness = 1f - focus;
                if (index == MapEditorIndex) GalaxyArt.DrawBlackHole(mesh, point, radius, clock, opacity, softness);
                else GalaxyArt.Draw(mesh, point, radius, ChapterAt(index), clock, opacity, softness);
                if (active && entry < 1f)
                {
                    Color ink = Alpha(new Color(.36f, .82f, .94f), opacity * (1f - entry) * focus);
                    for (int corner = 0; corner < 4; corner++)
                    {
                        float dx = corner % 2 == 0 ? -1f : 1f, dy = corner < 2 ? -1f : 1f;
                        float settle = 1f + (1f - focus) * .18f;
                        Vector2 p = point + new Vector2(dx * .98f, dy * .71f) * (radius * settle);
                        Line(mesh, p, p - new Vector2(dx * 13f * scale, 0f), 1.4f * scale, ink);
                        Line(mesh, p, p - new Vector2(0f, dy * 13f * scale), 1.4f * scale, ink);
                    }
                }
            }
        }

        private void DrawTransit(VertexHelper mesh, Rect bounds, float scale, float entry, float opacity)
        {
            float thrust = Mathf.Sin(entry * Mathf.PI);
            Vector2 origin = GalaxyArt.ChapterFocus(bounds);
            for (int i = 0; i < 42; i++)
            {
                float depthLayer = SelectionSpaceArt.Hash(i * 9 + 1);
                float x = Mathf.Repeat(SelectionSpaceArt.Hash(i * 9 + 2) - scrollPosition * (.018f + depthLayer * .05f), 1f);
                float y = SelectionSpaceArt.Hash(i * 9 + 3);
                Vector2 star = bounds.min + Vector2.Scale(bounds.size, new Vector2(.09f + x * .82f, .15f + y * .77f));
                Vector2 offset = star - origin;
                star += offset * (entry * depthLayer * .07f);
                Color ink = Alpha(SelectionSpaceArt.Starlight, opacity * (.12f + depthLayer * .32f));
                if (thrust > .03f)
                    DrawWarpStreak(mesh, star - offset * (.055f * thrust), star, scale, ink, ink.a * thrust);
                Disc(mesh, star, (.48f + depthLayer * .45f) * scale, ink, 5);
            }
            // A distant patrol passes across the upper glass, clear of the selectable targets.
            float pass = Mathf.Repeat(clock + 1f, 15f) / 2.4f;
            if (pass < 1f)
            {
                float brightness = Mathf.Sin(pass * Mathf.PI) * opacity * .46f;
                Color trail = Alpha(new Color(.95f, .30f, .37f), brightness);
                Vector2 originOnGlass = bounds.min + Vector2.Scale(bounds.size, new Vector2(.81f, .69f));
                float bearing = 44f - pass * 30f;
                Arc(mesh, originOnGlass, 194f * scale, 1.2f * scale, bearing, bearing + 16f, trail, 18);
                Arc(mesh, originOnGlass, 201f * scale, .8f * scale, bearing + 6f, bearing + 13f, trail, 10);
            }
            // The receiver lamp in the painted dashboard briefly catches light on a course change.
            Vector2 lamp = bounds.min + Vector2.Scale(bounds.size, new Vector2(.607f, .067f));
            float signal = Mathf.Max(thrust, Mathf.Sin(scrollProgress * Mathf.PI));
            if (signal > .01f)
                SelectionSpaceArt.Glow(mesh, lamp, new Vector2(22f, 11f) * scale, new Color(.27f, .83f, 1f), signal * .62f);
        }

        private void DrawSpace(VertexHelper mesh, Rect bounds, float focalLength, float scale)
        {
            Vector2 warpGaze = new Vector2(Mathf.Sin(driftDistance * .004f) * .65f, Mathf.Sin(driftDistance * .003f) * .35f);
            Vector2 cameraGaze = Vector2.Lerp(warpGaze, new Vector2(scrollPosition * 6f, 0f),
                Mathf.Clamp01(depth / GalaxyRevealDepth));
            Vector2 parallax = cameraGaze * (-3f * scale);
            SelectionSpaceArt.Nebula(mesh, bounds.center + parallax + new Vector2(-240f, 130f) * scale,
                new Vector2(900f, 540f) * scale, new Color(.15f, .28f, .48f), new Color(.3f, .15f, .36f),
                .4f, -24f, new Vector2(driftDistance * .0007f, 0f));
            SelectionSpaceArt.Nebula(mesh, bounds.center + parallax * 1.7f + new Vector2(440f, -170f) * scale,
                new Vector2(620f, 340f) * scale, new Color(.16f, .2f, .34f), new Color(.17f, .32f, .4f),
                .22f, 32f, new Vector2(0f, driftDistance * .001f));
            float warp = depth >= GalaxyRevealDepth ? 0f : Mathf.Clamp01(driftSpeed / WarpSpeed);
            SelectionSpaceArt.Glow(mesh, bounds.center + parallax, new Vector2(190f, 125f) * scale,
                new Color(.28f, .55f, 1f), warp * .2f);
            for (int index = 0; index < 720; index++)
            {
                int seed = index * 7;
                Vector3 world = new Vector3((SelectionSpaceArt.Hash(seed + 1) - .5f) * 170f,
                    (SelectionSpaceArt.Hash(seed + 2) - .5f) * 110f,
                    Mathf.Repeat(SelectionSpaceArt.Hash(seed + 3) * 160f - driftDistance, 160f) - 80f);
                Vector3 view = ToView(world, cameraGaze);
                if (view.z <= 2f) continue;
                Vector2 point = bounds.center + new Vector2(view.x, view.y) * (focalLength / view.z);
                if (!bounds.Contains(point)) continue;
                float weight = SelectionSpaceArt.Hash(seed + 4);
                float size = Mathf.Clamp((.018f + weight * .025f) * focalLength / view.z, .28f * scale, 1.8f * scale);
                Color tint = Color.Lerp(new Color(.6f, .76f, 1f), new Color(1f, .85f, .69f), weight);
                float opacity = Mathf.Clamp01((view.z - 2f) / 5f) * (.25f + weight * .6f);
                if (warp > .001f)
                {
                    Vector3 tail = ToView(world + new Vector3(0f, 0f, driftSpeed * .16f), cameraGaze);
                    Vector2 trailEnd = bounds.center + new Vector2(tail.x, tail.y) * (focalLength / tail.z);
                    DrawWarpStreak(mesh, trailEnd, point, Mathf.Max(size, .7f * scale) * 1.8f,
                        tint, opacity * warp);
                }
                Disc(mesh, point, size, Alpha(tint, opacity), 6);
                if (index % 13 == 0)
                    SelectionSpaceArt.Glow(mesh, point, Vector2.one * size * 7f, tint, opacity * .25f);
            }
        }

        private static Vector3 ToView(Vector3 point, Vector2 gaze)
        {
            float yaw = gaze.x * Mathf.Deg2Rad, pitch = gaze.y * Mathf.Deg2Rad;
            float sy = Mathf.Sin(yaw), cy = Mathf.Cos(yaw), sp = Mathf.Sin(pitch), cp = Mathf.Cos(pitch);
            return new Vector3(point.x * cy - point.z * sy,
                -point.x * sy * sp + point.y * cp - point.z * cy * sp,
                point.x * sy * cp + point.y * sp + point.z * cy * cp);
        }

        private static void DrawWarpStreak(VertexHelper mesh, Vector2 tail, Vector2 head, float width,
            Color tint, float opacity)
        {
            Vector2 direction = (head - tail).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x) * width;
            int start = mesh.currentVertCount;
            mesh.AddVert(tail, Alpha(tint, 0f), Vector2.zero);
            mesh.AddVert(head - normal, Alpha(tint, 0f), Vector2.zero);
            mesh.AddVert(head, Alpha(tint, opacity), Vector2.zero);
            mesh.AddVert(head + normal, Alpha(tint, 0f), Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Quad(VertexHelper mesh, Rect bounds, Color left, Color right)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(bounds.xMin, bounds.yMin), left, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMin, bounds.yMax), left, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMax, bounds.yMax), right, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMax, bounds.yMin), right, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
