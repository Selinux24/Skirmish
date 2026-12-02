
namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Edge with region and area definition of a PolyMesh
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    struct IndexedRegionEdge(int edgeIndexA, int edgeIndexB, int region, int area)
    {
        /// <summary>
        /// Edge index A
        /// </summary>
        public int EdgeIndexA = edgeIndexA;
        /// <summary>
        /// Edge index B
        /// </summary>
        public int EdgeIndexB = edgeIndexB;
        /// <summary>
        /// Region
        /// </summary>
        public readonly int Region = region;
        /// <summary>
        /// Area
        /// </summary>
        public readonly int Area = area;
    }
}
