using System;

namespace Engine.Mathematics
{
    /// <summary>
    /// Mesh intersection volume
    /// </summary>
    public struct IntersectionVolumeMesh : ICullingVolume
    {
        /// <summary>
        /// Triangle list
        /// </summary>
        public readonly Triangle[] Mesh;
        /// <inheritdoc/>
        public Vector3 Position { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="mesh">Mesh</param>
        public IntersectionVolumeMesh(Triangle[] mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            if (mesh.Length == 0)
            {
                throw new ArgumentException("Must specify at least one triangle in the mesh.", nameof(mesh));
            }

            Mesh = mesh;

            Vector3 center = Vector3.Zero;
            for (int i = 0; i < Mesh.Length; i++)
            {
                center += Mesh[i].GetCenter();
            }

            Position = center / Mesh.Length;
        }

        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingBox bbox)
        {
            return Collision.MeshContainsBox(Mesh, in bbox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingBox bbox)
        {
            return Contains(in bbox);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingSphere sphere)
        {
            return Collision.MeshContainsSphere(Mesh, in sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingSphere sphere)
        {
            return Contains(in sphere);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(in BoundingFrustum frustum)
        {
            return Collision.MeshContainsFrustum(Mesh, in frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(BoundingFrustum frustum)
        {
            return Contains(in frustum);
        }
        /// <inheritdoc/>
        public readonly ContainmentType Contains(Triangle[] mesh)
        {
            return Collision.MeshContainsMesh(Mesh, mesh);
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
    }
}
