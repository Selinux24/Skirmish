using Engine.Mathematics;
using System;

namespace Engine.Physics
{
    /// <summary>
    /// Collider
    /// </summary>
    public abstract class Collider : ICollider
    {
        private static readonly BoundingSphere EmptyBoundingSphere = new();
        private static readonly BoundingBox EmptyBoundingBox = new();
        private static readonly OrientedBoundingBox EmptyOrientedBoundingBox = new();

        /// <summary>
        /// Untransformed bounding box
        /// </summary>
        protected BoundingBox boundingBox;
        /// <summary>
        /// Untransformed bounding sphere
        /// </summary>
        protected BoundingSphere boundingSphere;
        /// <summary>
        /// Untransformed oriented bounding box
        /// </summary>
        protected OrientedBoundingBox orientedBoundingBox;
        /// <inheritdoc/>
        public virtual Vector3 CenterOfMass => Vector3.Zero;

        /// <summary>
        /// Cached rotation matrix from the attached rigid body
        /// </summary>
        private Matrix4x4 cachedRotationScale = Matrix4x4.Identity;
        /// <summary>
        /// Cached transpose of the rotation matrix (inverse of a pure rotation)
        /// </summary>
        private Matrix4x4 cachedRotationScaleInverse = Matrix4x4.Identity;
        /// <summary>
        /// Rigid body rotation that generated the cache
        /// </summary>
        private Quaternion cachedRotation = Quaternion.Identity;

        /// <summary>
        /// Refreshes the rotation matrix cache when the rigid body rotation has changed
        /// </summary>
        private void RefreshRotationCache()
        {
            var rotation = RigidBody.Rotation;
            if (cachedRotation == rotation)
            {
                return;
            }

            cachedRotation = rotation;
            cachedRotationScale = Matrix4x4.RotationQuaternion(rotation);
            cachedRotationScaleInverse = Matrix4x4.Transpose(cachedRotationScale);
        }

        /// <inheritdoc/>
        public Vector3 Position
        {
            get
            {
                if (!HasTransform)
                {
                    return Vector3.Zero;
                }

                return RigidBody.Position;
            }
        }
        /// <inheritdoc/>
        public Matrix4x4 RotationScale
        {
            get
            {
                if (RigidBody == null)
                {
                    return Matrix4x4.Identity;
                }

                // An identity transform implies an identity rotation, so using the rotation
                // directly is equivalent to the previous HasTransform check
                RefreshRotationCache();
                return cachedRotationScale;
            }
        }
        /// <inheritdoc/>
        public Matrix4x4 RotationScaleInverse
        {
            get
            {
                if (RigidBody == null)
                {
                    return Matrix4x4.Identity;
                }

                // RotationScale is a pure rotation matrix (orthonormal), so its inverse is its transpose
                RefreshRotationCache();
                return cachedRotationScaleInverse;
            }
        }
        /// <inheritdoc/>
        public bool HasTransform
        {
            get
            {
                return !(RigidBody?.Transform ?? Matrix4x4.Identity).IsIdentity;
            }
        }

        /// <inheritdoc/>
        public IRigidBody RigidBody { get; private set; }
        /// <inheritdoc/>
        public BoundingBox BoundingBox
        {
            get
            {
                if (boundingBox == EmptyBoundingBox)
                {
                    return boundingBox;
                }

                if (!HasTransform)
                {
                    return boundingBox;
                }

                return BoundingBox.Transform(boundingBox, RigidBody.Transform);
            }
        }
        /// <inheritdoc/>
        public BoundingSphere BoundingSphere
        {
            get
            {
                if (boundingSphere == EmptyBoundingSphere)
                {
                    return boundingSphere;
                }

                if (!HasTransform)
                {
                    return boundingSphere;
                }

                return BoundingSphere.Transform(boundingSphere, RigidBody.Transform);
            }
        }
        /// <inheritdoc/>
        public OrientedBoundingBox OrientedBoundingBox
        {
            get
            {
                if (orientedBoundingBox == EmptyOrientedBoundingBox)
                {
                    return orientedBoundingBox;
                }

                if (!HasTransform)
                {
                    return orientedBoundingBox;
                }

                return OrientedBoundingBox.Transform(orientedBoundingBox, RigidBody.Transform);
            }
        }

        /// <summary>
        /// Constructor
        /// </summary>
        protected Collider()
        {

        }

        /// <summary>
        /// Transforms a direction from world space to model space, skipping the transform when the matrix is identity
        /// </summary>
        /// <param name="dir">Direction to transform</param>
        /// <param name="rotationScaleInverse">Inverse rotation matrix</param>
        /// <remarks>TransformNormal(v, identity) returns v exactly, so skipping it is bit-equivalent</remarks>
        protected static Vector3 DirToModel(Vector3 dir, in Matrix4x4 rotationScaleInverse)
        {
            return rotationScaleInverse.IsIdentity ? dir : Vector3.TransformNormal(dir, rotationScaleInverse);
        }
        /// <summary>
        /// Transforms a point from model space to world space, skipping the transform when the matrix is identity
        /// </summary>
        /// <param name="point">Point to transform</param>
        /// <param name="rotationScale">Rotation matrix</param>
        /// <param name="position">World position of the collider</param>
        /// <remarks>TransformNormal(v, identity) returns v exactly, so skipping it is bit-equivalent</remarks>
        protected static Vector3 PointToWorld(Vector3 point, in Matrix4x4 rotationScale, Vector3 position)
        {
            return rotationScale.IsIdentity ? point + position : Vector3.TransformNormal(point, rotationScale) + position;
        }

        /// <inheritdoc/>
        public void Attach(IRigidBody body)
        {
            RigidBody = body ?? throw new ArgumentNullException(nameof(body), $"{nameof(Collider)} must have a rigid body.");

            if (!RigidBody.HasFiniteMass())
            {
                return;
            }

            Vector3 halfSize = boundingBox.Extents;
            Vector3 squares = halfSize * halfSize;

            RigidBody.SetIntertiaCoefficients(
                0.3333f * (squares.Y + squares.Z),
                0.3333f * (squares.X + squares.Z),
                0.3333f * (squares.X + squares.Y));
        }
        /// <inheritdoc/>
        public abstract Vector3 Support(in Vector3 dir);
    }
}
