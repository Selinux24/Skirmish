using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFindingTests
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
    }
}