
namespace Engine.Mathematics
{
    /// <summary>
    /// Bounding box intersection volume
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="bbox">Axis aligned bounding box</param>
    public struct IntersectionVolumeAxisAlignedBox(BoundingBox bbox) : ICullingVolume
    {
        /// <summary>
        /// Bounding box
        /// </summary>
        public BoundingBox BBox = bbox;

        /// <inheritdoc/>
        public Vector3 Position { get; private set; } = bbox.Center;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="min">Minimum point</param>
        /// <param name="max">Maximum point</param>
        public IntersectionVolumeAxisAlignedBox(Vector3 min, Vector3 max) : this(new BoundingBox(min, max))
        {

        }

        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingSphere sphere)
        {
            return Collision.BoxContainsSphere(in BBox, in sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingSphere sphere)
        {
            return Contains(in sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingBox bbox)
        {
            return Collision.BoxContainsBox(in BBox, in bbox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingBox bbox)
        {
            return Contains(in bbox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingFrustum frustum)
        {
            return Collision.BoxContainsFrustum(in BBox, in frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingFrustum frustum)
        {
            return Contains(in frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(Triangle[] mesh)
        {
            return Collision.BoxContainsMesh(in BBox, mesh);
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
        public static implicit operator IntersectionVolumeAxisAlignedBox(BoundingBox value)
        {
            return new IntersectionVolumeAxisAlignedBox(value);
        }
    }
}
