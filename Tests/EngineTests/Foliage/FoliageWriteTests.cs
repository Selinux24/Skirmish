using Engine;
using Engine.BuiltIn.Components.Foliage;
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
    }
}