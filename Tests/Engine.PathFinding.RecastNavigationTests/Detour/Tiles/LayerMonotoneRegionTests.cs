using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Tiles;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Tiles
{
    [TestClass]
    public sealed class LayerMonotoneRegionTests
    {
        [TestMethod]
        public void Constructor_InitializesDefaults()
        {
            var reg = new LayerMonotoneRegion();

            Assert.AreEqual(0, reg.AreaId);
            Assert.AreEqual(AreaTypes.RC_NULL_AREA, reg.Area);
            Assert.AreEqual(LayerMonotoneRegion.NULL_ID, reg.RegId);
        }

        [TestMethod]
        public void AddUniqueLast_AppendsAndSkipsDuplicates()
        {
            var reg = new LayerMonotoneRegion();

            reg.AddUniqueLast(3);
            reg.AddUniqueLast(3);
            reg.AddUniqueLast(5);

            // ToString lists all neighbor slots, padded with zeros.
            Assert.Contains("Neighbors: 3,5,0", reg.ToString());
        }

        [TestMethod]
        public void InitializeIds_AssignsSequentialIds()
        {
            LayerMonotoneRegion[] regs = [new(), new(), new()];

            LayerMonotoneRegion.InitializeIds(regs, 3);

            Assert.AreEqual(0, regs[0].RegId);
            Assert.AreEqual(1, regs[1].RegId);
            Assert.AreEqual(2, regs[2].RegId);
        }

        [TestMethod]
        public void Merge_SameAreaMergesNeighbouringRegions()
        {
            LayerMonotoneRegion[] regs = [new(), new()];
            LayerMonotoneRegion.InitializeIds(regs, 2);
            regs[0].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[1].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[1].AreaId = 5;
            regs[0].AddUniqueLast(1);
            regs[1].AddUniqueLast(0);

            LayerMonotoneRegion.Merge(regs, 2);

            Assert.AreEqual(1, regs[0].RegId);
            Assert.AreEqual(1, regs[1].RegId);
        }

        [TestMethod]
        public void Merge_DifferentAreas_KeepsRegionsApart()
        {
            LayerMonotoneRegion[] regs = [new(), new()];
            LayerMonotoneRegion.InitializeIds(regs, 2);
            regs[0].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[1].Area = AreaTypes.RC_UNDEFINED;
            regs[0].AddUniqueLast(1);
            regs[1].AddUniqueLast(0);

            LayerMonotoneRegion.Merge(regs, 2);

            Assert.AreEqual(0, regs[0].RegId);
            Assert.AreEqual(1, regs[1].RegId);
        }

        [TestMethod]
        public void Merge_AmbiguousConnections_KeepsRegionsApart()
        {
            // Region 0 touches both region 1 and region 2, which share the same id,
            // so the connection count is not exactly one and no merge happens.
            LayerMonotoneRegion[] regs = [new(), new(), new()];
            LayerMonotoneRegion.InitializeIds(regs, 3);
            regs[2].RegId = 1;
            regs[0].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[1].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[2].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[1].AreaId = 5;
            regs[2].AreaId = 3;
            regs[0].AddUniqueLast(1);
            regs[0].AddUniqueLast(2);

            LayerMonotoneRegion.Merge(regs, 3);

            Assert.AreEqual(0, regs[0].RegId);
            Assert.AreEqual(1, regs[1].RegId);
            Assert.AreEqual(1, regs[2].RegId);
        }

        [TestMethod]
        public void Merge_PicksTheLargestAreaNeighbour()
        {
            LayerMonotoneRegion[] regs = [new(), new(), new()];
            LayerMonotoneRegion.InitializeIds(regs, 3);
            regs[0].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[1].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[2].Area = AreaTypes.RC_WALKABLE_AREA;
            regs[1].AreaId = 5;
            regs[2].AreaId = 3;
            regs[0].AddUniqueLast(1);
            regs[0].AddUniqueLast(2);

            LayerMonotoneRegion.Merge(regs, 3);

            // Region 0 merges into region 1 (larger area id); region 2 stays separate.
            Assert.AreEqual(1, regs[0].RegId);
            Assert.AreEqual(1, regs[1].RegId);
            Assert.AreEqual(2, regs[2].RegId);
        }

        [TestMethod]
        public void Merge_SingleRegion_NoMerge()
        {
            LayerMonotoneRegion[] regs = [new() { Area = AreaTypes.RC_WALKABLE_AREA }];

            LayerMonotoneRegion.Merge(regs, 1);

            Assert.AreEqual(LayerMonotoneRegion.NULL_ID, regs[0].RegId);
        }

        [TestMethod]
        public void ToString_ConstructorListsNeighbors()
        {
            var reg = new LayerMonotoneRegion { AreaId = 7, Area = AreaTypes.RC_WALKABLE_AREA };
            reg.AddUniqueLast(1);
            reg.AddUniqueLast(2);

            string text = reg.ToString();

            Assert.Contains("AreaId: 7", text);
            Assert.Contains("Area: RC_WALKABLE_AREA", text);
            Assert.Contains("Neighbors: 1,2,0", text);
        }

        [TestMethod]
        public void ToString_DefaultStruct_ReportsEmptyNeighbors()
        {
            var reg = default(LayerMonotoneRegion);

            Assert.Contains("Neighbors: empty", reg.ToString());
        }
    }
}