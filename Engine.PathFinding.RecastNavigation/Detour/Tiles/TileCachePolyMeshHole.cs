using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation.Detour.Tiles
{
    /// <summary>
    /// Hole description
    /// </summary>
    /// <param name="triVerts"></param>
    /// <param name="triHole"></param>
    /// <param name="vHole"></param>
    /// <param name="hArea"></param>
    struct TileCachePolyMeshHole(Vector3I[] triVerts, int[] triHole, int[] vHole, int[] hArea)
    {
        public Vector3I[] TriVerts = triVerts;
        public int[] TriHole = triHole;
        public int[] VHole = vHole;
        public int[] HArea = hArea;
    }
}
