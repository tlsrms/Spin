using UnityEngine;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [DisallowMultipleComponent]
    public sealed class BroadcastBoothLightCoordinates : BaseMeshEffect, IMaterialModifier
    {
        public Material GetModifiedMaterial(Material baseMaterial)
        {
            var light = GetComponentInParent<BroadcastBoothLight>();
            return light != null ? light.LitMaterialFor(baseMaterial) : baseMaterial;
        }

        internal void RefreshMaterial() => graphic.SetMaterialDirty();

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;

            var booth = GetComponentInParent<BroadcastBoothLight>()?.transform as RectTransform;
            if (booth == null) return;

            Rect bounds = booth.rect;
            if (bounds.width <= 0f || bounds.height <= 0f) return;

            Matrix4x4 toBooth = booth.worldToLocalMatrix * transform.localToWorldMatrix;
            UIVertex vertex = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                Vector3 point = toBooth.MultiplyPoint3x4(vertex.position);
                vertex.uv1 = new Vector4((point.x - bounds.xMin) / bounds.width,
                    (point.y - bounds.yMin) / bounds.height, 0f, 0f);
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
