using Engine.Mathematics;
using System;

namespace Engine.Vision
{
    /// <summary>
    /// Vision area definition: distance, direction and angle of detection
    /// </summary>
    public class VisionArea
    {
        /// <summary>
        /// Vision origin
        /// </summary>
        public Vector3 Origin { get; set; }
        /// <summary>
        /// Vision direction
        /// </summary>
        public Vector3 Direction { get; set; } = Vector3.ForwardLH;
        /// <summary>
        /// Maximum detection distance
        /// </summary>
        public float Distance { get; set; }
        /// <summary>
        /// Minimum detection distance
        /// </summary>
        public float NearDistance { get; set; }
        /// <summary>
        /// Half detection angle in radians
        /// </summary>
        public float Angle { get; set; }
        /// <summary>
        /// Half vertical detection angle in radians. Zero means unlimited
        /// </summary>
        public float VerticalAngle { get; set; }
        /// <summary>
        /// Layers detected by this area, as a bit mask defined by each scene
        /// </summary>
        public int DetectionLayers { get; set; }
        /// <summary>
        /// Layers that block the line of sight, as a bit mask defined by each scene
        /// </summary>
        public int OcclusionLayers { get; set; }

        /// <summary>
        /// Initializes the area from a transform
        /// </summary>
        public void Sync(ITransform transform)
        {
            Origin = transform.Position;
            Direction = Vector3.Normalize(transform.Forward);
        }

        /// <summary>
        /// Tests whether a point is inside the area
        /// </summary>
        public bool Contains(Vector3 point)
        {
            Vector3 delta = point - Origin;
            float distance = delta.Length();
            if (distance > Distance || distance < NearDistance)
            {
                return false;
            }
            if (distance > 0f)
            {
                float cos = Vector3.Dot(delta, Vector3.Normalize(Direction)) / distance;
                if (MathF.Acos(Math.Clamp(cos, -1f, 1f)) > Angle)
                {
                    return false;
                }
            }
            if (VerticalAngle > 0f && !ContainsVertical(delta, distance))
            {
                return false;
            }
            return true;
        }
        /// <summary>
        /// Tests whether a bounding sphere is inside the area
        /// </summary>
        public bool Contains(BoundingSphere sphere)
        {
            Vector3 delta = sphere.Center - Origin;
            float distance = delta.Length();
            if (distance - sphere.Radius > Distance || distance + sphere.Radius < NearDistance)
            {
                return false;
            }
            if (distance > sphere.Radius)
            {
                float cos = Vector3.Dot(delta, Vector3.Normalize(Direction)) / distance;
                float angle = MathF.Acos(Math.Clamp(cos, -1f, 1f));
                float angularMargin = MathF.Asin(Math.Clamp(sphere.Radius / distance, 0f, 1f));
                if (angle - angularMargin > Angle)
                {
                    return false;
                }
            }
            return true;
        }
        private bool ContainsVertical(Vector3 delta, float distance)
        {
            float directionElevation = MathF.Asin(Math.Clamp(Direction.Y / Math.Max(Direction.Length(), float.Epsilon), -1f, 1f));
            float pointElevation = MathF.Asin(Math.Clamp(delta.Y / Math.Max(distance, float.Epsilon), -1f, 1f));
            return MathF.Abs(pointElevation - directionElevation) <= VerticalAngle;
        }
    }
}