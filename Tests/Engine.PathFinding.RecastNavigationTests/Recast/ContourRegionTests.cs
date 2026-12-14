using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for ContourRegion unit tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class ContourRegionTests
    {
        [TestMethod]
        public void Defaults_AreEmpty()
        {
            var region = new ContourRegion();

            Assert.IsNull(region.Outline);
            Assert.IsEmpty(region.Holes);
            Assert.AreEqual(0, region.NHoles);
        }

        [TestMethod]
        public void SetOutline_StoresOutline()
        {
            var contour = new Contour(0, AreaTypes.RC_UNDEFINED, [], []);
            var region = new ContourRegion();
            region.SetOutline(contour);

            Assert.AreSame(contour, region.Outline);
        }

        [TestMethod]
        public void SetHoles_StoresHolesAndCount()
        {
            var hole = new ContourHole();
            var holes = new[] { hole };
            var region = new ContourRegion();
            region.SetHoles(holes, 1);

            Assert.AreSame(holes, region.Holes);
            Assert.AreEqual(1, region.NHoles);
        }

        [TestMethod]
        public void MergeRegionHoles_WithNoHoles_IsNoOp()
        {
            var outline = new Contour(0, AreaTypes.RC_UNDEFINED,
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(5, 0, 0, 0),
                new ContourVertex(5, 0, 5, 0),
            ], []);

            var region = new ContourRegion();
            region.SetOutline(outline);
            region.SetHoles([], 0);

            region.MergeRegionHoles();

            Assert.AreSame(outline, region.Outline);
        }

        [TestMethod]
        public void MergeRegionHoles_WithOneHole_Completes()
        {
            // Clockwise outline and a small clockwise hole; geometry lives in the
            // simplified vertices collection that the merge logic reads.
            var outline = new Contour(0, AreaTypes.RC_UNDEFINED, [],
            [
                new ContourVertex(0, 0, 0, 0),
                new ContourVertex(0, 0, 10, 0),
                new ContourVertex(10, 0, 10, 0),
                new ContourVertex(10, 0, 0, 0),
            ]);

            var holeContour = new Contour(1, AreaTypes.RC_UNDEFINED, [],
            [
                new ContourVertex(3, 0, 3, 0),
                new ContourVertex(3, 0, 4, 0),
                new ContourVertex(4, 0, 4, 0),
                new ContourVertex(4, 0, 3, 0),
            ]);

            var hole = new ContourHole();
            hole.SetContour(holeContour);

            var region = new ContourRegion();
            region.SetOutline(outline);
            region.SetHoles([hole], 1);

            region.MergeRegionHoles();

            Assert.AreSame(outline, region.Outline);
        }
    }
}