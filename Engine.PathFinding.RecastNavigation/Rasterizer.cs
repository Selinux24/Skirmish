using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Threading;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Rasterizer
    /// </summary>
    public static class Rasterizer
    {
        /// <summary>
        /// Divided polygons
        /// </summary>
        public static List<RasterizerTriangleData> DebugData { get; private set; } = [];
        /// <summary>
        /// Enables debug information
        /// </summary>
        public static bool EnableDebug { get; set; } = false;

        /// <summary>
        /// Guards all mutations of the shared debug state so concurrent rasterization stays consistent
        /// </summary>
        private static readonly Lock DebugSync = new();

        /// <summary>
        /// Rasterizes the specified triangle list
        /// </summary>
        /// <param name="tris">Triangle list</param>
        /// <param name="settings">Settings</param>
        /// <returns>Returns true if the rasterization finishes correctly</returns>
        public static IEnumerable<RasterizeData> Rasterize(Triangle[] tris, RasterizerSettings settings)
        {
            if (EnableDebug)
            {
                lock (DebugSync)
                {
                    DebugData.Clear();
                }
            }

            if (tris == null || tris.Length <= 0)
            {
                yield break;
            }

            // Rasterize triangles.
            var rItems = MarkWalkableTriangles(tris, settings.WalkableSlopeAngle);
            foreach (var rItem in rItems)
            {
                // Rasterize.
                var enumerator = new RasterizeTriangleEnumerator(rItem, settings);
                while (enumerator.MoveNext())
                {
                    yield return enumerator.Current;
                }
            }
        }

        /// <summary>
        /// Marks a walkable triangle list
        /// </summary>
        /// <param name="tris">Triangle list</param>
        /// <param name="walkableSlopeAngle">Slope angle in degrees</param>
        /// <returns>Returns a rasterize item collection</returns>
        internal static RasterizeItem[] MarkWalkableTriangles(Triangle[] tris, float walkableSlopeAngle)
        {
            RasterizeItem[] res = new RasterizeItem[tris.Length];

            float walkableThr = MathF.Cos(walkableSlopeAngle * MathUtils.ToRadians);

            for (int t = 0; t < tris.Length; t++)
            {
                var tri = tris[t];

                // Check if the face is walkable using absolute value of normal Y component.
                var area = tri.Normal.Y >= walkableThr ? AreaTypes.RC_WALKABLE_AREA : AreaTypes.RC_NULL_AREA;

                res[t] = new(tri, area);
            }

            return res;
        }

        /// <summary>
        /// Rasterizes the specified item
        /// </summary>
        /// <param name="item">Rasterize item</param>
        /// <param name="settings">Settings</param>
        internal static IEnumerable<RasterizeData> RasterizeTriangle(RasterizeItem item, RasterizerSettings settings)
        {
            var enumerator = new RasterizeTriangleEnumerator(item, settings);

            while (enumerator.MoveNext())
            {
                yield return enumerator.Current;
            }
        }
        /// <summary>
        /// Subdivides the specified poly into rows
        /// </summary>
        /// <param name="z0">Z index from</param>
        /// <param name="z1">Z index to</param>
        /// <param name="poly">Polygon vertices</param>
        /// <param name="settings">Rasterizer settings</param>
        /// <returns>Returns a list of x, z coordinates and the span polygon</returns>
        internal static IEnumerable<(int X, int Z, Vector3[] Poly)> SubdividePoly(int z0, int z1, Vector3[] poly, RasterizerSettings settings)
        {
            return SubdividePoly(z0, z1, poly, settings, new float[poly.Length + 2]);
        }
        /// <summary>
        /// Subdivides the specified poly into rows, sharing the axis delta buffer across all divisions
        /// </summary>
        /// <param name="z0">Z index from</param>
        /// <param name="z1">Z index to</param>
        /// <param name="poly">Polygon vertices</param>
        /// <param name="settings">Rasterizer settings</param>
        /// <param name="deltaBuffer">Reusable axis delta buffer</param>
        /// <returns>Returns a list of x, z coordinates and the span polygon</returns>
        private static IEnumerable<(int X, int Z, Vector3[] Poly)> SubdividePoly(int z0, int z1, Vector3[] poly, RasterizerSettings settings, float[] deltaBuffer)
        {
            var enumerator = new SubdividePolyEnumerator(z0, z1, poly, settings, deltaBuffer);

            while (enumerator.MoveNext())
            {
                yield return (enumerator.CurrentX, enumerator.CurrentZ, enumerator.CurrentPoly);
            }
        }
        /// <summary>
        /// Subdivides the specified row into spans
        /// </summary>
        /// <param name="x0">X index from</param>
        /// <param name="x1">X index to</param>
        /// <param name="row">Row</param>
        /// <param name="settings">Rasterizer settings</param>
        /// <returns>Returns a list of x coordinates and the span polygon</returns>
        internal static IEnumerable<(int X, Vector3[] Poly)> SubdivideRow(int x0, int x1, int z, Vector3[] row, RasterizerSettings settings)
        {
            return SubdivideRow(x0, x1, z, row, settings, new float[row.Length + 2]);
        }
        /// <summary>
        /// Subdivides the specified row into spans, sharing the axis delta buffer across all divisions
        /// </summary>
        /// <param name="x0">X index from</param>
        /// <param name="x1">X index to</param>
        /// <param name="row">Row</param>
        /// <param name="settings">Rasterizer settings</param>
        /// <param name="deltaBuffer">Reusable axis delta buffer</param>
        /// <returns>Returns a list of x coordinates and the span polygon</returns>
        private static IEnumerable<(int X, Vector3[] Poly)> SubdivideRow(int x0, int x1, int z, Vector3[] row, RasterizerSettings settings, float[] deltaBuffer)
        {
            var enumerator = new SubdivideRowEnumerator(row, x0, x1, z, settings, deltaBuffer);

            while (enumerator.MoveNext())
            {
                yield return (enumerator.CurrentX, enumerator.CurrentPoly);
            }
        }

        /// <summary>
        /// Gets whether the span (min, max) is outside the specified box height, and returns the min,max clamped values
        /// </summary>
        /// <param name="min">Min height</param>
        /// <param name="max">Max height</param>
        /// <param name="height">Height</param>
        internal static (bool Inside, float Min, float Max) SpanInsideBBox(float min, float max, float height)
        {
            if (max < 0f) return (false, min, max);
            if (min > height) return (false, min, max);

            if (min < 0f) min = 0;
            if (max > height) max = height;

            return (true, min, max);
        }
        /// <summary>
        /// Calculates the span axis sizes
        /// </summary>
        /// <param name="vertices">Vertex list</param>
        /// <param name="axis">Axis</param>
        internal static (float Min, float Max) CalculateSpanMinMax(Vector3[] vertices, Axis axis)
        {
            int a = (int)axis;

            float min = vertices[0][a];
            float max = vertices[0][a];

            for (int i = 1; i < vertices.Length; i++)
            {
                min = MathF.Min(min, vertices[i][a]);
                max = MathF.Max(max, vertices[i][a]);
            }

            return (min, max);
        }
        /// <summary>
        /// Finds the axis foot-print
        /// </summary>
        /// <param name="min">Minimum bounds value</param>
        /// <param name="max">Maximum bounds value</param>
        /// <param name="b">Input geometry bounds</param>
        /// <param name="ics">Inverse cell size</param>
        /// <param name="axis">Axis</param>
        /// <param name="axisOffset">Axis offset</param>
        internal static (bool, int, int) FindFootPrint(float min, float max, in BoundingBox b, float ics, Axis axis, int axisOffset)
        {
            float av = b.Minimum[(int)axis];

            int s0 = (int)MathF.Round((min - av) * ics);
            int s1 = (int)MathF.Round((max - av) * ics);
            if (s1 < 0 || s0 >= axisOffset)
            {
                return (false, s0, s1);
            }
            s0 = Math.Clamp(s0, -1, axisOffset - 1);
            s1 = Math.Clamp(s1, 0, axisOffset - 1);

            return (true, s0, s1);
        }
        /// <summary>
        /// Divides the specified polygon along the axis
        /// </summary>
        /// <param name="poly">Polygon vertices to divide</param>
        /// <param name="axis">Division axis</param>
        /// <param name="axisOffset">Axis offset</param>
        /// <returns>Returns the resulting polygons</returns>
        internal static (Vector3[] Poly1, Vector3[] Poly2) DividePoly(Vector3[] poly, Axis axis, float axisOffset)
        {
            return DividePoly(poly, axis, axisOffset, new float[poly.Length]);
        }
        /// <summary>
        /// Divides the specified polygon along the axis, reusing the provided delta buffer to avoid per-call allocations
        /// </summary>
        /// <param name="poly">Polygon vertices to divide</param>
        /// <param name="axis">Division axis</param>
        /// <param name="axisOffset">Axis offset</param>
        /// <param name="vertAxisDelta">Reusable axis delta buffer</param>
        /// <returns>Returns the resulting polygons</returns>
        internal static (Vector3[] Poly1, Vector3[] Poly2) DividePoly(Vector3[] poly, Axis axis, float axisOffset, float[] vertAxisDelta)
        {
            // Each side can hold at most one extra vertex beyond the input polygon
            List<Vector3> outPoly1 = new(poly.Length + 1);
            List<Vector3> outPoly2 = new(poly.Length + 1);

            if (vertAxisDelta.Length < poly.Length)
            {
                Array.Resize(ref vertAxisDelta, poly.Length);
            }

            for (int i = 0; i < poly.Length; i++)
            {
                vertAxisDelta[i] = axisOffset - poly[i][(int)axis];
            }

            for (int vertA = 0, vertB = poly.Length - 1; vertA < poly.Length; vertB = vertA, vertA++)
            {
                var va = poly[vertA];
                var vb = poly[vertB];

                float na = vertAxisDelta[vertA];
                float nb = vertAxisDelta[vertB];

                bool sameSide = (na >= 0) == (nb >= 0);
                if (!sameSide)
                {
                    // If the two vertices are on the same side of the separating axis
                    float s = nb / (nb - na);
                    var v = vb + (va - vb) * s;
                    outPoly1.Add(v);
                    outPoly2.Add(v);

                    // add the i'th point to the right polygon. Do NOT add points that are on the dividing line
                    // since these were already added above
                    if (na > 0)
                    {
                        outPoly1.Add(va);
                    }
                    else if (na < 0)
                    {
                        outPoly2.Add(va);
                    }

                    continue;
                }

                // same side

                // add the i'th point to the right polygon. Addition is done even for points on the dividing line
                if (na >= 0)
                {
                    outPoly1.Add(va);

                    if (na != 0)
                    {
                        continue;
                    }
                }

                outPoly2.Add(va);
            }

            return (outPoly1.ToArray(), outPoly2.ToArray());
        }

        /// <summary>
        /// Adds debug date to the collection
        /// </summary>
        /// <param name="data">Data</param>
        internal static void AddDebugData(RasterizerTriangleData data)
        {
            if (!EnableDebug)
            {
                return;
            }

            lock (DebugSync)
            {
                DebugData.Add(data);
            }
        }
        /// <summary>
        /// Adds debug division data to the last debug data instance
        /// </summary>
        /// <param name="data">Division data</param>
        internal static void AddDivisionData(RasterizerDivisionData data)
        {
            if (!EnableDebug)
            {
                return;
            }

            lock (DebugSync)
            {
                if (DebugData.Count <= 0)
                {
                    return;
                }

                DebugData[^1].Divisions.Add(data);
            }
        }
    }
}
