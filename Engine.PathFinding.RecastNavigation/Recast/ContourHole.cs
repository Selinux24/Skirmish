using System;

namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Contour hole
    /// </summary>
    public struct ContourHole()
    {
        /// <summary>
        /// Holes comparer
        /// </summary>
        public static readonly Comparison<ContourHole> Comparer = (a, b) =>
        {
            if (a.MinX == b.MinX)
            {
                if (a.MinZ < b.MinZ) return -1;
                if (a.MinZ > b.MinZ) return 1;
            }
            else
            {
                if (a.MinX < b.MinX) return -1;
                if (a.MinX > b.MinX) return 1;
            }
            return 0;
        };

        /// <summary>
        /// Contour
        /// </summary>
        public Contour Contour = Contour.Empty;
        /// <summary>
        /// Min x
        /// </summary>
        public int MinX = -1;
        /// <summary>
        /// Min z
        /// </summary>
        public int MinZ = -1;
        /// <summary>
        /// Left most
        /// </summary>
        public int Leftmost = -1;
    }
}
