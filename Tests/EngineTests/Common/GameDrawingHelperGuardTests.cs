using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;

namespace EngineTests.Common
{
    /// <summary>
    /// Tests for the GameDrawingHelper guard branches and GPU write outcomes.
    /// </summary>
    /// <remarks>
    /// Every silent skip or failed GPU write must be observable through the Game.BufferWriteError
    /// event with a descriptive reason, and a successful write must return true to the caller.
    /// A mocked device context is used for the failure paths (its writes fail by default),
    /// while the success paths use the real immediate context.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class GameDrawingHelperGuardTests
    {
        public TestContext TestContext { get; set; }

        static Game game;

        List<BufferWriteErrorEventArgs> writeErrors;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Unit testing game");

            writeErrors = [];
            game.BufferWriteError += Handler;

            void Handler(object sender, BufferWriteErrorEventArgs e)
            {
                writeErrors.Add(e);
            }
        }

        /// <summary>
        /// Creates a ready vertex descriptor (processed on the main thread)
        /// </summary>
        static BufferDescriptor AddReadyVertexDescriptor(string id)
        {
            var descriptor = game.BufferManager.AddVertexData(id, true, new VertexFont[8]);

            game.ProcessBufferCreation();

            return descriptor;
        }
        /// <summary>
        /// Marks the processed vertex buffer descriptor as dirty (reallocation needed)
        /// </summary>
        static void MarkVertexDescriptorDirty(BufferDescriptor descriptor)
        {
            var bufferDescriptor = (BufferManagerVertices<VertexFont>)game.BufferManager.GetVertexBufferDescriptor(descriptor.BufferDescriptionIndex);

            bufferDescriptor.ReallocationNeeded = true;
        }
        /// <summary>
        /// A ready descriptor with an uninitialized manager must report ManagerNotInitialized when
        /// setting the input assembler
        /// </summary>
        [TestMethod()]
        public void SetInputAssemblerWithUninitializedManager_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("IAUninitializedVertices");
            game.BufferManager.Initilialized = false;

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.SetInputAssembler(dc.Object, null, descriptor, Topology.TriangleList, false));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.ManagerNotInitialized, writeErrors[0].Reason);
        }
        /// <summary>
        /// A dirty (reallocation pending) descriptor must report BufferNotAllocated when setting
        /// the input assembler, even when it was ready before the reallocation request
        /// </summary>
        [TestMethod()]
        public void SetInputAssemblerWithDirtyDescriptor_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("IADirtyVertices");
            game.BufferManager.Initilialized = true;

            MarkVertexDescriptorDirty(descriptor);

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.SetInputAssembler(dc.Object, null, descriptor, Topology.TriangleList, false));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.BufferNotAllocated, writeErrors[0].Reason);
        }
        /// <summary>
        /// Setting vertex buffers with dirty descriptors must report BufferNotAllocated
        /// </summary>
        [TestMethod()]
        public void SetVertexBuffersWithDirtyDescriptors_ShouldRaiseBufferWriteError()
        {
            var descriptor = game.BufferManager.AddVertexData("DirtyVertexDescriptors", true, new VertexFont[8]);
            game.ProcessBufferCreation();
            game.BufferManager.Initilialized = true;

            MarkVertexDescriptorDirty(descriptor);

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.SetVertexBuffers(dc.Object));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.BufferNotAllocated, writeErrors[0].Reason);
        }
        /// <summary>
        /// A ready index descriptor with an uninitialized manager must report ManagerNotInitialized
        /// when setting the index buffer
        /// </summary>
        [TestMethod()]
        public void SetIndexBufferWithUninitializedManager_ShouldRaiseBufferWriteError()
        {
            var descriptor = game.BufferManager.AddIndexData("IAUninitializedIndices", true, [0, 1, 2, 2, 1, 3]);
            game.ProcessBufferCreation();
            game.BufferManager.Initilialized = false;

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.SetIndexBuffer(dc.Object, descriptor));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.ManagerNotInitialized, writeErrors[0].Reason);
        }
        /// <summary>
        /// A dirty index descriptor must report BufferNotAllocated when setting the index buffer
        /// </summary>
        [TestMethod()]
        public void SetIndexBufferWithDirtyDescriptor_ShouldRaiseBufferWriteError()
        {
            var descriptor = game.BufferManager.AddIndexData("IADirtyIndices", true, [0, 1, 2, 2, 1, 3]);
            game.ProcessBufferCreation();
            game.BufferManager.Initilialized = true;

            var indexDescriptor = (BufferManagerIndices)game.BufferManager.GetIndexBufferDescriptor(descriptor.BufferDescriptionIndex);
            indexDescriptor.ReallocationNeeded = true;

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.SetIndexBuffer(dc.Object, descriptor));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.BufferNotAllocated, writeErrors[0].Reason);
        }
        /// <summary>
        /// Writing into a descriptor without a valid buffer description index must report DescriptorNotReady
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithDescriptorNotReady_ShouldRaiseBufferWriteError()
        {
            var descriptor = new BufferDescriptor { Id = "NotReadyDescriptor" };

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.WriteVertexBuffer(dc.Object, descriptor, new VertexFont[8]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, writeErrors[0].Reason);
        }
        /// <summary>
        /// Writing a ready descriptor with an uninitialized manager must report ManagerNotInitialized
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithUninitializedManager_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("WriteUninitializedVertices");
            game.BufferManager.Initilialized = false;

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.WriteVertexBuffer(dc.Object, descriptor, new VertexFont[8]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.ManagerNotInitialized, writeErrors[0].Reason);
        }
        /// <summary>
        /// Writing into a dirty buffer descriptor must report BufferNotAllocated
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithDirtyDescriptor_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("WriteDirtyVertices");
            game.BufferManager.Initilialized = true;

            MarkVertexDescriptorDirty(descriptor);

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.WriteVertexBuffer(dc.Object, descriptor, new VertexFont[8]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.BufferNotAllocated, writeErrors[0].Reason);
        }
        /// <summary>
        /// When the GPU write cannot be produced, the failure must be reported as GpuWriteFailed
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithFailedGpuWrite_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("WriteGpuFailedVertices");
            game.BufferManager.Initilialized = true;

            //Data larger than the allocated buffer makes the real device reject the write range
            Assert.IsFalse(game.WriteVertexBuffer(game.Graphics.ImmediateContext, descriptor, new VertexFont[16]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.GpuWriteFailed, writeErrors[0].Reason);
        }
        /// <summary>
        /// The no-overwrite write mode must be attempted on deferred contexts, falling back to a
        /// discard write instead of failing
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithoutOverwriteOnDeferredContext_ShouldFallBackToDiscardWrite()
        {
            var descriptor = AddReadyVertexDescriptor("WriteNoOverwriteVertices");
            game.BufferManager.Initilialized = true;

            //Deferred contexts are not immediate: the write falls back to a discard write, which
            //also satisfies the D3D11 rule that the first map of a deferred command list is a discard
            using var deferred = game.Graphics.CreateDeferredContext("TestDeferredContext", 0);

            Assert.IsTrue(game.WriteVertexBuffer(deferred, descriptor, new VertexFont[8], false));

            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// A successful GPU write into the real immediate context must return true and raise no errors
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithSuccessfulGpuWrite_ShouldNotRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("WriteSuccessfulVertices");
            game.BufferManager.Initilialized = true;

            Assert.IsTrue(game.WriteVertexBuffer(game.Graphics.ImmediateContext, descriptor, new VertexFont[8]));

            Assert.IsEmpty(writeErrors);
        }
    }
}