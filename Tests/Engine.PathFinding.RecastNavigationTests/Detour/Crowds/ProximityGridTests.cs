using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class ProximityGridTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void Constructor_SetsCellSize()
        {
            var grid = new ProximityGrid<string>(8, 2f);
            Assert.AreEqual(2f, grid.GetCellSize());
        }

        [TestMethod()]
        public void AddItem_ExpandsBounds()
        {
            var grid = new ProximityGrid<string>(8, 1f);
            grid.AddItem("a", new Vector3(0f, 0f, 0f), 0.5f);
            grid.AddItem("b", new Vector3(4f, 0f, 4f), 0.5f);

            var bounds = grid.GetBounds();
            Assert.IsLessThanOrEqualTo(-0.5f, bounds.Left);
            Assert.IsGreaterThanOrEqualTo(4.5f, bounds.Right);
        }

        [TestMethod()]
        public void QueryItems_FindsNearbyOnly()
        {
            var grid = new ProximityGrid<string>(16, 1f);
            grid.AddItem("a", new Vector3(0f, 0f, 0f), 0.5f);
            grid.AddItem("b", new Vector3(10f, 0f, 10f), 0.5f);

            var near = grid.QueryItems(new Vector3(0f, 0f, 0f), 2f).ToList();
            Assert.Contains("a", near);
            Assert.DoesNotContain("b", near);
        }

        [TestMethod()]
        public void QueryItems_OutItems_ReturnsGridItems()
        {
            var grid = new ProximityGrid<string>(16, 1f);
            grid.AddItem("a", new Vector3(0f, 0f, 0f), 0.5f);

            var result = grid.QueryItems(new Vector3(0f, 0f, 0f), 2f, out var items).ToList();
            Assert.HasCount(1, result);
            Assert.HasCount(1, items);
            Assert.AreEqual("a", items.First().Item);
        }

        [TestMethod()]
        public void QueryItems_List_Overload()
        {
            var grid = new ProximityGrid<string>(16, 1f);
            grid.AddItem("a", new Vector3(0f, 0f, 0f), 0.5f);

            var list = new List<ProximityGridItem<string>>();
            grid.QueryItems(new Vector3(0f, 0f, 0f), 2f, list);
            Assert.HasCount(1, list);
            Assert.AreEqual("a", list[0].Item);
        }

        [TestMethod()]
        public void GetItemCountAt_CountsItemsInCell()
        {
            var grid = new ProximityGrid<string>(16, 1f);
            grid.AddItem("a", new Vector3(0f, 0f, 0f), 0.5f);
            grid.AddItem("b", new Vector3(0f, 0f, 0f), 0.5f);

            Assert.IsGreaterThan(0, grid.GetItemCountAt(0, 0));
        }

        [TestMethod()]
        public void Clear_ResetsGrid()
        {
            var grid = new ProximityGrid<string>(16, 1f);
            grid.AddItem("a", new Vector3(0f, 0f, 0f), 0.5f);
            grid.Clear();

            Assert.IsEmpty(grid.QueryItems(new Vector3(0f, 0f, 0f), 2f));
            Assert.AreEqual(0, grid.GetItemCountAt(0, 0));
            Assert.AreEqual(float.MaxValue, grid.GetBounds().Left);
        }
    }
}