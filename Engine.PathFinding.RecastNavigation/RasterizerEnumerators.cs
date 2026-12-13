using Engine.Mathematics;
using System;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Allocation free enumerator over the rasterized spans of a single triangle
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="item">Rasterize item</param>
    /// <param name="settings">Rasterizer settings</param>
    struct RasterizeTriangleEnumerator(RasterizeItem item, RasterizerSettings settings)
    {
        private readonly RasterizeItem item = item;
        private readonly RasterizerSettings settings = settings;
        private SubdividePolyEnumerator polyEnumerator = default;
        private bool started = false;
        private RasterizeData current = default;

        /// <summary>
        /// Gets the current rasterize data
        /// </summary>
        public readonly RasterizeData Current => current;

        /// <summary>
        /// Advances to the next rasterized span
        /// </summary>
        /// <returns>Returns true while there are spans to rasterize</returns>
        public bool MoveNext()
        {
            if (!started)
            {
                started = true;

                var bounds = settings.Bounds;
                var polyBounds = item.Triangle.GetBounds();
                if (bounds.Contains(polyBounds) == ContainmentType.Disjoint)
                {
                    return false;
                }

                // Calculate the footprint of the triangle on the grid's z-axis
                var (found, z0, z1) = Rasterizer.FindFootPrint(polyBounds.Minimum.Z, polyBounds.Maximum.Z, bounds, settings.InverseCellSize, Axis.Z, settings.Height);
                if (!found)
                {
                    return false;
                }

                Rasterizer.AddDebugData(new RasterizerTriangleData { Triangle = item.Triangle });

                // Clip the triangle into all grid cells it touches.
                var poly = item.Triangle.GetVertices();
                polyEnumerator = new SubdividePolyEnumerator(z0, z1, poly, settings, new float[poly.Length + 2]);
            }

            float ich = settings.InverseCellHeight;
            int flagMergeThr = settings.WalkableClimb;
            float by = settings.Bounds.Height;
            int maxHeight = RasterizerSettings.MaxHeight;

            while (polyEnumerator.MoveNext())
            {
                var p = polyEnumerator.CurrentPoly;

                // Calculate min and max of the span.
                var (minY, maxY) = Rasterizer.CalculateSpanMinMax(p, Axis.Y);
                minY -= settings.Bounds.Minimum.Y;
                maxY -= settings.Bounds.Minimum.Y;

                // Clamp the span to the heightfield bbox.
                var (inside, nminY, nmaxY) = Rasterizer.SpanInsideBBox(minY, maxY, by);
                if (!inside)
                {
                    // Skip the span if it is outside the heightfield bbox
                    continue;
                }

                // Snap the span to the heightfield height grid.
                int ismin = Math.Clamp((int)MathF.Floor(nminY * ich), 0, maxHeight);
                int rawIsmax = (int)MathF.Ceiling(nmaxY * ich);
                if (ismin >= maxHeight)
                {
                    // Span entirely above the heightfield; skip it.
                    continue;
                }
                int ismax = Math.Clamp(rawIsmax, ismin + 1, maxHeight);

                current = new RasterizeData(polyEnumerator.CurrentX, polyEnumerator.CurrentZ, ismin, ismax, item.AreaType, flagMergeThr);

                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Allocation free enumerator over the rows and spans of a polygon
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="z0">Z index from</param>
    /// <param name="z1">Z index to</param>
    /// <param name="poly">Polygon vertices</param>
    /// <param name="settings">Rasterizer settings</param>
    /// <param name="deltaBuffer">Reusable axis delta buffer</param>
    struct SubdividePolyEnumerator(int z0, int z1, Vector3[] poly, RasterizerSettings settings, float[] deltaBuffer)
    {
        private readonly RasterizerSettings settings = settings;
        private readonly float[] deltaBuffer = deltaBuffer;
        private Vector3[] poly = poly;
        private int z = z0 - 1;
        private readonly int zEnd = z1;
        private SubdivideRowEnumerator rowEnumerator = default;

        /// <summary>
        /// Gets the current x index
        /// </summary>
        public readonly int CurrentX => rowEnumerator.CurrentX;
        /// <summary>
        /// Gets the current z index
        /// </summary>
        public readonly int CurrentZ => z;
        /// <summary>
        /// Gets the current span polygon
        /// </summary>
        public readonly Vector3[] CurrentPoly => rowEnumerator.CurrentPoly;

        /// <summary>
        /// Advances to the next span
        /// </summary>
        /// <returns>Returns true while there are spans to subdivide</returns>
        public bool MoveNext()
        {
            float cs = settings.CellSize;
            float ics = settings.InverseCellSize;
            int w = settings.Width;
            var bounds = settings.Bounds;

            while (true)
            {
                if (rowEnumerator.MoveNext())
                {
                    return true;
                }

                // The row is exhausted, clip the polygon into the next row
                while (++z <= zEnd)
                {
                    float cz = bounds.Minimum.Z + z * cs;
                    var srcPoly = poly;
                    var (row, newPoly) = Rasterizer.DividePoly(poly, Axis.Z, cz + cs, deltaBuffer);

                    poly = newPoly;

                    // Division data is only consumed when debug information is enabled
                    if (Rasterizer.EnableDebug)
                    {
                        Rasterizer.AddDivisionData(new RasterizerDivisionData
                        {
                            X = -1,
                            Z = z,
                            SourcePoly = [.. srcPoly],
                            DividedPolys = [row, newPoly],
                        });
                    }

                    if (row.Length < 3) continue;
                    if (z < 0) continue;

                    // find the horizontal bounds in the row
                    var (minX, maxX) = Rasterizer.CalculateSpanMinMax(row, Axis.X);
                    var (found, x0, x1) = Rasterizer.FindFootPrint(minX, maxX, bounds, ics, Axis.X, w);
                    if (!found)
                    {
                        continue;
                    }

                    rowEnumerator = new SubdivideRowEnumerator(row, x0, x1, z, settings, deltaBuffer);

                    break;
                }

                if (z > zEnd)
                {
                    // No more rows to subdivide
                    return false;
                }
            }
        }
    }

    /// <summary>
    /// Allocation free enumerator over the spans of a row
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="x0">X index from</param>
    /// <param name="x1">X index to</param>
    /// <param name="z">Z index</param>
    /// <param name="row">Row</param>
    /// <param name="settings">Rasterizer settings</param>
    /// <param name="deltaBuffer">Reusable axis delta buffer</param>
    struct SubdivideRowEnumerator(Vector3[] row, int x0, int x1, int z, RasterizerSettings settings, float[] deltaBuffer)
    {
        private readonly RasterizerSettings settings = settings;
        private readonly float[] deltaBuffer = deltaBuffer;
        private Vector3[] row = row;
        private int x = x0 - 1;
        private readonly int xEnd = x1;
        private readonly int z = z;
        private Vector3[] patch = null;

        /// <summary>
        /// Gets the current x index
        /// </summary>
        public readonly int CurrentX => x;
        /// <summary>
        /// Gets the current span polygon
        /// </summary>
        public readonly Vector3[] CurrentPoly => patch;

        /// <summary>
        /// Advances to the next span
        /// </summary>
        /// <returns>Returns true while there are spans to subdivide</returns>
        public bool MoveNext()
        {
            float cs = settings.CellSize;
            var bounds = settings.Bounds;

            while (++x <= xEnd)
            {
                // Clip polygon to column. store the remaining polygon as well
                float cx = bounds.Minimum.X + x * cs;
                var srcRow = row;
                var (p, newRow) = Rasterizer.DividePoly(row, Axis.X, cx + cs, deltaBuffer);

                row = newRow;

                // Division data is only consumed when debug information is enabled
                if (Rasterizer.EnableDebug)
                {
                    Rasterizer.AddDivisionData(new RasterizerDivisionData
                    {
                        X = x,
                        Z = z,
                        SourcePoly = [.. srcRow],
                        DividedPolys = [p, newRow],
                    });
                }

                if (p.Length < 3) continue;
                if (x < 0) continue;

                patch = p;

                return true;
            }

            return false;
        }
    }
}