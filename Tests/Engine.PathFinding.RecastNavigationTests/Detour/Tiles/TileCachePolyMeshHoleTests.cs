using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TileCachePolyMeshHoleTests
    {
        [TestMethod]
        public void Hole_ExposesTriangulationBuffers()
        {
            var triVerts = new Vector3I[] { new(1, 0, 0), new(0, 0, 1), new(0, 1, 0) };
            var hole = new TileCachePolyMeshHole(triVerts, [0, 1, 2], [3, 4, 5], [1, 2, 3]);

            Assert.HasCount(3, hole.TriVerts);
            Assert.AreEqual(0, hole.TriVerts[0].Y);

            Assert.HasCount(3, hole.TriHole);
            Assert.AreEqual(1, hole.TriHole[1]);

            Assert.HasCount(3, hole.VHole);
            Assert.AreEqual(5, hole.VHole[2]);

            Assert.HasCount(3, hole.HArea);
            Assert.AreEqual(3, hole.HArea[2]);
        }
    }
}