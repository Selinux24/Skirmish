using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Unit tests for the internal SweepSpan struct.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class SweepSpanTests
    {
        [TestMethod]
        public void Empty_ReturnsDefaults()
        {
            var e = SweepSpan.Empty;

            Assert.AreEqual(0, e.RegId);
            Assert.AreEqual(0, e.SampleCount);
            Assert.AreEqual(0, e.NeiRegId);
        }

        [TestMethod]
        public void Update_WithZeroNeighbor_AssignsRegion()
        {
            var s = new SweepSpan { NeiRegId = 0, SampleCount = 0 };
            int[] samples = new int[4];

            s.Update(2, samples);

            Assert.AreEqual(2, s.NeiRegId);
            Assert.AreEqual(1, s.SampleCount);
            Assert.AreEqual(1, samples[2]);
        }

        [TestMethod]
        public void Update_WithMatchingNeighbor_Increments()
        {
            var s = new SweepSpan { NeiRegId = 3, SampleCount = 1 };
            int[] samples = new int[4];

            s.Update(3, samples);

            Assert.AreEqual(3, s.NeiRegId);
            Assert.AreEqual(2, s.SampleCount);
            Assert.AreEqual(1, samples[3]);
        }

        [TestMethod]
        public void Update_WithMismatchedNeighbor_NullsNeighbor()
        {
            var s = new SweepSpan { NeiRegId = 3, SampleCount = 1 };
            int[] samples = new int[4];

            s.Update(1, samples);

            Assert.AreEqual(-1, s.NeiRegId);
            Assert.AreEqual(1, s.SampleCount);
            Assert.AreEqual(0, samples[1]);
        }

        [TestMethod]
        public void Reset_ClearsCountAndNeighbor()
        {
            var s = new SweepSpan { RegId = 5, SampleCount = 7, NeiRegId = 2 };

            s.Reset();

            Assert.AreEqual(0, s.SampleCount);
            Assert.AreEqual(0, s.NeiRegId);
            Assert.AreEqual(5, s.RegId);
        }

        [TestMethod]
        public void CreateUniqueIds_ReusesAndAssigns()
        {
            int[] samples = new int[3];
            samples[1] = 3;

            var sweeps = new SweepSpan[3];
            sweeps[1] = new SweepSpan { NeiRegId = 1, SampleCount = 3 };
            sweeps[2] = new SweepSpan { NeiRegId = 0, SampleCount = 0 };

            int nRegions = 5;
            SweepSpan.CreateUniqueIds(sweeps, 3, samples, ref nRegions);

            Assert.AreEqual(1, sweeps[1].RegId);
            Assert.AreEqual(5, sweeps[2].RegId);
            Assert.AreEqual(6, nRegions);
        }

        [TestMethod]
        public void ToString_EmptyInstance()
        {
            var s = new SweepSpan();

            Assert.AreEqual("Empty", s.ToString());
        }

        [TestMethod]
        public void ToString_PopulatedInstance()
        {
            var s = new SweepSpan { RegId = 2, SampleCount = 4, NeiRegId = 1 };

            Assert.Contains("Region Id: 2", s.ToString());
            Assert.Contains("Samples: 4", s.ToString());
        }
    }
}