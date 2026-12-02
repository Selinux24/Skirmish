using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Rasterizer debug division data
    /// </summary>
    public class RasterizerDivisionData
    {
        /// <summary>
        /// X coordinate
        /// </summary>
        public int X { get; set; }
        /// <summary>
        /// Z coordinate
        /// </summary>
        public int Z { get; set; }
        /// <summary>
        /// Source polygon to subdivide
        /// </summary>
        public Vector3[] SourcePoly { get; set; } = [];
        /// <summary>
        /// Results of the subdivision
        /// </summary>
        public Vector3[][] DividedPolys { get; set; } = [];

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"({X},{Z}) => {SourcePoly.Join(",")}";
        }
    }
}
