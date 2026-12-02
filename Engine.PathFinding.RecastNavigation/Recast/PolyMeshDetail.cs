using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Contains triangle meshes that represent detailed height data associated with the polygons in its associated polygon mesh object.
    /// </summary>
    class PolyMeshDetail
    {
        /// <summary>
        /// The sub-mesh data.
        /// </summary>
        public List<PolyMeshIndices> Meshes { get; set; } = [];
        /// <summary>
        /// The mesh vertices.
        /// </summary>
        public List<Vector3> Vertices { get; set; } = [];
        /// <summary>
        /// The mesh triangles.
        /// </summary>
        public List<PolyMeshTriangleIndices> Triangles { get; set; } = [];

        /// <summary>
        /// Builds a new polygon mesh detail
        /// </summary>
        /// <param name="mesh">Polygon mesh</param>
        /// <param name="chf">Compact heightfield</param>
        /// <param name="sampleDist">Sample distance</param>
        /// <param name="sampleMaxError">Sample maximum error</param>
        /// <returns>Returns the new polygon mesh detail</returns>
        public static PolyMeshDetail Build(PolyMesh mesh, CompactHeightfield chf, float sampleDist, float sampleMaxError)
        {
            if (mesh.GetVertexCount() == 0 || mesh.GetPolyCount() == 0)
            {
                return null;
            }

            var orig = mesh.Bounds.Minimum;
            int heightSearchRadius = Math.Max(1, (int)MathF.Ceiling(mesh.MaxEdgeError));

            var (bounds, _, _) = mesh.FindBounds(chf);

            var dmesh = new PolyMeshDetail();

            foreach (var (i, mPoly, mRegion, _) in mesh.IteratePolygons())
            {
                var rect = bounds[i].GetRectangle();

                // Get the height data from the area of the polygon.
                var hp = chf.GetHeightData(mPoly, mRegion, mesh.GetVertices(), rect);

                // Store polygon vertices for processing.
                var poly = mesh.BuildPolyVertices(mPoly);

                // Build detail mesh.
                var param = new BuildPolyDetailParams
                {
                    SampleDist = sampleDist,
                    SampleMaxError = sampleMaxError,
                    HeightSearchRadius = heightSearchRadius,
                };
                chf.BuildPolyDetail(poly, param, hp, out var verts, out var tris);

                // Move detail verts to world space.
                verts = Utils.MoveToWorldSpace(verts, orig, chf.CellHeight);

                // Offset poly too, will be used to flag checking.
                poly = Utils.MoveToWorldSpace(poly, orig);

                // Store detail submesh.
                dmesh.Meshes.Add(new(
                    dmesh.Vertices.Count,
                    verts.Length,
                    dmesh.Triangles.Count,
                    tris.Length));

                // Store vertices
                dmesh.Vertices.AddRange(verts);

                // Store triangles
                var triIndices = BuildTriangleList(tris, verts, poly);
                dmesh.Triangles.AddRange(triIndices);
            }

            return dmesh;
        }
        private static PolyMeshTriangleIndices[] BuildTriangleList(Vector3I[] tris, Vector3[] verts, Vector3[] poly)
        {
            PolyMeshTriangleIndices[] res = new PolyMeshTriangleIndices[tris.Length];

            for (int i = 0; i < tris.Length; i++)
            {
                var t = tris[i];

                int point1 = t.X;
                int point2 = t.Y;
                int point3 = t.Z;
                int flags = GetTriFlags(verts[point1], verts[point2], verts[point3], poly);

                res[i] = new(point1, point2, point3, flags);
            }

            return res;
        }
        private static int GetTriFlags(in Vector3 va, in Vector3 vb, in Vector3 vc, Vector3[] vpoly)
        {
            int flags = 0;
            flags |= GetEdgeFlags(va, vb, vpoly) << 0;
            flags |= GetEdgeFlags(vb, vc, vpoly) << 2;
            flags |= GetEdgeFlags(vc, va, vpoly) << 4;
            return flags;
        }
        private static int GetEdgeFlags(in Vector3 va, in Vector3 vb, Vector3[] vpoly)
        {
            const float thrSqr = 0.001f * 0.001f;

            for (int i = 0, j = vpoly.Length - 1; i < vpoly.Length; j = i++)
            {
                // Return true if edge (va,vb) is part of the polygon.
                if (Utils.DistancePtSegSqr2D(va, vpoly[j], vpoly[i]) < thrSqr &&
                    Utils.DistancePtSegSqr2D(vb, vpoly[j], vpoly[i]) < thrSqr)
                {
                    return 1;
                }
            }

            return 0;
        }

        /// <summary>
        /// Merges a list of polygon mesh details
        /// </summary>
        /// <param name="meshes">Mesh list</param>
        /// <returns>Returns the merged polygon mesh detail</returns>
        public static PolyMeshDetail Merge(PolyMeshDetail[] meshes)
        {
            var res = new PolyMeshDetail();

            int maxVerts = 0;
            int maxTris = 0;
            int maxMeshes = 0;

            foreach (var mesh in meshes)
            {
                if (mesh == null)
                {
                    continue;
                }
                maxVerts += mesh.Vertices.Count;
                maxTris += mesh.Triangles.Count;
                maxMeshes += mesh.Meshes.Count;
            }

            // Merge datas.
            foreach (var dm in meshes)
            {
                if (dm == null)
                {
                    continue;
                }

                foreach (var src in dm.Meshes)
                {
                    res.Meshes.Add(new(
                        res.Vertices.Count + src.VertBase,
                        src.VertCount,
                        res.Triangles.Count + src.TriBase,
                        src.TriCount));
                }

                res.Vertices.AddRange(dm.Vertices);

                res.Triangles.AddRange(dm.Triangles);
            }

            return res;
        }

        /// <summary>
        /// Iterates over the mesh triangle vertices
        /// </summary>
        /// <returns>Returns the mesh index, and three triangle vertices</returns>
        public IEnumerable<(int meshIndex, Vector3 p0, Vector3 p1, Vector3 p2)> IterateMeshTriangles()
        {
            for (int i = 0; i < Meshes.Count; i++)
            {
                var m = Meshes[i];
                int bverts = m.VertBase;
                int btris = m.TriBase;
                int ntris = m.TriCount;
                var verts = Vertices.Skip(bverts).ToArray();
                var tris = Triangles.Skip(btris).ToArray();

                for (int j = 0; j < ntris; ++j)
                {
                    var t = tris[j];

                    yield return (i, verts[t.Point1], verts[t.Point2], verts[t.Point3]);
                }
            }
        }
        /// <summary>
        /// Iterates over the mesh segment vertices
        /// </summary>
        /// <returns>Returns the segment vertices, the edge flag and the internal flag</returns>
        public IEnumerable<(Vector3 a, Vector3 b, DetailTriEdgeFlagTypes flag, bool isInternal)> IterateMeshEdges()
        {
            for (int i = 0; i < Meshes.Count; i++)
            {
                var m = Meshes[i];
                int bverts = m.VertBase;
                int btris = m.TriBase;
                int ntris = m.TriCount;
                var verts = Vertices.Skip(bverts).ToArray();
                var tris = Triangles.Skip(btris).ToArray();

                for (int j = 0; j < ntris; ++j)
                {
                    var t = tris[j];

                    for (int k = 0, kp = 2; k < 3; kp = k++)
                    {
                        var ef = t.GetDetailTriEdgeFlags(kp);
                        bool isInternal = t[kp] >= t[k];

                        yield return (verts[t[kp]], verts[t[k]], ef, isInternal);
                    }
                }
            }
        }
    }
}
