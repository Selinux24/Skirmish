
namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Polygon remapping parameters
    /// </summary>
    readonly struct RemapParams(bool isMinX, bool isMinZ, bool isMaxX, bool isMaxZ)
    {
        /// <summary>
        /// Is min X
        /// </summary>
        public readonly bool IsMinX = isMinX;
        /// <summary>
        /// Is min Z
        /// </summary>
        public readonly bool IsMinZ = isMinZ;
        /// <summary>
        /// Is max X
        /// </summary>
        public readonly bool IsMaxX = isMaxX;
        /// <summary>
        /// Is max Z
        /// </summary>
        public readonly bool IsMaxZ = isMaxZ;
        /// <summary>
        /// Gets whether the intex in on border
        /// </summary>
        public readonly bool IsOnBorder => IsMinX || IsMinZ || IsMaxX || IsMaxZ;

        /// <summary>
        /// Updates the polygon with the portal definition
        /// </summary>
        /// <param name="src">Source index list</param>
        /// <param name="vertexCount">Indexed polygon vertex count</param>
        /// <param name="vremap">Remap list</param>
        /// <param name="tgt">Target index list</param>
        public readonly void Remap(IndexedPolygon src, int vertexCount, int[] vremap, IndexedPolygon tgt)
        {
            for (int k = 0; k < vertexCount; ++k)
            {
                if (src.VertexIsNull(k)) break;

                tgt.SetVertex(k, vremap[src.GetVertex(k)]);
            }

            if (!IsOnBorder) return;

            for (int k = 0; k < vertexCount; ++k)
            {
                if (!src.IsExternalLink(k) || src.GetVertex(k) == 0xffff) continue;

                int dir = src.GetDirection(k);
                if (RemapDirection(dir))
                {
                    tgt.SetAdjacency(k, src.GetAdjacency(k));
                }
            }
        }
        /// <summary>
        /// Remap direction
        /// </summary>
        /// <param name="dir">Direction</param>
        private readonly bool RemapDirection(int dir)
        {
            return dir switch
            {
                0 => IsMinX, // Portal x-
                1 => IsMaxZ, // Portal z+
                2 => IsMaxX, // Portal x+
                3 => IsMinZ, // Portal z-
                _ => false,
            };
        }
    }
}
