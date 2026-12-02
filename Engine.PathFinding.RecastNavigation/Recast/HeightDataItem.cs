
namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Height data item
    /// </summary>
    readonly struct HeightDataItem()
    {
        /// <summary>
        /// X position index
        /// </summary>
        public readonly int X = 0;
        /// <summary>
        /// Y position index
        /// </summary>
        public readonly int Y = 0;
        /// <summary>
        /// Index value
        /// </summary>
        public readonly int I = -1;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="x">X position index</param>
        /// <param name="y">Y position index</param>
        /// <param name="i">Index value</param>
        public HeightDataItem(int x, int y, int i) : this()
        {
            X = x;
            Y = y;
            I = i;
        }

        /// <inheritdoc/>
        public override readonly string ToString()
        {
            return $"X: {X}; Y: {Y}; Index: {I};";
        }
    }
}
