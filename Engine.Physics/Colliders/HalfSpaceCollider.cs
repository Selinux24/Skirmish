using Engine.Mathematics;

namespace Engine.Physics.Colliders
{
    /// <summary>
    /// Half-space collider
    /// </summary>
    /// <remarks>
    /// A plane dividing two spaces
    /// </remarks>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="plane">Plane</param>
    public class HalfSpaceCollider(Plane plane) : Collider()
    {
        /// <summary>
        /// Gets the plane
        /// </summary>
        public Plane Plane { get; private set; } = plane;
        /// <summary>
        /// Gets the plane normal
        /// </summary>
        public Vector3 Normal { get { return Plane.Normal; } }
        /// <summary>
        /// Gets the plane distance
        /// </summary>
        public float D { get { return Plane.D; } }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="normal">Plate normal</param>
        /// <param name="distance">Plane distance</param>
        public HalfSpaceCollider(Vector3 normal, float distance) : this(new Plane(normal, distance))
        {

        }

        /// <summary>
        /// Gets the plane
        /// </summary>
        /// <param name="transform">Use rigid body transform matrix</param>
        public Plane GetPlane(bool transform = false)
        {
            if (!transform || !HasTransform)
            {
                return Plane;
            }

            return Plane.Transform(Plane, RigidBody.Transform);
        }

        /// <inheritdoc/>
        public override Vector3 Support(in Vector3 dir)
        {
            var dirToModel = DirToModel(dir, RotationScaleInverse); //find support in model space

            Vector3 result = Vector3.Cross(Vector3.Normalize(dirToModel), Normal);

            return PointToWorld(result, RotationScale, Position); //convert support to world space
        }
    }
}