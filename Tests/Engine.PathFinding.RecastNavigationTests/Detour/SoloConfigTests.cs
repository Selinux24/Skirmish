using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public class SoloConfigTests
    {
        /// <summary>
        /// Builds settings and agent with exact binary-friendly cell sizes so the
        /// expected derived values are deterministic.
        /// </summary>
        private static SoloConfig GetDefaultConfig()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 0.5f;
            settings.CellHeight = 0.25f;

            var agent = new GraphAgentType
            {
                Radius = 0.6f,
                Height = 2.0f,
                MaxClimb = 0.9f,
                MaxSlope = 45f,
            };

            var bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(10, 0, 10));

            return SoloConfig.GetConfig(settings, agent, bounds);
        }

        [TestMethod]
        public void GetConfig_MapsAgentAndCellSizes()
        {
            var agent = new GraphAgentType
            {
                Radius = 0.6f,
                Height = 2.0f,
                MaxClimb = 0.9f,
                MaxSlope = 45f,
            };
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 0.5f;
            settings.CellHeight = 0.25f;
            var bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(10, 0, 10));

            SoloConfig cfg = SoloConfig.GetConfig(settings, agent, bounds);

            Assert.AreSame(agent, cfg.Agent);
            Assert.AreEqual(0.5f, cfg.CellSize);
            Assert.AreEqual(0.25f, cfg.CellHeight);
            Assert.AreEqual(45f, cfg.WalkableSlopeAngle);
            Assert.AreEqual(0.5f * 6f, cfg.DetailSampleDist);
            Assert.AreEqual(0.25f * 1.0f, cfg.DetailSampleMaxError);
            Assert.AreEqual(1.3f, cfg.MaxSimplificationError);
            Assert.AreEqual(6, cfg.MaxVertsPerPoly);
            Assert.AreEqual(SamplePartitionTypes.Watershed, cfg.PartitionType);
            Assert.IsFalse(cfg.EnableDebugInfo);
        }

        [TestMethod]
        public void GetConfig_DerivesWalkableValuesFromAgent()
        {
            SoloConfig cfg = GetDefaultConfig();

            Assert.AreEqual(8, cfg.WalkableHeight);      // ceil(2.0 / 0.25)
            Assert.AreEqual(3, cfg.WalkableClimb);      // floor(0.9 / 0.25)
            Assert.AreEqual(2, cfg.WalkableRadius);     // ceil(0.6 / 0.5)
            Assert.AreEqual(24, cfg.MaxEdgeLen);        // 12.0 / 0.5
            Assert.AreEqual(64, cfg.MinRegionArea);     // 8 * 8
            Assert.AreEqual(400, cfg.MergeRegionArea);  // 20 * 20
        }

        [TestMethod]
        public void GetConfig_CalculatesGridAndBorderSize()
        {
            SoloConfig cfg = GetDefaultConfig();

            Assert.AreEqual(20, cfg.Width);   // 10 / 0.5
            Assert.AreEqual(20, cfg.Height);  // 10 / 0.5
            Assert.AreEqual(5, cfg.BorderSize);
            Assert.AreEqual(0f, cfg.Bounds.Minimum.X);
            Assert.AreEqual(10f, cfg.Bounds.Maximum.X);
            Assert.AreEqual(0f, cfg.Bounds.Minimum.Z);
            Assert.AreEqual(10f, cfg.Bounds.Maximum.Z);
        }

        [TestMethod]
        public void GetConfig_ForwardsFilterFlags()
        {
            var settings = BuildSettings.CreateDefault();
            settings.FilterLedgeSpans = false;
            settings.FilterLowHangingObstacles = false;
            settings.FilterWalkableLowHeightSpans = false;
            settings.EnableDebugInfo = true;

            SoloConfig cfg = SoloConfig.GetConfig(settings, GraphAgentType.Default, new BoundingBox(Vector3.Zero, new Vector3(4, 4, 4)));

            Assert.IsFalse(cfg.FilterLedgeSpans);
            Assert.IsFalse(cfg.FilterLowHangingObstacles);
            Assert.IsFalse(cfg.FilterWalkableLowHeightSpans);
            Assert.IsTrue(cfg.EnableDebugInfo);
        }

        [TestMethod]
        public void GetConfig_WhenDetailSampleDistIsTooSmall_DisablesDetailSampling()
        {
            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 0.5f;
            settings.DetailSampleDist = 0.5f;

            SoloConfig cfg = SoloConfig.GetConfig(settings, GraphAgentType.Default, new BoundingBox(Vector3.Zero, new Vector3(4, 4, 4)));

            Assert.AreEqual(0f, cfg.DetailSampleDist);
        }
    }
}