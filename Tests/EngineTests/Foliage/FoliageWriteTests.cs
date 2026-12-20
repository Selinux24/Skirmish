using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Format;
using Engine.Collections;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;

namespace EngineTests.Foliage
{
    /// <summary>
    /// Tests for the foliage buffer and patch write paths
    /// </summary>
    /// <remarks>
    /// The foliage types are internal to the engine, so the tests use the internal visibility
    /// granted to the test project. Every failed write must be reported to the caller and the
    /// write state must stay observable through the buffer write error mechanism
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliageWriteTests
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
        /// Writing an empty data set must succeed without touching the buffer
        /// </summary>
        [TestMethod()]
        public void WriteFoliageBufferWithEmptyData_ShouldSucceed()
        {
            using var buffer = new FoliageBuffer(game, "EmptyFoliage");

            Assert.IsTrue(buffer.WriteData(null, []));
        }
        /// <summary>
        /// Writing foliage data whose descriptor is not ready must fail (the failure is reported
        /// through the buffer write error event) and the patch must propagate the failure
        /// </summary>
        [TestMethod()]
        public void WriteFoliageBufferWithDescriptorNotReady_ShouldFail()
        {
            List<BufferWriteErrorEventArgs> writeErrors = [];
            game.BufferWriteError += (s, e) => writeErrors.Add(e);

            using var buffer = new FoliageBuffer(game, "NotReadyFoliage");

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(buffer.WriteData(dc.Object, new VertexBillboard[4]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, writeErrors[0].Reason);
        }
        /// <summary>
        /// A successful foliage write into the real immediate context must return true
        /// </summary>
        [TestMethod()]
        public void WriteFoliageBufferWithSuccessfulWrite_ShouldSucceed()
        {
            using var buffer = new FoliageBuffer(game, "SuccessfulFoliage");

            game.ProcessBufferCreation();

            Assert.IsTrue(buffer.WriteData(game.Graphics.ImmediateContext, new VertexBillboard[4]));
            Assert.IsTrue(buffer.Ready, "The buffer must be ready after the successful write");
        }
        /// <summary>
        /// A patch without an assigned buffer must skip the write and succeed
        /// </summary>
        [TestMethod()]
        public void WriteFoliagePatchWithoutBuffer_ShouldSucceed()
        {
            var patch = new FoliagePatch(new QuadTreeNode(null));

            Assert.IsTrue(patch.WriteData(null));
        }
        /// <summary>
        /// A patch without foliage data must skip the write and succeed
        /// </summary>
        [TestMethod()]
        public void WriteFoliagePatchWithoutData_ShouldSucceed()
        {
            var patch = new FoliagePatch(new QuadTreeNode(null));
            var buffer = new FoliageBuffer(game, "EmptyDataFoliage");

            patch.SetBuffer(buffer);

            Assert.IsTrue(patch.WriteData(null));
            Assert.IsFalse(patch.HasData, "The patch must stay without data");
        }
        /// <summary>
        /// Drawing a foliage buffer without data must be rejected without reaching the drawer
        /// </summary>
        [TestMethod()]
        public void DrawFoliageBufferWithoutData_ShouldReturnFalse()
        {
            using var buffer = new FoliageBuffer(game, "DrawFoliageEmpty");

            var dc = new Mock<IEngineDeviceContext>();
            var drawer = new Mock<BuiltInDrawer>(game);

            Assert.IsFalse(buffer.DrawFoliage(dc.Object, drawer.Object), "An empty foliage buffer must not draw");
        }
        /// <summary>
        /// Drawing a ready foliage buffer must forward the draw to the drawer
        /// </summary>
        [TestMethod()]
        public void DrawFoliageBufferWithReadyData_ShouldDraw()
        {
            using var buffer = new FoliageBuffer(game, "DrawFoliageReady");

            game.ProcessBufferCreation();
            Assert.IsTrue(buffer.WriteData(game.Graphics.ImmediateContext, new VertexBillboard[4]));

            var dc = new Mock<IEngineDeviceContext>();
            var drawer = new Mock<BuiltInDrawer>(game);
            drawer.Setup(d => d.Draw(It.IsAny<IEngineDeviceContext>(), It.IsAny<DrawOptions>())).Returns(true);

            Assert.IsTrue(buffer.DrawFoliage(dc.Object, drawer.Object), "A ready foliage buffer must draw");
        }
        /// <summary>
        /// The foliage buffer string representation must expose the readiness state
        /// </summary>
        [TestMethod()]
        public void FoliageBufferToString_ShouldExposeTheReadiness()
        {
            using var buffer = new FoliageBuffer(game, "ToStringFoliage");

            Assert.IsFalse(buffer.Ready, "A fresh foliage buffer must not be ready");
            Assert.Contains("Ready: False", buffer.ToString(), "The readiness must be exposed");
        }
    }
}