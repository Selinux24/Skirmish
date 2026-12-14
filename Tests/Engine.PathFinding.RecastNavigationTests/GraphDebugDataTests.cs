using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// GraphDebugData tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class GraphDebugDataTests
    {
        private static GraphDebugDataCollection MakeCollection(string name) =>
            new(name, Topology.LineList, new Dictionary<Color4, Vector3[]> { { Color4.White, [Vector3.Zero] } });

        /// <summary>
        /// The constructor copies the source list; later source changes do not leak.
        /// </summary>
        [TestMethod]
        public void Constructor_CopiesSourceList()
        {
            List<GraphDebugDataCollection> source = [MakeCollection("A"), MakeCollection("B")];
            var data = new GraphDebugData(source);

            source.Add(MakeCollection("C"));

            Assert.HasCount(2, data.GetValues());
        }

        /// <summary>
        /// Values keep name, topology and data.
        /// </summary>
        [TestMethod]
        public void GetValues_PreservesCollectionFields()
        {
            var data = new GraphDebugData([MakeCollection("A")]);

            GraphDebugDataCollection value = data.GetValues().First();

            Assert.AreEqual("A", value.Name);
            Assert.AreEqual(Topology.LineList, value.Topology);
            Assert.IsNull(value.Trace);
            Assert.HasCount(1, value.Data);
        }

        /// <summary>
        /// GetValueByName finds by name and returns the default collection when missing.
        /// </summary>
        [TestMethod]
        public void GetValueByName_FindsExistingAndReturnsDefaultForMissing()
        {
            var data = new GraphDebugData([MakeCollection("A"), MakeCollection("B")]);

            Assert.AreEqual("B", data.GetValueByName("B").Name);
            Assert.IsNull(data.GetValueByName("Missing").Name, "A missing name must yield the default collection");
        }

        /// <summary>
        /// GetValues returns an independent copy.
        /// </summary>
        [TestMethod]
        public void GetValues_ReturnsIndependentCopy()
        {
            var data = new GraphDebugData([MakeCollection("A")]);

            GraphDebugDataCollection[] values = [.. data.GetValues()];
            values[0] = MakeCollection("Changed");

            Assert.AreEqual("A", data.GetValueByName("A").Name);
        }

        /// <summary>
        /// Empty data yields no values and default lookups.
        /// </summary>
        [TestMethod]
        public void EmptyData_HasNoValues()
        {
            var data = new GraphDebugData([]);

            Assert.IsEmpty(data.GetValues());
            Assert.IsNull(data.GetValueByName("A").Name);
        }
    }
}