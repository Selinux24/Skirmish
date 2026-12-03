using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Chunky TriMesh Node
    /// </summary>
    public readonly struct ChunkyTriMeshNode(int index, int count, Rect bounds)
    {
        /// <summary>
        /// Empty chunky tri mesh node
        /// </summary>
        public static readonly ChunkyTriMeshNode Empty = new(-1, 0, Rect.Empty);

        /// <summary>
        /// First index
        /// </summary>
        public readonly int Index = index;
        /// <summary>
        /// Triangle count
        /// </summary>
        public readonly int Count = count;
        /// <summary>
        /// Node Bounds
        /// </summary>
        public readonly Rect Bounds = bounds;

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
