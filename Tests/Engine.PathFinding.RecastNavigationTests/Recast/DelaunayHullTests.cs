using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for DelaunayHull unit tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class DelaunayHullTests
    {
        [TestMethod]
        public void Build_Triangle_ReturnsSingleTriangle()
        {
            var pts = new Vector3[]
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(0, 0, 1),
            };

            var hull = DelaunayHull.Build(pts, [0, 2, 1]);
            var tris = hull.GetTris();

            Assert.HasCount(1, tris);
            Assert.IsTrue(tris.All(t => t.X >= 0 && t.Y >= 0 && t.Z >= 0));
        }

        [TestMethod]
        public void Build_Square_ReturnsTwoTriangles()
        {
            var pts = new Vector3[]
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(1, 0, 1),
                new(0, 0, 1),
            };

            var hull = DelaunayHull.Build(pts, [0, 3, 2, 1]);
            var tris = hull.GetTris();

            Assert.HasCount(2, tris);
            Assert.IsTrue(tris.All(t => t.X >= 0 && t.Y >= 0 && t.Z >= 0));
        }

        [TestMethod]
        public void Build_CollinearPoints_ReturnsNoTriangles()
        {
            var pts = new Vector3[]
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(2, 0, 0),
            };

            var hull = DelaunayHull.Build(pts, [0, 1, 2]);
            var tris = hull.GetTris();

            Assert.IsEmpty(tris);
        }
    }
}