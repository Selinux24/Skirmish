
namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Polygon mesh indices
    /// </summary>
    public readonly struct PolyMeshIndices(int vertBase, int vertCount, int triBase, int triCount)
    {
        /// <summary>
        /// Vertex base
        /// </summary>
        public readonly int VertBase = vertBase;
        /// <summary>
        /// Vertex count
        /// </summary>
        public readonly int VertCount = vertCount;
        /// <summary>
        /// Triangle base
        /// </summary>
        public readonly int TriBase = triBase;
        /// <summary>
        /// Triangle count
        /// </summary>
        public readonly int TriCount = triCount;
    }
}
