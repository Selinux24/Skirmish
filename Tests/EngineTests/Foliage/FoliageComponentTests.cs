using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace EngineTests.Foliage
{
    /// <summary>
    /// Tests for the foliage map channel and patch components
    /// </summary>
    /// <remarks>
    /// The foliage map channel and patch types are internal to the engine, so the tests use the
    /// internal visibility granted to the test project. The behaviors covered are the ones tied
    /// to the recent fixes:
    /// - FoliageMapChannel.Dispose must null its resource references without disposing the
    ///   shader resource views (they are owned by the ResourceManager cache), so re-entering a
    ///   scene keeps returning live textures.
    /// - FoliagePatch.Channel must be publicly assignable so the planting path can bind the
    ///   patch to its own map channel.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliageComponentTests
    {
        public TestContext TestContext { get; set; }

        static Game game;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Unit testing game");
        }

        /// <summary>
        /// A shader resource view that records whether its managed dispose ran
        /// </summary>
        sealed class TrackingShaderResourceView(string name) : EngineShaderResourceView(name)
        {
            public bool DisposeCalled;

            protected override void Dispose(bool disposing)
            {
                DisposeCalled = true;
                base.Dispose(disposing);
            }
        }
        /// <summary>
        /// Disposing a channel must null its texture references without disposing the shader
        /// resource views, so the shared ResourceManager cache is not poisoned
        /// </summary>
        [TestMethod()]
        public void DisposeChannelNullsReferencesWithoutDisposingResources()
        {
            var channel = new FoliageMapChannel();
            var textures = new TrackingShaderResourceView("tex");
            var normalMaps = new TrackingShaderResourceView("normal");

            channel.Textures = textures;
            channel.NormalMaps = normalMaps;

            channel.Dispose();

            Assert.IsNull(channel.Textures);
            Assert.IsNull(channel.NormalMaps);

            //The cached resources must stay alive (not disposed by the channel)
            Assert.IsFalse(textures.DisposeCalled);
            Assert.IsFalse(normalMaps.DisposeCalled);
        }
        /// <summary>
        /// Disposing a channel more than once must not throw
        /// </summary>
        [TestMethod()]
        public void DisposeChannelIsIdempotent()
        {
            var channel = new FoliageMapChannel();

            channel.Dispose();
            channel.Dispose();

            Assert.IsNull(channel.Textures);
        }
        /// <summary>
        /// The channel string representation must include the index and radii
        /// </summary>
        [TestMethod()]
        public void ChannelToStringIncludesIndexAndRadii()
        {
            var channel = new FoliageMapChannel
            {
                Index = 2,
                Seed = 7,
                StartRadius = 1f,
                EndRadius = 50f,
            };

            var text = channel.ToString();

            Assert.Contains("Channel_2", text);
            Assert.Contains("StartRadius: 1", text);
            Assert.Contains("EndRadius: 50", text);
        }
        /// <summary>
        /// The patch channel setter must be publicly assignable so planting can bind the patch
        /// to its own map channel
        /// </summary>
        [TestMethod()]
        public void PatchChannelSetterIsPublic()
        {
            var patch = new FoliagePatch(new Engine.Collections.QuadTreeNode(null))
            {
                Channel = 3
            };

            Assert.AreEqual(3, patch.Channel);
        }
        /// <summary>
        /// Constructing a patch without a node must throw
        /// </summary>
        [TestMethod()]
        public void PatchNullNodeThrows()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new FoliagePatch(null), "A null node must throw");
        }
        /// <summary>
        /// A patch reports data presence from its internal data count
        /// </summary>
        [TestMethod()]
        public void PatchHasDataReflectsCount()
        {
            var patch = new FoliagePatch(new Engine.Collections.QuadTreeNode(null));

            Assert.IsFalse(patch.HasData);
            Assert.IsEmpty(patch.GetData());
        }
        /// <summary>
        /// A patch is not ready for drawing when it lacks an assigned buffer
        /// </summary>
        [TestMethod()]
        public void PatchNotReadyForDrawingWithoutBuffer()
        {
            var patch = new FoliagePatch(new Engine.Collections.QuadTreeNode(null));

            Assert.IsFalse(patch.ReadyForDrawing);
            Assert.IsNull(patch.Buffer);
        }
        /// <summary>
        /// A patch is not ready for drawing when it has no data, even with a buffer assigned
        /// </summary>
        [TestMethod()]
        public void PatchNotReadyForDrawingWithoutData()
        {
            var patch = new FoliagePatch(new Engine.Collections.QuadTreeNode(null));
            var buffer = new FoliageBuffer(game, "PatchBuffer");

            patch.SetBuffer(buffer);

            Assert.AreSame(buffer, patch.Buffer);
            Assert.IsFalse(patch.ReadyForDrawing);
        }
        /// <summary>
        /// A patch without data must return an empty data set
        /// </summary>
        [TestMethod()]
        public void PatchGetDataEmptyWhenNoData()
        {
            var patch = new FoliagePatch(new Engine.Collections.QuadTreeNode(null));

            var data = patch.GetData();

            Assert.IsEmpty(data);
        }
        /// <summary>
        /// Assigning a buffer to a patch must store it
        /// </summary>
        [TestMethod()]
        public void PatchSetBufferAssignsBuffer()
        {
            var patch = new FoliagePatch(new Engine.Collections.QuadTreeNode(null));
            var buffer = new FoliageBuffer(game, "PatchBuffer");

            patch.SetBuffer(buffer);

            Assert.AreSame(buffer, patch.Buffer);
        }
        /// <summary>
        /// Writing a patch without a buffer must skip the write and succeed
        /// </summary>
        [TestMethod()]
        public void PatchWriteDataWithoutBufferSucceeds()
        {
            var patch = new FoliagePatch(new Engine.Collections.QuadTreeNode(null));

            Assert.IsTrue(patch.WriteData(null));
        }
        /// <summary>
        /// The patch string representation must include the id and channel
        /// </summary>
        [TestMethod()]
        public void PatchToStringIncludesIdAndChannel()
        {
            var patch = new FoliagePatch(new Engine.Collections.QuadTreeNode(null))
            {
                Channel = 1
            };

            var text = patch.ToString();

            Assert.Contains("Channel_1", text);
            Assert.Contains("Planted:", text);
        }
        /// <summary>
        /// A freshly constructed foliage component keeps its default point-of-view and wind settings
        /// </summary>
        [TestMethod()]
        public void FoliageDefaults()
        {
            var scene = new Mock<Scene>(game);
            var foliage = new Engine.BuiltIn.Components.Foliage.Foliage(scene.Object, "Vegetation", "Vegetation");

            Assert.IsTrue(foliage.UseCameraAsPointOfView);
            Assert.AreEqual(5f, foliage.NodeSortingSeconds);
            Assert.AreEqual(0f, foliage.WindStrength);
        }
    }
}