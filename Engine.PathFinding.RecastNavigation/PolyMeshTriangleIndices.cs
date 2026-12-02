using System;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Polygon mesh triangle indexes
    /// </summary>
    [Serializable]
    public readonly struct PolyMeshTriangleIndices(int point1, int point2, int point3, int flags)
    {
        /// <summary>
        /// Point 1 index
        /// </summary>
        public readonly int Point1 = point1;
        /// <summary>
        /// Point 2 index
        /// </summary>
        public readonly int Point2 = point2;
        /// <summary>
        /// Point 3 index
        /// </summary>
        public readonly int Point3 = point3;
        /// <summary>
        /// By edge flags
        /// </summary>
        public readonly int Flags = flags;
        /// <summary>
        /// Gets the triangle point index by index 
        /// </summary>
        /// <param name="index">Index</param>
        /// <returns>Returns the triangle point index value</returns>
        public readonly int this[int index]
        {
            get
            {
                return index switch
                {
                    0 => Point1,
                    1 => Point2,
                    2 => Point3,
                    _ => throw new ArgumentOutOfRangeException(nameof(index), "Bad triangle index"),
                };
            }
        }

        /// <summary>
        /// Get flags for edge in detail triangle.
        /// </summary>
        /// <param name="edgeIndex">The index of the first vertex of the edge. For instance, if 0, returns flags for edge AB.</param>
        /// <returns></returns>
        public readonly DetailTriEdgeFlagTypes GetDetailTriEdgeFlags(int edgeIndex)
        {
            return (DetailTriEdgeFlagTypes)(Flags >> edgeIndex * 2 & 0x3);
        }
    }
}
