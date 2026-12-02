using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Engine.PathFinding.RecastNavigation.Recast;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Navigation mesh build data
    /// </summary>
    struct BuildData
    {
        /// <summary>
        /// Height field
        /// </summary>
        public Heightfield Heightfield;
        /// <summary>
        /// Contour set
        /// </summary>
        public ContourSet? ContourSet;
        /// <summary>
        /// Polygon mesh
        /// </summary>
        public PolyMesh PolyMesh;
        /// <summary>
        /// Polygon detail mesh
        /// </summary>
        public PolyMeshDetail PolyMeshDetail;

        /// <summary>
        /// Tile origin
        /// </summary>
        public Vector3 Origin;
        /// <summary>
        /// Cell size
        /// </summary>
        public float CellSize;
        /// <summary>
        /// Cell height
        /// </summary>
        public float CellHeight;
        /// <summary>
        /// Tile-Cache layer
        /// </summary>
        public TileCacheLayer TileCacheLayer;
        /// <summary>
        /// Tile-Cache contour set
        /// </summary>
        public TileCacheContourSet TileCacheContourSet;
        /// <summary>
        /// Tile-Cache polygon mesh
        /// </summary>
        public TileCachePolyMesh TileCachePolyMesh;
    }
}
