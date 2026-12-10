using Engine.Mathematics;

namespace Engine.Physics.Colliders
{
    /// <summary>
    /// Sphere collider
    /// </summary>
    public class SphereCollider : Collider
    {
        /// <summary>
        /// Sphere radius
        /// </summary>
        public float Radius { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="radius">Sphere radius</param>
        public SphereCollider(float radius) : base()
        {
            Radius = radius;

            boundingSphere = new BoundingSphere(Vector3.Zero, radius);
            boundingBox = BoundingBox.FromSphere(boundingSphere);
            orientedBoundingBox = new OrientedBoundingBox(boundingBox);
        }

        /// <inheritdoc/>
        public override Vector3 Support(in Vector3 dir)
        {
            var dirToModel = DirToModel(dir, RotationScaleInverse); //find support in model space

            Vector3 result = Vector3.Normalize(dirToModel) * Radius;

            return PointToWorld(result, RotationScale, Position); //convert support to world space
        }
    }
}