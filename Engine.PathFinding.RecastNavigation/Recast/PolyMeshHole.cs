using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Triangulation hole
    /// </summary>
    /// <param name="triVerts">Triangle vertex indices</param>
    /// <param name="triHole">Triangle hole indices</param>
    /// <param name="vHole">Hole indices</param>
    /// <param name="hArea">Hole areas</param>
    /// <param name="hReg">Hole regions</param>
    readonly struct PolyMeshHole(Vector3I[] triVerts, int[] triHole, int[] vHole, int[] hArea, int[] hReg)
    {
        /// <summary>
        /// Triangle vertex indices
        /// </summary>
        public readonly Vector3I[] TriVerts = triVerts;
        /// <summary>
        /// Triangle hole indices
        /// </summary>
        public readonly int[] TriHole = triHole;
        /// <summary>
        /// Hole indices
        /// </summary>
        public readonly int[] VHole = vHole;
        /// <summary>
        /// Hole areas
        /// </summary>
        public readonly int[] HArea = hArea;
        /// <summary>
        /// Hole regions
        /// </summary>
        public readonly int[] HReg = hReg;
    }
}
