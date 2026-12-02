using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Rasterize item
    /// </summary>
    public readonly struct RasterizeItem(Triangle triangle, AreaTypes areaType)
    {
        /// <summary>
        /// Triangle
        /// </summary>
        public readonly Triangle Triangle = triangle;
        /// <summary>
        /// Area type
        /// </summary>
        public readonly AreaTypes AreaType = areaType;

        /// <inheritdoc/>
        public override readonly string ToString()
        {
            return $"{AreaType} => {Triangle}";
        }
    }
}
