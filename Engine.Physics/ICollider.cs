using Engine.Mathematics;

namespace Engine.Physics
{
    /// <summary>
    /// Collider interface
    /// </summary>
    /// <remarks>
    /// Some properties were packed here for GJK-EPA collision detection
    /// </remarks>
    public interface ICollider
    {
        /// <summary>
        /// Rigid body
        /// </summary>
        IRigidBody RigidBody { get; }

        /// <summary>
        /// Origin in world space
        /// </summary>
        Vector3 Position { get; }
        /// <summary>
        /// Rotation/scale component of model matrix
        /// </summary>
        Matrix4x4 RotationScale { get; }
        /// <summary>
        /// Inverse rotation/scale component of model matrix
        /// </summary>
        Matrix4x4 RotationScaleInverse { get; }
        /// <summary>
        /// Gets whether the collider has transform or not
        /// </summary>
        bool HasTransform { get; }

        /// <summary>
        /// Center of mass of the collider geometry, in collider local space
        /// </summary>
        /// <remarks>
        /// Offset from the authored geometry origin to the volume center of mass. Physics bodies rotate
        /// around their position, which tracks this center of mass, so renderers must compensate the
        /// offset to keep the visual mesh aligned with the physical solid
        /// </remarks>
        Vector3 CenterOfMass { get; }

        /// <summary>
        /// Bounding sphere
        /// </summary>
        BoundingSphere BoundingSphere { get; }
        /// <summary>
        /// Axis aligned bounding box
        /// </summary>
        BoundingBox BoundingBox { get; }
        /// <summary>
        /// Oriented bounding box
        /// </summary>
        OrientedBoundingBox OrientedBoundingBox { get; }

        /// <summary>
        /// Attaches a body to the collider
        /// </summary>
        /// <param name="body">Rigid body</param>
        void Attach(IRigidBody body);

        /// <summary>
        /// Gets the support vector of the specified direction
        /// </summary>
        /// <param name="dir">Direction</param>
        Vector3 Support(in Vector3 dir);
    }
}