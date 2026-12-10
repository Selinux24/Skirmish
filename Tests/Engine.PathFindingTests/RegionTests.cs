using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Region tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class RegionTests
    {
        /// <summary>
        /// Regression for Region.GetOverlappingRegionCount.
        /// The overlap-count helper was refactored from the LINQ id-collection to a
        /// simple ForEach counter. The behaviour is identical, but this pins the
        /// contract: the count equals the number of regions flagged Overlap=true.
        /// </summary>
        [TestMethod]
        public void GetOverlappingRegionCount_CountsOverlapRegions()
        {
            // Arrange: a region list with a mix of overlapping and non-overlapping regions.
            var regions = new List<Region>
            {
                new(1) { Overlap = true },
                new(2) { Overlap = false },
                new(3) { Overlap = true },
                new(4) { Overlap = false },
                new(5) { Overlap = true },
            };

            // Act
            int overlapCount = Region.GetOverlappingRegionCount(regions);

            // Assert: the count equals the number of overlapping regions (3).
            Assert.AreEqual(3, overlapCount, "Overlap count must equal the number of Overlap=true regions");
        }

        /// <summary>
        /// Regression for Region.GetOverlappingRegionCount.
        /// Asserts that regions without the Overlap flag are excluded entirely, so the
        /// count is zero when every region is non-overlapping.
        /// </summary>
        [TestMethod]
        public void GetOverlappingRegionCount_ExcludesNonOverlapRegions()
        {
            // Arrange: a region list where every region is non-overlapping.
            var regions = new List<Region>
            {
                new(10) { Overlap = false },
                new(20) { Overlap = false },
                new(30) { Overlap = false },
            };

            // Act
            int overlapCount = Region.GetOverlappingRegionCount(regions);

            // Assert: no overlapping regions are counted (count = 0).
            Assert.AreEqual(0, overlapCount, "Non-overlapping regions must yield a count of zero");
        }
    }
}