using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests for query filters
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class QueryFilterTests
    {
        [TestMethod()]
        public void BasicQueryFilterDefaults()
        {
            var filter = new BasicQueryFilter();

            Assert.AreEqual(int.MaxValue, filter.GetIncludeFlags());
            Assert.AreEqual(0, filter.GetExcludeFlags());
            Assert.AreEqual(1, filter.GetDefaultWalkableAreaType());
            Assert.AreEqual(1f, filter.GetAreaCost(1));
        }

        [TestMethod()]
        public void PassFilterWithDefaultFlags()
        {
            var filter = new BasicQueryFilter();

            Assert.IsTrue(filter.PassFilter(1));
            Assert.IsFalse(filter.PassFilter(0));
        }

        [TestMethod()]
        public void PassFilterWithConfiguredFlags()
        {
            var filter = new BasicQueryFilter();
            filter.SetIncludeFlags((int)TestAreaFlag.Walkable);
            filter.SetExcludeFlags((int)TestAreaFlag.Blocked);

            Assert.IsTrue(filter.PassFilter((int)TestAreaFlag.Walkable));
            Assert.IsFalse(filter.PassFilter((int)TestAreaFlag.Blocked));
            Assert.IsFalse(filter.PassFilter((int)TestAreaFlag.None));
        }

        [TestMethod()]
        public void PassFilterGeneric()
        {
            var filter = new BasicQueryFilter();

            Assert.IsTrue(filter.PassFilter(TestAreaFlag.Walkable));
            Assert.IsFalse(filter.PassFilter(TestAreaFlag.None));
        }

        [TestMethod()]
        public void FlagsGenericAccessors()
        {
            var filter = new BasicQueryFilter();
            filter.SetIncludeFlags(TestAreaFlag.Walkable);
            filter.SetExcludeFlags(TestAreaFlag.Blocked);

            Assert.AreEqual(TestAreaFlag.Walkable, filter.GetIncludeFlags<TestAreaFlag>());
            Assert.AreEqual(TestAreaFlag.Blocked, filter.GetExcludeFlags<TestAreaFlag>());
            Assert.AreEqual(TestAreaType.Ground, filter.GetDefaultWalkableAreaType<TestAreaType>());
        }

        [TestMethod()]
        public void AreaCosts()
        {
            var filter = new BasicQueryFilter();

            Assert.AreEqual(1f, filter.GetAreaCost(2));

            filter.SetAreaCost(2, 3.5f);
            Assert.AreEqual(3.5f, filter.GetAreaCost(2));

            filter.SetAreaCost(2, 7f);
            Assert.AreEqual(7f, filter.GetAreaCost(2));

            filter.ClearCosts();
            Assert.AreEqual(1f, filter.GetAreaCost(2));
        }

        [TestMethod()]
        public void AreaCostsGeneric()
        {
            var filter = new BasicQueryFilter();

            filter.SetAreaCost(TestAreaType.Water, 2f);
            Assert.AreEqual(2f, filter.GetAreaCost(TestAreaType.Water));
            Assert.AreEqual(2f, filter.GetAreaCost((int)TestAreaType.Water));
        }

        [TestMethod()]
        public void EvaluateArea()
        {
            var filter = new BasicQueryFilter();

            Assert.AreEqual(0, filter.EvaluateArea(0));
            Assert.AreEqual(1, filter.EvaluateArea((int)TestAreaType.Ground));
        }

        [TestMethod()]
        public void EvaluateAreaGeneric()
        {
            var filter = new BasicQueryFilter();

            Assert.AreEqual(TestAction.None, filter.EvaluateArea<TestAreaType, TestAction>(TestAreaType.Ground));
        }

        [TestMethod()]
        public void FilterIsIndependent()
        {
            var f1 = new BasicQueryFilter();
            var f2 = new BasicQueryFilter();

            f1.SetAreaCost(1, 5f);

            Assert.AreEqual(1f, f2.GetAreaCost(1));
            Assert.AreEqual(5f, f1.GetAreaCost(1));
        }
    }
}