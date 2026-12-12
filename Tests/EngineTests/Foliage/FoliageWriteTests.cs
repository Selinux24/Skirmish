using Engine;
using Engine.BuiltIn.Format;
using Engine.Collections;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace EngineTests.Foliage
{
    /// <summary>
    /// Tests for the foliage buffer and patch write paths
    /// </summary>
    /// <remarks>
    /// The foliage types are internal to the engine, so they are exercised through reflection.
    /// Every failed write must be reported to the caller and the write state must stay
    /// observable through the buffer write error mechanism
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliageWriteTests
    {
        public TestContext TestContext { get; set; }

        static Game game;

        static readonly Type foliageBufferType = typeof(Game).Assembly.GetType("Engine.BuiltIn.Components.Foliage.FoliageBuffer", true);
        static readonly Type foliagePatchType = typeof(Game).Assembly.GetType("Engine.BuiltIn.Components.Foliage.FoliagePatch", true);

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");
        }

        static object CreateFoliageBuffer(string name)
        {
            return Activator.CreateInstance(foliageBufferType, game, name);
        }

        static object CreateFoliagePatch(QuadTreeNode node)
        {
            return Activator.CreateInstance(foliagePatchType, node);
        }

        static bool WriteFoliageBuffer(object buffer, IEngineDeviceContext dc, VertexBillboard[] data)
        {
            return (bool)foliageBufferType.GetMethod("WriteData").Invoke(buffer, [dc, data]);
        }

        static bool WriteFoliagePatch(object patch, IEngineDeviceContext dc)
        {
            return (bool)foliagePatchType.GetMethod("WriteData").Invoke(patch, [dc]);
        }

        static void SetFoliagePatchDataCount(object patch, int count)
        {
            var field = foliagePatchType.GetField("foliageCount", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, "FoliagePatch data count field not found");

            field.SetValue(patch, count);
        }
        /// <summary>
        /// Writing an empty data set must succeed without touching the buffer
        /// </summary>
        [TestMethod()]
        public void WriteFoliageBufferWithEmptyData_ShouldSucceed()
        {
            using var buffer = CreateFoliageBuffer("EmptyFoliage") as IDisposable;

            Assert.IsTrue(WriteFoliageBuffer(buffer, null, []));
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

            using var buffer = CreateFoliageBuffer("NotReadyFoliage") as IDisposable;

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(WriteFoliageBuffer(buffer, dc.Object, new VertexBillboard[4]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, writeErrors[0].Reason);
        }
        /// <summary>
        /// A successful foliage write into the real immediate context must return true
        /// </summary>
        [TestMethod()]
        public void WriteFoliageBufferWithSuccessfulWrite_ShouldSucceed()
        {
            using var buffer = CreateFoliageBuffer("SuccessfulFoliage") as IDisposable;

            game.ProcessBufferCreation();

            Assert.IsTrue(WriteFoliageBuffer(buffer, game.Graphics.ImmediateContext, new VertexBillboard[4]));
        }
        /// <summary>
        /// A patch without an assigned buffer must skip the write and succeed
        /// </summary>
        [TestMethod()]
        public void WriteFoliagePatchWithoutBuffer_ShouldSucceed()
        {
            var patch = CreateFoliagePatch(new QuadTreeNode(null));

            Assert.IsTrue(WriteFoliagePatch(patch, null));
        }
        /// <summary>
        /// A patch without foliage data must skip the write and succeed
        /// </summary>
        [TestMethod()]
        public void WriteFoliagePatchWithoutData_ShouldSucceed()
        {
            var patch = CreateFoliagePatch(new QuadTreeNode(null));
            var buffer = CreateFoliageBuffer("EmptyDataFoliage");

            foliagePatchType.GetMethod("SetBuffer").Invoke(patch, [buffer]);

            Assert.IsTrue(WriteFoliagePatch(patch, null));
        }
        /// <summary>
        /// A patch with data must delegate the write to its buffer, propagating its failure
        /// </summary>
        [TestMethod()]
        public void WriteFoliagePatchWithData_ShouldDelegateToBuffer()
        {
            var patch = CreateFoliagePatch(new QuadTreeNode(null));
            var buffer = CreateFoliageBuffer("WithDataFoliage");

            foliagePatchType.GetMethod("SetBuffer").Invoke(patch, [buffer]);

            SetFoliagePatchDataCount(patch, 4);

            var dc = new Mock<IEngineDeviceContext>();

            //The descriptor is not processed yet: the delegation must fail like the buffer write does
            Assert.IsFalse(WriteFoliagePatch(patch, dc.Object));
        }
    }
}