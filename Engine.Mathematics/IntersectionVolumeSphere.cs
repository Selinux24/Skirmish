
namespace Engine.Mathematics
{
    /// <summary>
    /// Sphere intersection volume
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="sphere">Sphere</param>
    public struct IntersectionVolumeSphere(BoundingSphere sphere) : ICullingVolume
    {
        /// <summary>
        /// Bounding sphere
        /// </summary>
        public BoundingSphere Sphere = sphere;
        /// <inheritdoc/>
        public Vector3 Position { get; } = sphere.Center;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="center">Center position</param>
        /// <param name="radius">Sphere radius</param>
        public IntersectionVolumeSphere(Vector3 center, float radius) : this(new BoundingSphere(center, radius))
        {

        }

        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingSphere sphere)
        {
            return Collision.SphereContainsSphere(in Sphere, in sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingSphere sphere)
        {
            return Contains(in sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingBox bbox)
        {
            return Collision.SphereContainsBox(in Sphere, in bbox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingBox bbox)
        {
            return Contains(in bbox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingFrustum frustum)
        {
            return Collision.SphereContainsFrustum(in Sphere, in frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingFrustum frustum)
        {
            return Contains(in frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(Triangle[] mesh)
        {
            return Collision.SphereContainsMesh(in Sphere, mesh);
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
        public static implicit operator IntersectionVolumeSphere(BoundingSphere value)
        {
            return new IntersectionVolumeSphere(value);
        }
    }
}
