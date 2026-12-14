using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Contour tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class ContourTests
    {
        /// <summary>
        /// Builds a Contour from a simplified vertex list. Raw vertices are supplied as a
        /// duplicate of the simplified list so the constructor's null-check is satisfied.
        /// </summary>
        static Contour BuildContour(AreaTypes area, ContourVertex[] verts)
        {
            return new Contour(0, area, verts, verts);
        }

        /// <summary>
        /// Regression for Contour.CalcAreaOfPolygon2D winding.
        /// The buggy code used the reversed term order (prev.x*curr.z - curr.x*prev.z),
        /// which flips the sign and inverts winding classification. The fix uses the
        /// upstream recast order (curr.x*prev.z - prev.x*curr.z). Per recast convention
        /// a counterclockwise contour is wound backwards (a hole) and must yield a
        /// negative area (winding = -1), while a clockwise contour is wound forward
        /// (an outline) and yields a positive area. The unit-square geometry collapsed
        /// both windings to non-negative under the (parea+1)/2 truncation, so a larger
        /// 2x2 square keeps the sign distinction clear.
        /// </summary>
        [TestMethod]
        public void CalcAreaOfPolygon2D_WindsCounterclockwiseSquareAsHole()
        {
            // Arrange: a counterclockwise 2x2 square in the XZ plane (wound backwards => hole).
            // Vertices ordered A->B->C->D->A (counterclockwise).
            var verts = new[]
            {
                new ContourVertex(0, 0, 0, 0),   // A bottom-left
                new ContourVertex(2, 0, 0, 0),   // B bottom-right
                new ContourVertex(2, 0, 2, 0),   // C top-right
                new ContourVertex(0, 0, 2, 0),   // D top-left
            };

            var contour = BuildContour(AreaTypes.RC_WALKABLE_AREA, verts);

            // Act
            int area = contour.CalcAreaOfPolygon2D();

            // Assert: a counterclockwise (backwards-wound) hole contour must yield a
            // negative area so recast's "winding < 0 ? -1 : 1" marks it as a hole.
            Assert.IsLessThan(0, area, "CCW hole contour area must be negative");
        }

        /// <summary>
        /// Regression for Contour.CalcAreaOfPolygon2D winding.
        /// A clockwise contour is wound forward (an outline) under recast convention and
        /// must yield a positive area so that "winding < 0 ? -1 : 1" classifies it as an
        /// outline (winding = 1). The buggy reversed term order would have flipped this
        /// sign, marking the outline as a hole instead. A larger 2x2 square keeps the
        /// positive area clearly distinguishable from the truncation artifact.
        /// </summary>
        [TestMethod]
        public void CalcAreaOfPolygon2D_WindsClockwiseSquareAsOutline()
        {
            // Arrange: a clockwise 2x2 square in the XZ plane (wound forward => outline).
            // Same vertices as the CCW test but in reversed (clockwise) order A->D->C->B->A.
            var verts = new[]
            {
                new ContourVertex(0, 0, 0, 0),   // A bottom-left
                new ContourVertex(0, 0, 2, 0),   // D top-left
                new ContourVertex(2, 0, 2, 0),   // C top-right
                new ContourVertex(2, 0, 0, 0),   // B bottom-right
            };

            var contour = BuildContour(AreaTypes.RC_WALKABLE_AREA, verts);

            // Act
            int area = contour.CalcAreaOfPolygon2D();

            // Assert: a clockwise (forward-wound) outline contour must yield a positive
            // area so recast's "winding < 0 ? -1 : 1" marks it as an outline.
            Assert.IsGreaterThan(0, area, "CW outline contour area must be positive");
        }

        /// <summary>
        /// Regression for Contour.CalcAreaOfPolygon2D winding.
        /// Asserts the winding relationship directly: under recast convention the CCW
        /// contour is wound backwards (a hole) and yields a negative area, while the CW
        /// contour is wound forward (an outline) and yields a positive area. The two
        /// windings produce areas of opposite sign, confirming the fix restored the
        /// correct upstream winding classification rather than the flipped one. Larger
        /// 2x2 squares keep both signs clearly distinguishable from truncation.
        /// </summary>
        [TestMethod]
        public void CalcAreaOfPolygon2D_CcwAndCWProduceOppositeSigns()
        {
            // Arrange: CCW 2x2 square (wound backwards => hole).
            var ccwVerts = new[]
            {
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(2, 0, 0, 0),
                new ContourVertex(2, 0, 2, 0),
                new ContourVertex(0, 0, 2, 0),
            };

            // Arrange: CW 2x2 square (wound forward => outline), reversed order.
            var cwVerts = new[]
            {
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(0, 0, 2, 0),
                new ContourVertex(2, 0, 2, 0),
                new ContourVertex(2, 0, 0, 0),
            };

            var ccw = BuildContour(AreaTypes.RC_WALKABLE_AREA, ccwVerts);
            var cw = BuildContour(AreaTypes.RC_WALKABLE_AREA, cwVerts);

            // Act
            int ccwArea = ccw.CalcAreaOfPolygon2D();
            int cwArea = cw.CalcAreaOfPolygon2D();

            // Assert: the two windings must produce areas of opposite sign.
            // (CCW hole < 0, CW outline > 0.)
            Assert.IsLessThan(0, ccwArea, "CCW hole area must be negative");
            Assert.IsGreaterThan(0, cwArea, "CW outline area must be positive");
        }

        [TestMethod]
        public void FlagHelpers_DetectBits()
        {
            Assert.IsTrue(Contour.IsBorderVertex(Contour.RC_BORDER_VERTEX));
            Assert.IsFalse(Contour.IsBorderVertex(0x20000));
            Assert.IsTrue(Contour.IsAreaBorder(Contour.RC_AREA_BORDER));
            Assert.IsFalse(Contour.IsAreaBorder(Contour.RC_BORDER_VERTEX));
            Assert.IsTrue(Contour.IsRegion(5));
            Assert.IsFalse(Contour.IsRegion(0));
        }

        [TestMethod]
        public void Constructor_NullRawVertices_Throws()
        {
            try
            {
                _ = new Contour(0, AreaTypes.RC_UNDEFINED, null, [new ContourVertex(0, 0, 0, 0)]);
                Assert.Fail("Expected ArgumentNullException for null raw vertices.");
            }
            catch (ArgumentNullException)
            {
                // Expected.
            }
        }

        [TestMethod]
        public void Constructor_NullVertices_Throws()
        {
            try
            {
                _ = new Contour(0, AreaTypes.RC_UNDEFINED, [new ContourVertex(0, 0, 0, 0)], null);
                Assert.Fail("Expected ArgumentNullException for null vertices.");
            }
            catch (ArgumentNullException)
            {
                // Expected.
            }
        }

        [TestMethod]
        public void VertexAccessors_ReportCountsAndItems()
        {
            var v0 = new ContourVertex(1, 2, 3, 4);
            var v1 = new ContourVertex(5, 6, 7, 8);
            var contour = new Contour(9, AreaTypes.RC_WALKABLE_AREA, [v0, v1], [v0, v1]);

            Assert.IsTrue(contour.HasVertices());
            Assert.AreEqual(2, contour.GetVertexCount());
            Assert.IsTrue(v0.Equals(contour.GetVertex(0)));
            Assert.IsTrue(contour.HasRawVertices());
            Assert.AreEqual(2, contour.GetRawVertexCount());
            Assert.IsTrue(v1.Equals(contour.GetRawVertex(1)));
            Assert.AreEqual(9, contour.RegionId);
            Assert.AreEqual(AreaTypes.RC_WALKABLE_AREA, contour.Area);
        }

        [TestMethod]
        public void IterateVertices_AndRawVertices_YieldIndexed()
        {
            var v0 = new ContourVertex(1, 0, 0, 0);
            var v1 = new ContourVertex(2, 0, 0, 0);
            var contour = new Contour(0, AreaTypes.RC_UNDEFINED, [v0, v1], [v0, v1]);

            var verts = contour.IterateVertices().ToList();
            Assert.HasCount(2, verts);
            Assert.AreEqual(0, verts[0].i);
            Assert.IsTrue(v1.Equals(verts[1].v));

            var raw = contour.IterateRawVertices().ToList();
            Assert.HasCount(2, raw);
        }

        [TestMethod]
        public void IterateSegments_TwoVertices_YieldsClosedLoop()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
                [new ContourVertex(0, 0, 0, 0), new ContourVertex(1, 0, 0, 0)]);

            var segs = contour.IterateSegments().ToList();
            Assert.HasCount(2, segs);
        }

        [TestMethod]
        public void IterateSegments_FewerThanTwoVertices_YieldsEmpty()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED, [new ContourVertex(0, 0, 0, 0)]);
            Assert.IsEmpty(contour.IterateSegments());
        }

        [TestMethod]
        public void IterateTriangles_Square_YieldsFanTriangles()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(2, 0, 0, 0),
                new ContourVertex(2, 0, 2, 0),
                new ContourVertex(0, 0, 2, 0),
            ]);

            var tris = contour.IterateTriangles().ToList();
            Assert.HasCount(4, tris);
            Assert.AreEqual(0, tris[0].i);
        }

        [TestMethod]
        public void IterateTriangles_FewerThanThreeVertices_YieldsEmpty()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
                [new ContourVertex(0, 0, 0, 0), new ContourVertex(1, 0, 0, 0)]);
            Assert.IsEmpty(contour.IterateTriangles());
        }

        [TestMethod]
        public void Triangulate_ConvexSquare_ReturnsTriangles()
        {
            // Clockwise winding so the ear-clipping triangulator finds convex vertices.
            var contour = BuildContour(AreaTypes.RC_WALKABLE_AREA,
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(0, 0, 2, 0),
                new ContourVertex(2, 0, 2, 0),
                new ContourVertex(2, 0, 0, 0),
            ]);

            var tris = contour.Triangulate();
            Assert.HasCount(2, tris);
        }

        [TestMethod]
        public void GetContourCenter_AveragesVertices()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(2, 0, 0, 0),
                new ContourVertex(2, 0, 2, 0),
                new ContourVertex(0, 0, 2, 0),
            ]);

            var center = contour.GetContourCenter(Vector3.Zero, 1f, 1f);
            Assert.AreEqual(1, center.X);
            Assert.AreEqual(1, center.Z);
        }

        [TestMethod]
        public void GetContourCenter_NoVertices_ReturnsZero()
        {
            var contour = new Contour(0, AreaTypes.RC_UNDEFINED, [], []);
            var center = contour.GetContourCenter(Vector3.Zero, 1f, 1f);
            Assert.AreEqual(Vector3.Zero, center);
            Assert.IsFalse(contour.HasVertices());
        }

        [TestMethod]
        public void Merge_CombinesBothContours()
        {
            var a = BuildContour(AreaTypes.RC_UNDEFINED,
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(1, 0, 0, 0),
                new ContourVertex(1, 0, 1, 0),
                new ContourVertex(0, 0, 1, 0),
            ]);
            var b = BuildContour(AreaTypes.RC_UNDEFINED,
            [
                new ContourVertex(5, 0, 5, 0),
                new ContourVertex(6, 0, 5, 0),
                new ContourVertex(5, 0, 6, 0),
            ]);

            a.Merge(0, b, 0);

            // a contributes nVertices+1 entries, b contributes nVertices+1 entries.
            Assert.AreEqual(9, a.GetVertexCount());
        }

        [TestMethod]
        public void ClearVertices_ResetsCount()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
                [new ContourVertex(0, 0, 0, 0), new ContourVertex(1, 0, 0, 0)]);

            contour.ClearVertices();

            Assert.IsFalse(contour.HasVertices());
            Assert.AreEqual(0, contour.GetVertexCount());
        }

        [TestMethod]
        public void FindLeftMostVertex_PicksLowestThenLowestZ()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
            [
                new ContourVertex(3, 0, 3, 0),
                new ContourVertex(1, 0, 4, 0),
                new ContourVertex(1, 0, 2, 0),
                new ContourVertex(5, 0, 5, 0),
            ]);

            Contour.FindLeftMostVertex(contour, out int minx, out int minz, out int leftmost);

            Assert.AreEqual(1, minx);
            Assert.AreEqual(2, minz);
            Assert.AreEqual(2, leftmost);
        }

        [TestMethod]
        public void FindLeftMostVertex_NullContour_ReturnsMinusOne()
        {
            Contour.FindLeftMostVertex(null, out int minx, out int minz, out int leftmost);

            Assert.AreEqual(-1, minx);
            Assert.AreEqual(-1, minz);
            Assert.AreEqual(-1, leftmost);
        }

        [TestMethod]
        public void IntersectSegCountour_CrossingSegment_ReturnsTrue()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(2, 0, 0, 0),
                new ContourVertex(2, 0, 2, 0),
                new ContourVertex(0, 0, 2, 0),
            ]);

            // A vertical segment at x=1 crossing the top and bottom edges.
            var d0 = new ContourVertex(1, 0, -1, 0);
            var d1 = new ContourVertex(1, 0, 3, 0);

            Assert.IsTrue(contour.IntersectSegCountour(d0, d1, 1));
        }

        [TestMethod]
        public void IntersectSegCountour_DistantSegment_ReturnsFalse()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(2, 0, 0, 0),
                new ContourVertex(2, 0, 2, 0),
                new ContourVertex(0, 0, 2, 0),
            ]);

            var d0 = new ContourVertex(5, 0, 5, 0);
            var d1 = new ContourVertex(6, 0, 6, 0);

            Assert.IsFalse(contour.IntersectSegCountour(d0, d1, 0));
        }

        [TestMethod]
        public void RemoveBorderSize_ShiftsVertices()
        {
            // Distinct raw and simplified arrays so each collection is shifted exactly once.
            var contour = new Contour(0, AreaTypes.RC_UNDEFINED,
                [new ContourVertex(3, 0, 4, 0), new ContourVertex(5, 0, 6, 0)],
                [new ContourVertex(3, 0, 4, 0), new ContourVertex(5, 0, 6, 0)]);

            contour.RemoveBorderSize(2);

            Assert.AreEqual(1, contour.GetVertex(0).X);
            Assert.AreEqual(2, contour.GetVertex(0).Z);
            Assert.AreEqual(3, contour.GetRawVertex(1).X);
        }

        [TestMethod]
        public void RemoveBorderSize_NonPositive_IsNoOp()
        {
            var contour = BuildContour(AreaTypes.RC_UNDEFINED,
                [new ContourVertex(3, 0, 4, 0), new ContourVertex(5, 0, 6, 0)]);

            contour.RemoveBorderSize(0);

            Assert.AreEqual(3, contour.GetVertex(0).X);
            Assert.AreEqual(4, contour.GetVertex(0).Z);
        }

        [TestMethod]
        public void ToString_ReportsRegionAreaAndCounts()
        {
            var contour = new Contour(7, AreaTypes.RC_WALKABLE_AREA,
                [new ContourVertex(0, 0, 0, 0)], [new ContourVertex(0, 0, 0, 0)]);

            Assert.Contains("Region Id: 7", contour.ToString());
            Assert.Contains("Simplified Verts: 1", contour.ToString());
        }
    }
}