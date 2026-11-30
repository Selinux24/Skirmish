
namespace Engine.Mathematics
{
    /// <summary>
    /// Frustum intersection volume
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="frustum">Camera view frustum</param>
    public struct IntersectionVolumeFrustum(BoundingFrustum frustum) : ICullingVolume
    {
        /// <summary>
        /// Internal volume
        /// </summary>
        public BoundingFrustum Frustum = frustum;
        /// <inheritdoc/>
        public Vector3 Position { get; private set; } = frustum.GetCameraParams().Position;
        /// <summary>
        /// Radius
        /// </summary>
        public float Radius { get; private set; } = frustum.GetCameraParams().ZFar;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="viewProj">Camera view * projection matrix</param>
        public IntersectionVolumeFrustum(Matrix4x4 viewProj) : this(new BoundingFrustum(viewProj))
        {

        }

        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingSphere sphere)
        {
            return Collision.FrustumContainsSphere(in Frustum, in sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingSphere sphere)
        {
            return Contains(in sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingBox bbox)
        {
            return Collision.FrustumContainsBox(in Frustum, in bbox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingBox bbox)
        {
            return Contains(in bbox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingFrustum frustum)
        {
            return Collision.FrustumContainsFrustum(in Frustum, in frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingFrustum frustum)
        {
            return Contains(in frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(Triangle[] mesh)
        {
            return Collision.FrustumContainsMesh(in Frustum, mesh);
        }

        /// <inheritdoc/>
        public readonly ContainmentType Contains(in IntersectionVolumeSphere sphere)
        {
            return Contains(in sphere.Sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(IntersectionVolumeSphere sphere)
        {
            return Contains(in sphere.Sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in IntersectionVolumeAxisAlignedBox bbox)
        {
            return Contains(in bbox.BBox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(IntersectionVolumeAxisAlignedBox bbox)
        {
            return Contains(in bbox.BBox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in IntersectionVolumeFrustum frustum)
        {
            return Contains(in frustum.Frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(IntersectionVolumeFrustum frustum)
        {
            return Contains(in frustum.Frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in IntersectionVolumeMesh mesh)
        {
            return Contains(mesh.Mesh);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(IntersectionVolumeMesh mesh)
        {
            return Contains(mesh.Mesh);
        }

        /// <inheritdoc/>
        public static implicit operator IntersectionVolumeFrustum(BoundingFrustum value)
        {
            return new IntersectionVolumeFrustum(value);
        }
    }
}
