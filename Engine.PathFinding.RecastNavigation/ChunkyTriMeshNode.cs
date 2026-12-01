using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Chunky TriMesh Node
    /// </summary>
    public struct ChunkyTriMeshNode
    {
        /// <summary>
        /// First index
        /// </summary>
        public int Index;
        /// <summary>
        /// Triangle count
        /// </summary>
        public int Count;
        /// <summary>
        /// Node Bounds
        /// </summary>
        public Rect Bounds;

        /// <summary>
        /// Gets the text representation of the instance
        /// </summary>
        /// <returns>Returns the text representation of the instance</returns>
        public override readonly string ToString()
        {
            return $"Index {Index}; Count {Count}; Min {Bounds.TopLeft} Max {Bounds.BottomRight}";
        }
    }
}
