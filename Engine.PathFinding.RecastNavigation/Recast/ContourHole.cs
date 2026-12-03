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

        private Contour contour = null;
        private int minX = -1;
        private int minZ = -1;
        private int leftmost = -1;

        /// <summary>
        /// Contour
        /// </summary>
        public readonly Contour Contour => contour;
        /// <summary>
        /// Min x
        /// </summary>
        public readonly int MinX => minX;
        /// <summary>
        /// Min z
        /// </summary>
        public readonly int MinZ => minZ;
        /// <summary>
        /// Left most
        /// </summary>
        public readonly int Leftmost => leftmost;

        /// <summary>
        /// Sets the hole contour
        /// </summary>
        /// <param name="contour">Hole contour</param>
        public void SetContour(in Contour contour)
        {
            this.contour = contour;
        }
        /// <summary>
        /// Sets the hole bounds
        /// </summary>
        /// <param name="minX">Minimum x-coordinate</param>
        /// <param name="minZ">Minimum z-coordinate</param>
        /// <param name="leftmost">Leftmost position</param>
        public void SetHoleBounds()
        {
            Contour.FindLeftMostVertex(contour, out minX, out minZ, out leftmost);
        }
    }
}
