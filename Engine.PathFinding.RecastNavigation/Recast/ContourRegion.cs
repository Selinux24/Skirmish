using System;
using System.Collections.Generic;

namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Contour region
    /// </summary>
    public struct ContourRegion()
    {
        /// <summary>
        /// Contour outline
        /// </summary>
        public Contour Outline = Contour.Empty;
        /// <summary>
        /// Hole list
        /// </summary>
        public ContourHole[] Holes = [];
        /// <summary>
        /// Number of holes
        /// </summary>
        public int NHoles = 0;

        /// <summary>
        /// Find potential diagonals
        /// </summary>
        /// <param name="corner">Corner</param>
        /// <param name="outline">Contour</param>
        /// <returns>Returns a list of potential diagonals</returns>
        private static PotentialDiagonal[] FindPotentialDiagonals(in ContourVertex corner, in Contour outline)
        {
            var diags = new List<PotentialDiagonal>();

            foreach (var (i, ca, cb, cc) in outline.IterateTriangles())
            {
                if (TriangulationHelper.InCone2D(ca, cb, cc, corner.Coords))
                {
                    int dx = ca.X - corner.X;
                    int dz = ca.Z - corner.Z;
                    diags.Add(new() { Vert = i, Dist = dx * dx + dz * dz });
                }
            }

            // Sort potential diagonals by distance, we want to make the connection as short as possible.
            diags.Sort(PotentialDiagonal.DefaultComparer);

            return [.. diags];
        }

        /// <summary>
        /// Merges the region holes
        /// </summary>
        public void MergeRegionHoles()
        {
            // Sort holes from left to right.
            SortHoles();

            // Merge holes into the outline one by one.
            for (int i = 0; i < NHoles; i++)
            {
                ref var hole = ref Holes[i];

                var (BestVertex, BestIndex) = FindBestVertex(hole, Outline, i);

                if (BestIndex == -1)
                {
                    Game.Logger.WriteWarning(this, $"Failed to find merge points for {Outline} and {hole.Contour}.");
                }
                else
                {
                    Outline.Merge(BestIndex, hole.Contour, BestVertex);
                    hole.Contour.Clear();
                }
            }
        }
        /// <summary>
        /// Sort holes
        /// </summary>
        private readonly void SortHoles()
        {
            for (int i = 0; i < NHoles; i++)
            {
                ref var hole = ref Holes[i];

                Contour.FindLeftMostVertex(hole.Contour, out var minx, out var minz, out var leftmost);
                hole.MinX = minx;
                hole.MinZ = minz;
                hole.Leftmost = leftmost;
            }

            Array.Sort(Holes, ContourHole.Comparer);
        }
        /// <summary>
        /// Find best vertex
        /// </summary>
        /// <param name="hole">Contour hole</param>
        /// <param name="outline">Contour</param>
        /// <param name="i">Index</param>
        /// <returns>Returns the bests vertices and indexes</returns>
        private readonly (int BestVertex, int BestIndex) FindBestVertex(in ContourHole hole, in Contour outline, int i)
        {
            int index = -1;
            int bestVertex = hole.Leftmost;

            for (int iter = 0; iter < hole.Contour.GetVertexCount(); iter++)
            {
                // Find potential diagonals.
                // The 'best' vertex must be in the cone described by 3 cosequtive vertices of the outline.
                // ..o j-1
                //   |
                //   |   * best
                //   |
                // j o-----o j+1
                //         :
                var corner = hole.Contour.GetVertex(bestVertex);
                var diags = FindPotentialDiagonals(corner, outline);

                // Find a diagonal that is not intersecting the outline not the remaining holes.
                int bestIndex = FindBestIndex(i, corner, outline, diags);

                // If found non-intersecting diagonal, stop looking.
                if (bestIndex != -1)
                {
                    index = bestIndex;
                    break;
                }

                // All the potential diagonals for the current vertex were intersecting, try next vertex.
                bestVertex = (bestVertex + 1) % hole.Contour.GetVertexCount();
            }

            return (bestVertex, index);
        }
        /// <summary>
        /// Find best index
        /// </summary>
        /// <param name="i">Index</param>
        /// <param name="corner">Corner</param>
        /// <param name="outline">Contour</param>
        /// <param name="diags">List of potential diagonals</param>
        private readonly int FindBestIndex(int i, in ContourVertex corner, in Contour outline, PotentialDiagonal[] diags)
        {
            int bestIndex = -1;

            for (int j = 0; j < diags.Length; j++)
            {
                var pt = outline.GetVertex(diags[j].Vert);

                bool intersect = outline.IntersectSegCountour(pt, corner, diags[i].Vert);
                for (int k = i; k < NHoles && !intersect; k++)
                {
                    intersect |= Holes[k].Contour.IntersectSegCountour(pt, corner, -1);
                }

                if (!intersect)
                {
                    bestIndex = diags[j].Vert;
                    break;
                }
            }

            return bestIndex;
        }
    }
}
