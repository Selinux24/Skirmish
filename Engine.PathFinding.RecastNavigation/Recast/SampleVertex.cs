
namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Sample vertex
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    struct SampleVertex(int x, int y, int z, bool added)
    {
        /// <summary>
        /// X position index
        /// </summary>
        public readonly int X = x;
        /// <summary>
        /// Y position index
        /// </summary>
        public readonly int Y = y;
        /// <summary>
        /// Z position index
        /// </summary>
        public readonly int Z = z;
        /// <summary>
        /// Sample added
        /// </summary>
        public bool Added { get; set; } = added;

        /// <inheritdoc/>
        public readonly override string ToString()
        {
            return $"X: {X}; Y: {Y}; Z: {Z}; Added: {Added};";
        }
    }
}
