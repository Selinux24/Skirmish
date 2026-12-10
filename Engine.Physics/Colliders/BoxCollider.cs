using Engine.Mathematics;

namespace Engine.Physics.Colliders
{
    /// <summary>
    /// Box collider
    /// </summary>
    public class BoxCollider : Collider
    {
        /// <summary>
        /// Box half size extents
        /// </summary>
        public Vector3 Extents { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="extents">Bounding box extents</param>
        public BoxCollider(Vector3 extents) : base()
        {
            Extents = extents;

            boundingBox = new BoundingBox(-extents, extents);
            boundingSphere = BoundingSphere.FromBox(boundingBox);
            orientedBoundingBox = new OrientedBoundingBox(boundingBox);
        }

        /// <inheritdoc/>
        public override Vector3 Support(in Vector3 dir)
        {
            var dirToModel = DirToModel(dir, RotationScaleInverse); //find support in model space

            Vector3 result;
            result.X = dirToModel.X > 0 ? Extents.X : -Extents.X;
            result.Y = dirToModel.Y > 0 ? Extents.Y : -Extents.Y;
            result.Z = dirToModel.Z > 0 ? Extents.Z : -Extents.Z;

            return PointToWorld(result, RotationScale, Position); //convert support to world space
        }
    }
}