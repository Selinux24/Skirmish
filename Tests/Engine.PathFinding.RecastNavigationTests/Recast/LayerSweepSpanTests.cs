using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for LayerSweepSpan unit tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class LayerSweepSpanTests
    {
        private const int NullNei = 0xff;

        [TestMethod]
        public void Empty_HasExpectedDefaults()
        {
            var span = LayerSweepSpan.Empty;

            Assert.AreEqual(-1, span.RegId);
            Assert.AreEqual(0, span.SampleCount);
            Assert.AreEqual(NullNei, span.NeiRegId);
        }

        [TestMethod]
        public void ToString_EmptyReturnsEmpty()
        {
            Assert.AreEqual("Empty", LayerSweepSpan.Empty.ToString());
        }

        [TestMethod]
        public void ToString_NonEmptyFormats()
        {
            var span = new LayerSweepSpan
            {
                RegId = 2,
                SampleCount = 5,
                NeiRegId = 1,
            };

            Assert.AreEqual("Region Id: 2; Samples: 5; Neighbor Id: 1;", span.ToString());
        }

        [TestMethod]
        public void CreateUniqueIds_NewRegionGetsSequentialId()
        {
            var sweeps = new LayerSweepSpan[]
            {
                new() { NeiRegId = NullNei },
                new() { NeiRegId = NullNei },
            };
            int nRegions = 0;

            bool ok = LayerSweepSpan.CreateUniqueIds(sweeps, 2, [0, 0], ref nRegions);

            Assert.IsTrue(ok);
            Assert.AreEqual(0, sweeps[0].RegId);
            Assert.AreEqual(1, sweeps[1].RegId);
            Assert.AreEqual(2, nRegions);
        }

        [TestMethod]
        public void CreateUniqueIds_MergesWithNeighbor()
        {
            var sweeps = new LayerSweepSpan[]
            {
                new() { SampleCount = 3, NeiRegId = NullNei },
                new() { SampleCount = 3, NeiRegId = 0 },
            };
            int nRegions = 0;
            int[] samples = [3, 0];

            bool ok = LayerSweepSpan.CreateUniqueIds(sweeps, 2, samples, ref nRegions);

            Assert.IsTrue(ok);
            Assert.AreEqual(0, sweeps[0].RegId);
            Assert.AreEqual(0, sweeps[1].RegId);
            Assert.AreEqual(1, nRegions);
        }

        [TestMethod]
        public void CreateUniqueIds_OverflowReturnsFalse()
        {
            var sweeps = new LayerSweepSpan[]
            {
                new() { NeiRegId = NullNei },
            };
            int nRegions = NullNei;

            bool ok = LayerSweepSpan.CreateUniqueIds(sweeps, 1, [0], ref nRegions);

            Assert.IsFalse(ok);
        }

        [TestMethod]
        public void Update_SetsNeighborAndCounts()
        {
            var span = new LayerSweepSpan();
            int[] samples = [0, 0];

            span.Update(0, samples);
            Assert.AreEqual(0, span.NeiRegId);
            Assert.AreEqual(1, span.SampleCount);
            Assert.AreEqual(1, samples[0]);

            span.Update(0, samples);
            Assert.AreEqual(2, span.SampleCount);
            Assert.AreEqual(2, samples[0]);
        }

        [TestMethod]
        public void Update_DifferentRegionInvalidatesNeighbor()
        {
            var span = new LayerSweepSpan
            {
                SampleCount = 1,
                NeiRegId = 0,
            };
            int[] samples = [0, 0];

            span.Update(1, samples);

            Assert.AreEqual(NullNei, span.NeiRegId);
            Assert.AreEqual(1, span.SampleCount);
            Assert.AreEqual(0, samples[1]);
        }

        [TestMethod]
        public void Reset_ClearsState()
        {
            var span = new LayerSweepSpan
            {
                RegId = 5,
                SampleCount = 3,
                NeiRegId = 2,
            };

            span.Reset();

            Assert.AreEqual(0, span.SampleCount);
            Assert.AreEqual(NullNei, span.NeiRegId);
            Assert.AreEqual(5, span.RegId);
        }
    }
}