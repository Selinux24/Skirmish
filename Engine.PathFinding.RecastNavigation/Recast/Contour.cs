using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Represents a simple, non-overlapping contour in field space.
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="regionId">Region id</param>
    /// <param name="area">Area type</param>
    /// <param name="rawVertices">Raw vertices collection</param>
    /// <param name="vertices">Vertices collection</param>
    public class Contour() : IEquatable<Contour>
    {
        /// <summary>
        /// Portal flag mask
        /// </summary>
        public const int RC_PORTAL_FLAG = 0x0f;
        /// <summary>
        /// Border vertex flag.
        /// If a region ID has this bit set, then the associated element lies on
        /// a tile border. If a contour vertex's region ID has this bit set, the 
        /// vertex will later be removed in order to match the segments and vertices 
        /// at tile boundaries.
        /// (Used during the build process.)
        /// </summary>
        public const int RC_BORDER_VERTEX = 0x10000;
        /// <summary>
        /// Area border flag.
        /// If a region ID has this bit set, then the associated element lies on
        /// the border of an area.
        /// (Used during the region and contour build process.)
        /// </summary>
        public const int RC_AREA_BORDER = 0x20000;
        /// <summary>
        /// Applied to the region id field of contour vertices in order to extract the region id.
        /// The region id field of a vertex may have several flags applied to it.  So the
        /// fields value can't be used directly.
        /// </summary>
        public const int RC_CONTOUR_REG_MASK = 0xffff;

        /// <summary>
        /// Simplified contour vertex and connection data. [Size: 4 * #nverts]
        /// </summary>
        private ContourVertex[] vertices = [];
        /// <summary>
        /// The number of vertices in the simplified contour. 
        /// </summary>
        private int nvertices = 0;
        /// <summary>
        /// Raw contour vertex and connection data. [Size: 4 * #nrverts]
        /// </summary>
        private readonly ContourVertex[] rawVertices = [];
        /// <summary>
        /// The number of vertices in the raw contour. 
        /// </summary>
        private readonly int nrawVertices = 0;

        /// <summary>
        /// The region id of the contour.
        /// </summary>
        public readonly int RegionId = -1;
        /// <summary>
        /// The area id of the contour.
        /// </summary>
        public readonly AreaTypes Area = AreaTypes.RC_UNDEFINED;

        /// <summary>
        /// Empty contour
        /// </summary>
        public static Contour Empty => new();
        /// <summary>
        /// Gets whether the vertex has the <see cref="RC_BORDER_VERTEX"/> flag
        /// </summary>
        public static bool IsBorderVertex(int flag)
        {
            return (flag & RC_BORDER_VERTEX) != 0;
        }
        /// <summary>
        /// Gets whether the vertex has the <see cref="RC_AREA_BORDER"/> flag
        /// </summary>
        public static bool IsAreaBorder(int flag)
        {
            return (flag & RC_AREA_BORDER) != 0;
        }
        /// <summary>
        /// Gets whether the vertex has the <see cref="RC_CONTOUR_REG_MASK"/> flag
        /// </summary>
        public static bool IsRegion(int flag)
        {
            return (flag & RC_CONTOUR_REG_MASK) != 0;
        }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="regionId">Region ID</param>
        /// <param name="area">Area type</param>
        /// <param name="rawVertices">Raw vertices</param>
        /// <param name="vertices">Simplified vertices</param>
        public Contour(int regionId, AreaTypes area, ContourVertex[] rawVertices, ContourVertex[] vertices) : this()
        {
            ArgumentNullException.ThrowIfNull(rawVertices);
            ArgumentNullException.ThrowIfNull(vertices);

            RegionId = regionId;
            Area = area;
            this.rawVertices = rawVertices;
            nrawVertices = rawVertices.Length;
            this.vertices = vertices;
            nvertices = vertices.Length;
        }

        /// <summary>
        /// Gets whether the contour has vertices
        /// </summary>
        public bool HasVertices()
        {
            return nvertices > 0;
        }
        /// <summary>
        /// Gets the vertex count
        /// </summary>
        public int GetVertexCount()
        {
            return nvertices;
        }
        /// <summary>
        /// Gets the vertex at index
        /// </summary>
        /// <param name="index">Index</param>
        public ContourVertex GetVertex(int index)
        {
            return vertices[index];
        }

        /// <summary>
        /// Gets whether the contour has raw vertices
        /// </summary>
        public bool HasRawVertices()
        {
            return nrawVertices > 0;
        }
        /// <summary>
        /// Gets the raw vertex count
        /// </summary>
        public int GetRawVertexCount()
        {
            return nrawVertices;
        }
        /// <summary>
        /// Gets the raw vertex at index
        /// </summary>
        /// <param name="index">Index</param>
        public ContourVertex GetRawVertex(int index)
        {
            return rawVertices[index];
        }

        /// <summary>
        /// Iterates over contour vertices
        /// </summary>
        /// <returns>Returns the vertex index and the vertex data</returns>
        public IEnumerable<(int i, ContourVertex v)> IterateVertices()
        {
            for (int i = 0; i < nvertices; i++)
            {
                yield return (i, vertices[i]);
            }
        }
        /// <summary>
        /// Iterates over contour raw vertices
        /// </summary>
        /// <returns>Returns the raw vertex index and the raw vertex data</returns>
        public IEnumerable<(int i, ContourVertex v)> IterateRawVertices()
        {
            for (int i = 0; i < nrawVertices; i++)
            {
                yield return (i, rawVertices[i]);
            }
        }
        /// <summary>
        /// Iterates over contour segments
        /// </summary>
        /// <returns>Returns a list if segments</returns>
        public IEnumerable<(ContourVertex va, ContourVertex vb)> IterateSegments()
        {
            if (nvertices < 2)
            {
                yield break;
            }

            for (int j = 0, k = nvertices - 1; j < nvertices; k = j++)
            {
                var va = vertices[k];
                var vb = vertices[j];

                yield return (va, vb);
            }
        }
        /// <summary>
        /// Iterates over contour triangles
        /// </summary>
        public IEnumerable<(int i, Vector3I a, Vector3I b, Vector3I c)> IterateTriangles()
        {
            if (nvertices < 3)
            {
                yield break;
            }

            var verts = ContourVertex.ToInt3List(vertices);

            for (int i = 0; i < nvertices; i++)
            {
                var a = verts[i];
                var b = verts[ArrayUtils.Next(i, nvertices)];
                var c = verts[ArrayUtils.Prev(i, nvertices)];

                yield return (i, a, b, c);
            }
        }

        /// <summary>
        /// Triangulates the polygon's contour
        /// </summary>
        /// <returns>Returns the triangulated indices and vertices list</returns>
        public Vector3I[] Triangulate()
        {
            var verts = ContourVertex.ToInt3List(vertices);

            // Triangulate contour
            var triRes = TriangulationHelper.Triangulate(verts, out var tris);
            if (!triRes)
            {
                // Bad triangulation, should not happen.
                Game.Logger.WriteWarning(nameof(Contour), $"rcBuildPolyMesh: Bad triangulation Contour {RegionId}.");
            }

            return tris;
        }

        /// <summary>
        /// Gets the contour center
        /// </summary>
        /// <param name="cont">Contour</param>
        /// <param name="orig">Origin</param>
        /// <param name="cs">Cell size</param>
        /// <param name="ch">Cell height</param>
        public Vector3 GetContourCenter(in Vector3 orig, float cs, float ch)
        {
            if (nvertices <= 0)
            {
                return Vector3.Zero;
            }

            Vector3I center = Vector3I.Zero;
            for (int i = 0; i < nvertices; i++)
            {
                var v = vertices[i];
                center += v.Position;
            }

            Vector3 res = new(center.X, center.Y, center.Z);
            float s = 1.0f / nvertices;
            res *= s * cs;

            res.X += orig.X;
            res.Y += orig.Y * ch;
            res.Z += orig.Z;

            return res;
        }
        /// <summary>
        /// Merges a contour into current contour
        /// </summary>
        /// <param name="indexTo">Current contour merge index</param>
        /// <param name="from">Contour to merge</param>
        /// <param name="indexFrom">Contour to merge index</param>
        public void Merge(int indexTo, in Contour from, int indexFrom)
        {
            int maxVerts = nvertices + from.nvertices + 2;
            ContourVertex[] verts = new ContourVertex[maxVerts];

            int nv = 0;

            // Copy contour A.
            for (int i = 0; i <= nvertices; ++i)
            {
                verts[nv++] = vertices[(indexTo + i) % nvertices];
            }

            // Copy contour B
            for (int i = 0; i <= from.nvertices; ++i)
            {
                verts[nv++] = from.vertices[(indexFrom + i) % from.nvertices];
            }

            vertices = verts;
            nvertices = nv;
        }

        public void Clear()
        {
            vertices = [];
            nvertices = 0;
        }

        /// <summary>
        /// Finds the left most vertex in the contour
        /// </summary>
        /// <param name="contour">Contour</param>
        /// <param name="minx">Resulting minimum x value</param>
        /// <param name="minz">Resulting minimum z value</param>
        /// <param name="leftmost">Resulting left most index</param>
        public static void FindLeftMostVertex(in Contour contour, out int minx, out int minz, out int leftmost)
        {
            if (contour == Empty)
            {
                minx = -1;
                minz = -1;
                leftmost = -1;
                return;
            }

            minx = contour.vertices[0].X;
            minz = contour.vertices[0].Z;
            leftmost = 0;
            for (int i = 1; i < contour.nvertices; i++)
            {
                int x = contour.vertices[i].X;
                int z = contour.vertices[i].Z;
                if (x < minx || (x == minx && z < minz))
                {
                    minx = x;
                    minz = z;
                    leftmost = i;
                }
            }
        }
        /// <summary>
        /// Calculates the area of the polygon's contour in the xz plane
        /// </summary>
        public int CalcAreaOfPolygon2D()
        {
            int parea = 0;

            foreach (var (vi, vj) in IterateSegments())
            {
                parea += vi.X * vj.Z - vj.X * vi.Z;
            }

            return (parea + 1) / 2;
        }
        /// <summary>
        /// Gets whether the specified segments intersects
        /// </summary>
        /// <param name="d0">First segment</param>
        /// <param name="d1">Second segment</param>
        /// <param name="i">Incident vertex index</param>
        /// <returns></returns>
        public bool IntersectSegCountour(in ContourVertex d0, in ContourVertex d1, int i)
        {
            // For each edge (k,k+1) of P
            for (int k = 0; k < nvertices; k++)
            {
                int k1 = ArrayUtils.Next(k, nvertices);

                // Skip edges incident to i.
                if (i == k || i == k1)
                {
                    continue;
                }

                var p0 = vertices[k];
                var p1 = vertices[k1];
                if (d0 == p0 || d1 == p0 || d0 == p1 || d1 == p1)
                {
                    continue;
                }

                if (TriangulationHelper.Intersect2D(d0.Coords, d1.Coords, p0.Coords, p1.Coords))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Removes the specified border size from the vertices and rawvertices collections
        /// </summary>
        /// <param name="borderSize">Border size</param>
        public void RemoveBorderSize(int borderSize)
        {
            if (borderSize <= 0) return;

            // If the heightfield was build with bordersize, remove the offset.
            for (int j = 0; j < nvertices; ++j)
            {
                vertices[j].X -= borderSize;
                vertices[j].Z -= borderSize;
            }

            // If the heightfield was build with bordersize, remove the offset.
            for (int j = 0; j < nrawVertices; ++j)
            {
                rawVertices[j].X -= borderSize;
                rawVertices[j].Z -= borderSize;
            }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"Region Id: {RegionId}; Area: {Area}; Simplified Verts: {nvertices}; Raw Verts: {nrawVertices};";
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return HashCode.Combine(RegionId, Area);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(Contour left, Contour right)
        {
            return left.Equals(in right);
        }
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(Contour left, Contour right)
        {
            return !left.Equals(in right);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(in Contour other)
        {
            return
                RegionId == other.RegionId &&
                Area == other.Area;
        }
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Contour other)
        {
            return Equals(in other);
        }
        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            if (obj is not Contour strongValue) return false;

            return Equals(in strongValue);
        }
    }
}
