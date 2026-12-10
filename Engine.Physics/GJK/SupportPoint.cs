using Engine.Mathematics;

namespace Engine.Physics.GJK
{
    /// <summary>
    /// GJK simplex support point
    /// </summary>
    public struct SupportPoint
    {
        /// <summary>
        /// First collider support point
        /// </summary>
        public Vector3 Support1 { get; set; }
        /// <summary>
        /// Simplex point
        /// </summary>
        public Vector3 Point { get; set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public SupportPoint(ICollider coll1, ICollider coll2, in Vector3 searchDir)
        {
            Support1 = coll1.Support(-searchDir);

            // The second support is only needed to compute the Minkowski point
            // It is not stored to keep this struct small (it is copied all over the GJK/EPA loops)
            Point = coll2.Support(searchDir) - Support1;
        }
    }
}
