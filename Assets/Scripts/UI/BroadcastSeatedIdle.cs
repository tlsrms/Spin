using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(RawImage))]
    [DisallowMultipleComponent]
    public sealed class BroadcastSeatedIdle : BaseMeshEffect
    {
        private enum FrameTrack { Idle, FirstAction, SecondAction }

        [Serializable]
        private struct Joint
        {
            public Vector2 pivot;
            public Vector4 bounds;
            public Vector2 feather;
            public Vector4 edgeFeather;
            public Vector3 frame1;
            public Vector3 frame2;
            public Vector3 frame3;
            public FrameTrack frameTrack;
            [FormerlySerializedAs("lean")] public Vector3 firstPose;
            [FormerlySerializedAs("headset")] public Vector3 secondPose;

            public JointPose GetPose(int idleFrame, int actionFrame, float firstAmount, float secondAmount)
            {
                int frame = frameTrack == FrameTrack.Idle ? idleFrame : actionFrame;
                float strength = frameTrack == FrameTrack.FirstAction ? firstAmount
                    : frameTrack == FrameTrack.SecondAction ? secondAmount : 1f;
                Vector3 offset = frame == 1 ? frame1 : frame == 2 ? frame2 : frame == 3 ? frame3 : Vector3.zero;
                Vector3 key = offset * strength + firstPose * firstAmount + secondPose * secondAmount;
                float radians = key.z * Mathf.Deg2Rad;
                Vector4 edges = edgeFeather == Vector4.zero
                    ? new Vector4(feather.x, feather.y, feather.x, feather.y) : edgeFeather;
                return new JointPose(pivot, bounds, edges, new Vector2(key.x, key.y),
                    Mathf.Sin(radians), Mathf.Cos(radians));
            }
        }

        private readonly struct JointPose
        {
            private readonly Vector2 pivot, shift;
            private readonly Vector4 bounds, feather;
            private readonly float sin, cos;

            public JointPose(Vector2 pivot, Vector4 bounds, Vector4 feather, Vector2 shift, float sin, float cos)
            {
                this.pivot = pivot;
                this.bounds = bounds;
                this.feather = feather;
                this.shift = shift;
                this.sin = sin;
                this.cos = cos;
            }

            public Vector2 Apply(Vector2 rest, Vector2 current)
            {
                if (rest.x <= bounds.x || rest.y <= bounds.y || rest.x >= bounds.z || rest.y >= bounds.w)
                    return current;

                float edgeX = Mathf.Min((rest.x - bounds.x) / feather.x, (bounds.z - rest.x) / feather.z);
                float edgeY = Mathf.Min((rest.y - bounds.y) / feather.y, (bounds.w - rest.y) / feather.w);
                float weight = Mathf.SmoothStep(0f, 1f, edgeX) * Mathf.SmoothStep(0f, 1f, edgeY);
                Vector2 fromPivot = current - pivot;
                var rotated = new Vector2(cos * fromPivot.x - sin * fromPivot.y,
                    sin * fromPivot.x + cos * fromPivot.y);
                return Vector2.LerpUnclamped(current, pivot + rotated + shift, weight);
            }
        }

        private const int FrameCount = 4;

        [SerializeField, Min(.08f)] private float secondsPerFrame = .28f;
        [SerializeField] private bool externallyDriven;
        [FormerlySerializedAs("leanExpression")]
        [SerializeField] private Texture firstExpression;
        [FormerlySerializedAs("headsetExpression")]
        [SerializeField] private Texture secondExpression;
        [SerializeField, Range(1, 3)] private int expressionStartFrame = 2;
        // Texture pixels measured from the top left. Apply the distal joints before their parents.
        [SerializeField] private Joint[] joints = Array.Empty<Joint>();

        private JointPose[] poses = Array.Empty<JointPose>();
        private int frame, actionFrame;
        private float firstAmount, secondAmount;
        private RawImage posedImage;
        private Texture restArt;

        protected override void OnEnable()
        {
            frame = actionFrame = 0;
            firstAmount = secondAmount = 0f;
            if (firstExpression != null || secondExpression != null)
            {
                posedImage = (RawImage)graphic;
                restArt = posedImage.texture;
            }
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            if (posedImage != null) posedImage.texture = restArt;
            posedImage = null;
            base.OnDisable();
        }

        private void Update()
        {
            if (!Application.isPlaying || externallyDriven) return;
            int next = (int)(Time.unscaledTimeAsDouble / secondsPerFrame % FrameCount);
            ApplyPose(next, 0f, 0f);
        }

        internal void ApplyPose(int nextFrame, float firstPose, float secondPose, int nextActionFrame = 0)
        {
            if (frame == nextFrame && actionFrame == nextActionFrame
                && firstAmount == firstPose && secondAmount == secondPose) return;
            frame = nextFrame;
            actionFrame = nextActionFrame;
            firstAmount = firstPose;
            secondAmount = secondPose;
            if (posedImage != null)
            {
                float expressionThreshold = expressionStartFrame / 3f;
                Texture texture = restArt;
                if (secondAmount >= expressionThreshold && secondExpression != null)
                    texture = secondExpression;
                else if (firstAmount >= expressionThreshold && firstExpression != null)
                    texture = firstExpression;
                posedImage.texture = texture;
            }
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || (frame == 0 && firstAmount == 0f && secondAmount == 0f)
                || joints.Length == 0 || mesh.currentVertCount != 4) return;
            if (!(graphic is RawImage image) || image.texture == null) return;
            if (poses.Length != joints.Length) poses = new JointPose[joints.Length];
            for (int i = 0; i < joints.Length; i++) poses[i] = joints[i].GetPose(frame, actionFrame, firstAmount, secondAmount);

            UIVertex bottomLeft = default, topRight = default;
            mesh.PopulateUIVertex(ref bottomLeft, 0);
            mesh.PopulateUIVertex(ref topRight, 2);
            mesh.Clear();

            var size = new Vector2(
                Mathf.Abs(image.uvRect.width) * image.texture.width,
                Mathf.Abs(image.uvRect.height) * image.texture.height);
            int columns = Mathf.Clamp(Mathf.CeilToInt(size.x / 7f), 2, 64);
            int rows = Mathf.Clamp(Mathf.CeilToInt(size.y / 7f), 2, 80);
            int stride = columns + 1;
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                var point = new Vector2(x / (float)columns, y / (float)rows);
                var rest = new Vector2(point.x * size.x, (1f - point.y) * size.y);
                Vector2 position = rest;
                foreach (JointPose pose in poses)
                    position = pose.Apply(rest, position);

                UIVertex vertex = bottomLeft;
                vertex.position = new Vector3(
                    Mathf.LerpUnclamped(bottomLeft.position.x, topRight.position.x, position.x / size.x),
                    Mathf.LerpUnclamped(topRight.position.y, bottomLeft.position.y, position.y / size.y),
                    bottomLeft.position.z);
                vertex.uv0.x = Mathf.Lerp(bottomLeft.uv0.x, topRight.uv0.x, point.x);
                vertex.uv0.y = Mathf.Lerp(bottomLeft.uv0.y, topRight.uv0.y, point.y);
                mesh.AddVert(vertex);

                if (x == 0 || y == 0) continue;
                int corner = y * stride + x;
                mesh.AddTriangle(corner - stride - 1, corner - 1, corner);
                mesh.AddTriangle(corner, corner - stride, corner - stride - 1);
            }
        }
    }
}
