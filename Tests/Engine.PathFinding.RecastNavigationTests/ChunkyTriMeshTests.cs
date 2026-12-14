using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// ChunkyTriMesh tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class ChunkyTriMeshTests
    {
        /// <summary>
        /// Builds a flat triangle whose XZ bounds span [x, x+1] on X and [0, 1] on Z.
        /// </summary>
        private static Triangle MakeTriangle(int x) => new(x, 0f, 0f, x + 1f, 0f, 0f, x, 0f, 1f);

        /// <summary>
        /// Null and empty triangle lists are rejected by the constructor.
        /// </summary>
        [TestMethod]
        public void Constructor_RejectsNullAndEmptyTriangleLists()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new ChunkyTriMesh(null));
            Assert.ThrowsExactly<ArgumentException>(() => new ChunkyTriMesh([]));
        }

        /// <summary>
        /// A single triangle becomes one leaf chunk holding that triangle.
        /// </summary>
        [TestMethod]
        public void SingleTriangle_BecomesOneLeafChunk()
        {
            Triangle[] triangles = [MakeTriangle(0)];
            var mesh = new ChunkyTriMesh(triangles);

            Assert.HasCount(1, mesh.GetTriangles());
            Assert.AreEqual(triangles[0], mesh.GetTriangles(0)[0]);

            var covering = new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(2f, 1f, 2f));
            Assert.AreSequenceEqual([0], mesh.GetChunksOverlappingRect(covering));
        }

        /// <summary>
        /// Four triangles with two triangles per chunk split along the longest axis (X)
        /// into two leaf chunks that preserve input order.
        /// </summary>
        [TestMethod]
        public void FourTriangles_SplitIntoTwoLeafChunksAlongX()
        {
            Triangle[] triangles = [MakeTriangle(0), MakeTriangle(2), MakeTriangle(4), MakeTriangle(6)];
            var mesh = new ChunkyTriMesh(triangles, trisPerChunk: 2);

            Assert.HasCount(2, mesh.GetTriangles(1));
            Assert.HasCount(2, mesh.GetTriangles(2));
            Assert.AreEqual(triangles[0], mesh.GetTriangles(1)[0]);
            Assert.AreEqual(triangles[1], mesh.GetTriangles(1)[1]);
            Assert.AreEqual(triangles[2], mesh.GetTriangles(2)[0]);
            Assert.AreEqual(triangles[3], mesh.GetTriangles(2)[1]);

            var covering = new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(8f, 1f, 2f));
            Assert.AreSequenceEqual([1, 2], mesh.GetChunksOverlappingRect(covering));
        }

        /// <summary>
        /// Only leaf chunks overlapping the queried rectangle are returned; distant
        /// rectangles return nothing.
        /// </summary>
        [TestMethod]
        public void GetChunksOverlappingRect_SelectsOnlyOverlappingLeafChunks()
        {
            Triangle[] triangles = [MakeTriangle(0), MakeTriangle(2), MakeTriangle(4), MakeTriangle(6)];
            var mesh = new ChunkyTriMesh(triangles, trisPerChunk: 2);

            // Left leaf spans X 0..3, right leaf spans X 4..7.
            var left = new BoundingBox(new Vector3(0f, 0f, 0f), new Vector3(3.5f, 1f, 1f));
            Assert.AreSequenceEqual([1], mesh.GetChunksOverlappingRect(left));

            var far = new BoundingBox(new Vector3(10f, 0f, 0f), new Vector3(11f, 1f, 1f));
            Assert.IsEmpty(mesh.GetChunksOverlappingRect(far));
        }

        /// <summary>
        /// With one triangle per chunk, every leaf holds exactly one triangle and the
        /// leaves together cover the whole mesh.
        /// </summary>
        [TestMethod]
        public void EightTriangles_EachLeafHoldsOneTriangleCoveringTheMesh()
        {
            Triangle[] triangles = new Triangle[8];
            for (int i = 0; i < triangles.Length; i++)
            {
                triangles[i] = MakeTriangle(i * 2);
            }

            var mesh = new ChunkyTriMesh(triangles, trisPerChunk: 1);

            var covering = new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(16f, 1f, 2f));
            int[] leafIndices = mesh.GetChunksOverlappingRect(covering);
            Assert.HasCount(8, leafIndices);

            var seen = new HashSet<int>();
            foreach (int index in leafIndices)
            {
                Triangle[] chunk = mesh.GetTriangles(index);
                Assert.HasCount(1, chunk);
                seen.Add(Array.IndexOf(triangles, chunk[0]));
            }
            Assert.HasCount(triangles.Length, seen);
        }

        /// <summary>
        /// The root node is not a leaf; asking for its triangles yields an empty list.
        /// </summary>
        [TestMethod]
        public void GetTriangles_OnRootNode_ReturnsEmpty()
        {
            Triangle[] triangles = [MakeTriangle(0), MakeTriangle(2)];
            var mesh = new ChunkyTriMesh(triangles, trisPerChunk: 1);

            Assert.IsEmpty(mesh.GetTriangles(0));
        }
    }
}