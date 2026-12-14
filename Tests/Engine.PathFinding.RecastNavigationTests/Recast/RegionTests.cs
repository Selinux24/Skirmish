using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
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

        [TestMethod]
        public void InitializeRegionList_CreatesSequentialIds()
        {
            var regions = Region.InitializeRegionList(3);

            Assert.HasCount(3, regions);
            Assert.AreEqual(0, regions[0].Id);
            Assert.AreEqual(1, regions[1].Id);
            Assert.AreEqual(2, regions[2].Id);
        }

        [TestMethod]
        public void ResetIds_ZeroesAllIds()
        {
            var regions = Region.InitializeRegionList(3);
            regions[0].Id = 5;
            regions[1].Id = 7;

            Region.ResetIds(regions);

            Assert.AreEqual(0, regions[0].Id);
            Assert.AreEqual(0, regions[1].Id);
            Assert.AreEqual(0, regions[2].Id);
        }

        [TestMethod]
        public void RemoveSmallRegions_ClearsSmallRegionIds()
        {
            var regions = new List<Region>
            {
                new(1) { SpanCount = 2 },
                new(1) { SpanCount = 2 },
                new(2) { SpanCount = 10 },
            };

            Region.RemoveSmallRegions(regions, 5);

            Assert.AreEqual(0, regions[0].Id);
            Assert.AreEqual(0, regions[1].Id);
            Assert.AreEqual(2, regions[2].Id);
        }

        [TestMethod]
        public void RemoveSmallestRegions_KillsConnectedSmallCluster()
        {
            var regions = new List<Region>
            {
                new(0),
                new(1) { SpanCount = 2 },
                new(2) { SpanCount = 2 },
            };
            regions[1].AddConnections([2]);
            regions[2].AddConnections([1]);

            Region.RemoveSmallestRegions(regions, 10);

            Assert.AreEqual(0, regions[1].Id);
            Assert.AreEqual(0, regions[2].Id);
            Assert.AreEqual(0, regions[1].SpanCount);
        }

        [TestMethod]
        public void CompressRegionIds_ReassignsSequentially()
        {
            var regions = new List<Region>
            {
                new(5),
                new(5),
                new(7),
                new(0),
            };

            int last = Region.CompressRegionIds(regions);

            Assert.AreEqual(2, last);
            Assert.AreEqual(1, regions[0].Id);
            Assert.AreEqual(1, regions[1].Id);
            Assert.AreEqual(2, regions[2].Id);
            Assert.AreEqual(0, regions[3].Id);
        }

        [TestMethod]
        public void MergeMonotoneRegions_MergesConnectedRegion()
        {
            var regions = new List<Region>
            {
                new(0),
                new(0),
                new(0),
            };
            regions[1].AddConnections([2]);
            regions[2].AddConnections([1]);

            Region.MergeMonotoneRegions(regions);

            Assert.AreEqual(1, regions[1].Id);
            Assert.AreEqual(1, regions[2].Id);
        }

        [TestMethod]
        public void UpdateOverlappingRegionFloors_AddsBothDirections()
        {
            var regions = new List<Region>
            {
                new(0),
                new(1),
                new(2),
                new(3),
            };

            Region.UpdateOverlappingRegionFloors(regions, [1, 2, 3]);

            Assert.AreEqual(2, regions[1].GetFloorCount());
            Assert.AreEqual(2, regions[2].GetFloorCount());
            Assert.AreEqual(2, regions[3].GetFloorCount());
            Assert.IsTrue(regions[1].OverlapWithNeighbour(2));
        }

        [TestMethod]
        public void CanMergeWithRegion_SameAreaSingleConnection()
        {
            var a = new Region(1);
            var b = new Region(2);
            a.AddConnections([2]);

            Assert.IsTrue(a.CanMergeWithRegion(b));
        }

        [TestMethod]
        public void CanMergeWithRegion_DifferentArea_False()
        {
            var a = new Region(1) { AreaType = AreaTypes.RC_WALKABLE_AREA };
            var b = new Region(2) { AreaType = AreaTypes.RC_NULL_AREA };
            a.AddConnections([2]);

            Assert.IsFalse(a.CanMergeWithRegion(b));
        }

        [TestMethod]
        public void CanMergeWithRegion_Floor_False()
        {
            var a = new Region(1);
            var b = new Region(2);
            a.AddConnections([2]);
            a.AddUniqueFloorRegion(2);

            Assert.IsFalse(a.CanMergeWithRegion(b));
        }

        [TestMethod]
        public void Merge_ConcatenatesNeighbours()
        {
            var a = new Region(1);
            var b = new Region(2);
            a.AddConnections([2, 3]);
            b.AddConnections([1, 4]);
            b.SpanCount = 6;

            Assert.IsTrue(a.Merge(b));

            Assert.DoesNotContain(2, a.GetConnections());
            Assert.DoesNotContain(1, a.GetConnections());
            Assert.Contains(3, a.GetConnections());
            Assert.Contains(4, a.GetConnections());
            Assert.AreEqual(6, a.SpanCount);
            Assert.AreEqual(0, b.SpanCount);
            Assert.AreEqual(0, b.GetConnectionCount());
        }

        [TestMethod]
        public void Merge_NotConnected_False()
        {
            var a = new Region(1);
            var b = new Region(3);
            a.AddConnections([2]);
            b.AddConnections([4]);

            Assert.IsFalse(a.Merge(b));
        }

        [TestMethod]
        public void AddUniqueConnection_Deduplicates()
        {
            var region = new Region(1);

            region.AddUniqueConnection(5);
            region.AddUniqueConnection(5);

            Assert.AreEqual(1, region.GetConnectionCount());
            Assert.AreEqual(5, region.GetConnections()[0]);
        }

        [TestMethod]
        public void AddConnections_RemovesAdjacentDuplicates()
        {
            var region = new Region(1);

            region.AddConnections([1, 2, 1]);

            Assert.AreEqual(2, region.GetConnectionCount());
            Assert.AreSequenceEqual([1, 2], region.GetConnections());
        }

        [TestMethod]
        public void IsRegionConnectedToBorder_ChecksNullId()
        {
            var region = new Region(1);

            Assert.IsFalse(region.IsRegionConnectedToBorder());

            region.AddUniqueConnection(0);

            Assert.IsTrue(region.IsRegionConnectedToBorder());
        }

        [TestMethod]
        public void ReplaceNeighbour_UpdatesConnectionsAndFloors()
        {
            var region = new Region(1);
            region.AddConnections([1, 2]);
            region.AddUniqueFloorRegion(1);

            region.ReplaceNeighbour(1, 9);

            Assert.AreSequenceEqual([9, 2], region.GetConnections());
            Assert.AreSequenceEqual([9], region.GetFloors());
        }

        [TestMethod]
        public void AddUniqueFloorRegion_Deduplicates()
        {
            var region = new Region(1);

            region.AddUniqueFloorRegion(3);
            region.AddUniqueFloorRegion(3);

            Assert.AreEqual(1, region.GetFloorCount());
            Assert.IsTrue(region.OverlapWithNeighbour(3));
            Assert.IsFalse(region.OverlapWithNeighbour(4));
        }

        [TestMethod]
        public void Getters_ReturnListsAndCounts()
        {
            var region = new Region(1);
            region.AddConnections([7, 8]);
            region.AddUniqueFloorRegion(4);

            Assert.AreEqual(2, region.GetConnectionCount());
            Assert.AreEqual(1, region.GetFloorCount());
            Assert.AreSequenceEqual([7, 8], region.GetConnections());
            Assert.AreSequenceEqual([4], region.GetFloors());
        }

        [TestMethod]
        public void MergeFloors_MergesFloorsAndBounds()
        {
            var current = new Region(1) { YMin = 10, YMax = 20, SpanCount = 5 };
            var other = new Region(2) { YMin = 2, YMax = 30, SpanCount = 4, ConnectsToBorder = true };
            other.AddUniqueFloorRegion(3);

            current.MergeFloors(other);

            Assert.AreEqual(2, current.YMin);
            Assert.AreEqual(30, current.YMax);
            Assert.AreEqual(9, current.SpanCount);
            Assert.AreEqual(0, other.SpanCount);
            Assert.IsTrue(current.ConnectsToBorder);
            Assert.AreEqual(1, current.GetFloorCount());
        }

        [TestMethod]
        public void MergeFloors_Null_Returns()
        {
            var current = new Region(1) { SpanCount = 5 };

            current.MergeFloors(null);

            Assert.AreEqual(5, current.SpanCount);
            Assert.AreEqual(0, current.GetFloorCount());
        }

        [TestMethod]
        public void MergeSmallRegionsToNeighbours_MergesSmallIntoLarger()
        {
            var regions = new List<Region>
            {
                new(0),
                new(1) { SpanCount = 2 },
                new(2) { SpanCount = 10 },
            };
            regions[1].AddConnections([2]);
            regions[2].AddConnections([1]);

            Region.MergeSmallRegionsToNeighbours(regions, 5);

            Assert.AreEqual(0, regions[1].SpanCount);
            Assert.AreEqual(12, regions[2].SpanCount);
        }

        [TestMethod]
        public void RemapRegions_ReplacesWithRegionIds()
        {
            var regions = new List<Region>
            {
                new(0),
                new(5),
                new(7),
            };
            int[] srcReg = [1, 2];

            Region.RemapRegions(regions, srcReg, 2);

            Assert.AreEqual(5, srcReg[0]);
            Assert.AreEqual(7, srcReg[1]);
        }
    }
}