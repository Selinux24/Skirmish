using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Unit tests for the internal DelaunayEdge class.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class DelaunayEdgeTests
    {
        [TestMethod]
        public void Constructor_SetsAllFields()
        {
            var e = new DelaunayEdge(1, 2, 3, 4);

            Assert.AreEqual(1, e.Point0);
            Assert.AreEqual(2, e.Point1);
            Assert.AreEqual(3, e.Face0);
            Assert.AreEqual(4, e.Face1);
        }

        [TestMethod]
        public void UpdateLeftFace_FirstSlotUndefined_SetsFace0()
        {
            var e = new DelaunayEdge(1, 2, DelaunayHull.EV_UNDEF, 5);

            e.UpdateLeftFace(1, 2, 7);

            Assert.AreEqual(7, e.Face0);
            Assert.AreEqual(5, e.Face1);
        }

        [TestMethod]
        public void UpdateLeftFace_SecondSlotUndefined_SetsFace1()
        {
            var e = new DelaunayEdge(1, 2, 3, DelaunayHull.EV_UNDEF);

            e.UpdateLeftFace(2, 1, 9);

            Assert.AreEqual(3, e.Face0);
            Assert.AreEqual(9, e.Face1);
        }

        [TestMethod]
        public void UpdateLeftFace_NoMatch_IsNoOp()
        {
            var e = new DelaunayEdge(1, 2, 3, 4);

            e.UpdateLeftFace(8, 9, 10);

            Assert.AreEqual(3, e.Face0);
            Assert.AreEqual(4, e.Face1);
        }

        [TestMethod]
        public void UpdateTris_LeftFaceEmpty_SetsPoints()
        {
            var e = new DelaunayEdge(2, 5, -1, 0);
            var tris = new Vector3I[] { new() { X = -1, Y = 0, Z = 0 } };

            e.UpdateTris(tris);

            Assert.AreEqual(2, tris[0].X);
            Assert.AreEqual(5, tris[0].Y);
        }

        [TestMethod]
        public void UpdateTris_LeftFaceMatchesFirstPoint_SetsThird()
        {
            var e = new DelaunayEdge(2, 5, -1, 0);
            var tris = new Vector3I[] { new() { X = 5, Y = 0, Z = 0 } };

            e.UpdateTris(tris);

            Assert.AreEqual(2, tris[0].Z);
        }

        [TestMethod]
        public void UpdateTris_LeftFaceMatchesSecondPoint_SetsThird()
        {
            var e = new DelaunayEdge(2, 5, -1, 0);
            var tris = new Vector3I[] { new() { X = 0, Y = 2, Z = 0 } };

            e.UpdateTris(tris);

            Assert.AreEqual(5, tris[0].Z);
        }

        [TestMethod]
        public void UpdateTris_RightFaceEmpty_SetsPoints()
        {
            var e = new DelaunayEdge(2, 5, 0, -1);
            var tris = new Vector3I[] { new() { X = -1, Y = 0, Z = 0 } };

            e.UpdateTris(tris);

            Assert.AreEqual(5, tris[0].X);
            Assert.AreEqual(2, tris[0].Y);
        }

        [TestMethod]
        public void IsSameEdge_MatchesEitherOrder()
        {
            var e = new DelaunayEdge(1, 2, 0, 0);

            Assert.IsTrue(e.IsSameEdge(1, 2));
            Assert.IsTrue(e.IsSameEdge(2, 1));
            Assert.IsFalse(e.IsSameEdge(3, 4));
        }

        [TestMethod]
        public void ToString_FormatsHullAndUndefinedFaces()
        {
            var e = new DelaunayEdge(1, 2, DelaunayHull.EV_HULL, DelaunayHull.EV_UNDEF);

            string s = e.ToString();

            Assert.Contains("Face0=hull", s);
            Assert.Contains("Face1=undefined", s);
        }

        [TestMethod]
        public void ToString_FormatsNumericFaces()
        {
            var e = new DelaunayEdge(1, 2, 3, 4);

            Assert.Contains("Face0=3", e.ToString());
            Assert.Contains("Face1=4", e.ToString());
        }
    }
}