
namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Rasterize data
    /// </summary>
    /// <param name="x">X coordinate</param>
    /// <param name="y">Y coordinate</param>
    /// <param name="smin">Span minimum</param>
    /// <param name="smax">Span maximum</param>
    /// <param name="area">Area</param>
    /// <param name="flagMergeThr">Flag merge threshold</param>
    public readonly struct RasterizeData(int x, int y, int smin, int smax, AreaTypes area, int flagMergeThr)
    {
        /// <summary>
        /// X coordinate
        /// </summary>
        public readonly int X = x;
        /// <summary>
        /// Y coordinate
        /// </summary>
        public readonly int Y = y;
        /// <summary>
        /// Span minimum
        /// </summary>
        public readonly int SMin = smin;
        /// <summary>
        /// Span maximum
        /// </summary>
        public readonly int SMax = smax;
        /// <summary>
        /// Area
        /// </summary>
        public readonly AreaTypes Area = area;
        /// <summary>
        /// Flag merge threshold
        /// </summary>
        public readonly int FlagMergeThr = flagMergeThr;

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"<X: {X}, Y: {Y}, SMin: {SMin}, SMax: {SMax}, Area: {Area}, FlagMergeThr: {FlagMergeThr}>";
        }
    }
}
