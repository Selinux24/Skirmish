using Engine.Mathematics;
using System.Collections.Generic;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Rasterizer debug triangle data
    /// </summary>
    public class RasterizerTriangleData
    {
        /// <summary>
        /// Base triangle
        /// </summary>
        public Triangle Triangle { get; set; }
        /// <summary>
        /// Rasterized division data
        /// </summary>
        public List<RasterizerDivisionData> Divisions { get; set; } = [];

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"{Triangle} => {Divisions.Count} divisions.";
        }
    }
}
