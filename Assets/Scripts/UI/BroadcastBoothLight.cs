using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class BroadcastBoothLight : MonoBehaviour
    {
        private const int MapWidth = 144;
        private const int MapHeight = 108;
        private const float AccentScale = 2f;
        private const int FirstAccent = 2;

        private static readonly int LightMap = Shader.PropertyToID("_BoothLightMap");
        private static readonly int Dimensions = Shader.PropertyToID("_BoothDimensions");
        private static readonly int KeyPosition = Shader.PropertyToID("_BoothKeyPosition");
        private static readonly int KeyColor = Shader.PropertyToID("_BoothKeyColor");
        private static readonly int EquipmentPosition = Shader.PropertyToID("_BoothEquipmentPosition");
        private static readonly int EquipmentColor = Shader.PropertyToID("_BoothEquipmentColor");
        private static readonly int Ambient = Shader.PropertyToID("_BoothAmbient");

        [SerializeField] private Light source;
        [SerializeField] private Light equipmentLight;
        [SerializeField] private Light[] accents;
        [SerializeField] private Color ambientColor = new Color(.66f, .72f, .84f);

        private readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
        private readonly Color32[] pixels = new Color32[MapWidth * MapHeight];
        private BroadcastBoothLightCoordinates[] receivers;
        private Vector4[] positions;
        private Vector4[] radiances;
        private Texture2D lightMap;
        private RectTransform booth;
        private Rect lastRect;
        private bool initialized;

        private void OnEnable()
        {
            booth = (RectTransform)transform;
            lightMap = new Texture2D(MapWidth, MapHeight, TextureFormat.RGBA32, false, true)
            {
                name = gameObject.name + " light field",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            positions = new Vector4[FirstAccent + (accents?.Length ?? 0)];
            radiances = new Vector4[positions.Length];
            receivers = GetComponentsInChildren<BroadcastBoothLightCoordinates>(true);
            Canvas.willRenderCanvases += UpdateLighting;
            UpdateLighting();
            foreach (var receiver in receivers)
                receiver.RefreshMaterial();
        }

        internal Material LitMaterialFor(Material original)
        {
            if (lightMap == null || original == null || !original.HasProperty(LightMap)) return original;
            if (materials.TryGetValue(original, out Material lit)) return lit;

            lit = new Material(original) { hideFlags = HideFlags.HideAndDontSave };
            lit.SetTexture(LightMap, lightMap);
            lit.SetVector(Ambient, QualitySettings.activeColorSpace == ColorSpace.Linear ? ambientColor.linear : ambientColor);
            SetLightParameters(lit, booth.rect);
            materials.Add(original, lit);
            return lit;
        }

        private void UpdateLighting()
        {
            Rect rect = booth.rect;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            bool dirty = !initialized || rect != lastRect;
            Matrix4x4 worldToLocal = booth.worldToLocalMatrix;
            dirty |= ReadLight(source, 0, rect.min, worldToLocal, linear);
            dirty |= ReadLight(equipmentLight, 1, rect.min, worldToLocal, linear);
            for (int i = FirstAccent; i < positions.Length; i++)
                dirty |= ReadLight(accents[i - FirstAccent], i, rect.min, worldToLocal, linear);

            Vector4 ambient = linear ? ambientColor.linear : ambientColor;
            foreach (Material material in materials.Values)
                material.SetVector(Ambient, ambient);

            if (!dirty) return;
            lastRect = rect;
            initialized = true;
            foreach (Material material in materials.Values)
                SetLightParameters(material, rect);

            Vector4 key = positions[0];
            for (int y = 0; y < MapHeight; y++)
            {
                float py = (y + .5f) * rect.height / MapHeight;
                for (int x = 0; x < MapWidth; x++)
                {
                    float px = (x + .5f) * rect.width / MapWidth;
                    Vector3 trim = Vector3.zero;
                    for (int i = FirstAccent; i < positions.Length; i++)
                    {
                        Vector4 radiance = radiances[i];
                        trim += new Vector3(radiance.x, radiance.y, radiance.z) * Falloff(positions[i], px, py);
                    }

                    pixels[y * MapWidth + x] = new Color32(Encode(trim.x / AccentScale),
                        Encode(trim.y / AccentScale), Encode(trim.z / AccentScale), Encode(Falloff(key, px, py)));
                }
            }

            lightMap.SetPixels32(pixels);
            lightMap.Apply(false, false);
        }

        private void SetLightParameters(Material material, Rect rect)
        {
            material.SetVector(Dimensions, new Vector4(rect.width, rect.height, 0f, 0f));
            material.SetVector(KeyPosition, positions[0]);
            material.SetVector(KeyColor, radiances[0]);
            material.SetVector(EquipmentPosition, positions[1]);
            material.SetVector(EquipmentColor, radiances[1]);
        }

        private bool ReadLight(Light lamp, int slot, Vector2 origin, Matrix4x4 worldToLocal, bool linear)
        {
            Vector4 point = Vector4.zero;
            Vector4 radiance = Vector4.zero;
            if (lamp != null && lamp.isActiveAndEnabled && lamp.intensity > 0f && lamp.range > 0f)
            {
                Vector3 local = worldToLocal.MultiplyPoint3x4(lamp.transform.position);
                point = new Vector4(local.x - origin.x, local.y - origin.y, Mathf.Max(.001f, local.z), 1f / lamp.range);
                Color hue = linear ? lamp.color.linear : lamp.color;
                radiance = new Vector4(hue.r, hue.g, hue.b, 0f) * lamp.intensity;
            }

            bool changed = !point.Equals(positions[slot]) || !radiance.Equals(radiances[slot]);
            positions[slot] = point;
            radiances[slot] = radiance;
            return changed;
        }

        private static float Falloff(Vector4 point, float x, float y)
        {
            if (point.w <= 0f) return 0f;

            float dx = (point.x - x) * point.w;
            float dy = (point.y - y) * point.w;
            float value = Mathf.Clamp01(1f - dx * dx - dy * dy);
            return value * value;
        }

        private static byte Encode(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= UpdateLighting;
            Texture2D previousMap = lightMap;
            lightMap = null;
            if (receivers != null)
                foreach (var receiver in receivers)
                    if (receiver != null) receiver.RefreshMaterial();

            foreach (Material lit in materials.Values)
                Release(lit);

            materials.Clear();
            Release(previousMap);
            initialized = false;
        }

        private static void Release(Object item)
        {
            if (item == null) return;
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }
    }
}
