using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for LayerRegion unit tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class LayerRegionTests
    {
        [TestMethod]
        public void Default_HasExpectedDefaults()
        {
            var region = LayerRegion.Default;

            Assert.AreEqual(0, region.NLayers);
            Assert.AreEqual(0, region.NNeis);
            Assert.AreEqual(int.MaxValue, region.YMin);
            Assert.AreEqual(int.MinValue, region.YMax);
            Assert.AreEqual(0xff, region.LayerId);
            Assert.IsFalse(region.IsBase);
            Assert.HasCount(LayerRegion.MaxLayers, region.Layers);
            Assert.HasCount(LayerRegion.MaxNeighbors, region.Neis);
        }

        [TestMethod]
        public void AddUniqueLayer_AddsNewLayers()
        {
            var region = new LayerRegion
            {
                Layers = new int[LayerRegion.MaxLayers],
                Neis = new int[LayerRegion.MaxNeighbors],
            };

            Assert.IsTrue(region.AddUniqueLayer(5));
            Assert.IsTrue(region.AddUniqueLayer(7));

            Assert.AreEqual(2, region.NLayers);
            Assert.AreEqual(5, region.Layers[0]);
            Assert.AreEqual(7, region.Layers[1]);
        }

        [TestMethod]
        public void AddUniqueLayer_DuplicateReturnsTrue()
        {
            var region = new LayerRegion
            {
                Layers = new int[LayerRegion.MaxLayers],
                Neis = new int[LayerRegion.MaxNeighbors],
            };

            region.AddUniqueLayer(5);

            Assert.IsTrue(region.AddUniqueLayer(5));
            Assert.AreEqual(1, region.NLayers);
        }

        [TestMethod]
        public void AddUniqueLayer_FullReturnsFalse()
        {
            var region = new LayerRegion
            {
                Layers = new int[LayerRegion.MaxLayers],
                Neis = new int[LayerRegion.MaxNeighbors],
                NLayers = LayerRegion.MaxLayers
            };

            Assert.IsFalse(region.AddUniqueLayer(9));
            Assert.AreEqual(LayerRegion.MaxLayers, region.NLayers);
        }

        [TestMethod]
        public void ContainsLayer_ChecksPresence()
        {
            var region = new LayerRegion
            {
                Layers = [1, 2, 3],
                Neis = new int[LayerRegion.MaxNeighbors],
                NLayers = 3
            };

            Assert.IsTrue(region.ContainsLayer(2));
            Assert.IsFalse(region.ContainsLayer(9));
        }

        [TestMethod]
        public void ContainsLayer_NullLayersReturnsFalse()
        {
            var region = new LayerRegion
            {
                Layers = null,
                Neis = new int[LayerRegion.MaxNeighbors],
            };

            Assert.IsFalse(region.ContainsLayer(1));
        }

        [TestMethod]
        public void AddUniqueNei_AddsUniqueAndSkipsDuplicate()
        {
            var region = new LayerRegion
            {
                Layers = new int[LayerRegion.MaxLayers],
                Neis = new int[LayerRegion.MaxNeighbors],
            };

            Assert.IsTrue(region.AddUniqueNei(4));
            Assert.IsTrue(region.AddUniqueNei(4));

            Assert.AreEqual(1, region.NNeis);
            Assert.AreEqual(4, region.Neis[0]);
        }

        [TestMethod]
        public void AddUniqueNei_FullReturnsFalse()
        {
            var region = new LayerRegion
            {
                Layers = new int[LayerRegion.MaxLayers],
                Neis = new int[LayerRegion.MaxNeighbors],
                NNeis = LayerRegion.MaxNeighbors
            };

            Assert.IsFalse(region.AddUniqueNei(9));
            Assert.AreEqual(LayerRegion.MaxNeighbors, region.NNeis);
        }

        [TestMethod]
        public void ContainsNei_ChecksPresence()
        {
            var region = new LayerRegion
            {
                Layers = new int[LayerRegion.MaxLayers],
                Neis = [3, 4],
                NNeis = 2
            };

            Assert.IsTrue(region.ContainsNei(3));
            Assert.IsFalse(region.ContainsNei(8));
        }

        [TestMethod]
        public void Merge_AddsLayersAndExpandsRange()
        {
            var region = new LayerRegion
            {
                Layers = new int[LayerRegion.MaxLayers],
                Neis = new int[LayerRegion.MaxNeighbors],
                YMin = 10,
                YMax = 20
            };

            var other = new LayerRegion
            {
                Layers = [1, 2],
                Neis = new int[LayerRegion.MaxNeighbors],
                NLayers = 2,
                YMin = 5,
                YMax = 30
            };

            Assert.IsTrue(region.Merge(other));
            Assert.AreEqual(2, region.NLayers);
            Assert.AreEqual(5, region.YMin);
            Assert.AreEqual(30, region.YMax);
        }

        [TestMethod]
        public void Merge_FailsWhenRegionFull()
        {
            var region = new LayerRegion
            {
                Layers = new int[LayerRegion.MaxLayers],
                Neis = new int[LayerRegion.MaxNeighbors],
                NLayers = LayerRegion.MaxLayers
            };

            var other = new LayerRegion
            {
                Layers = [1],
                Neis = new int[LayerRegion.MaxNeighbors],
                NLayers = 1
            };

            Assert.IsFalse(region.Merge(other));
        }

        [TestMethod]
        public void GetHeightRange_ComputesSpan()
        {
            var r1 = new LayerRegion { YMin = 5, YMax = 10 };
            var r2 = new LayerRegion { YMin = 2, YMax = 20 };

            Assert.AreEqual(18, LayerRegion.GetHeightRange(r1, r2));
        }

        [TestMethod]
        public void ToString_Formats()
        {
            var region = new LayerRegion
            {
                LayerId = 3,
                NLayers = 2,
                NNeis = 1,
                IsBase = true,
            };

            Assert.AreEqual("Id: 3; Layers: 2; Neighbors: 1; Base: True", region.ToString());
        }
    }
}