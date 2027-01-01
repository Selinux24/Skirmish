using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;

namespace EngineTests.Common
{
    /// <summary>
    /// Tests for the GameDrawingHelper guard branches and GPU write outcomes.
    /// </summary>
    /// <remarks>
    /// Every silent skip or failed GPU write must be observable through the Game.BufferWriteError
    /// event with a descriptive reason, and a successful write must return true to the caller.
    /// A mocked device context is used for the guard branches, while the write paths use the real
    /// immediate context (oversized data makes it reject the write range).
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class GameDrawingHelperTests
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
        /// <summary>
        /// Creates a ready instancing descriptor (processed on the main thread)
        /// </summary>
        static BufferDescriptor AddReadyInstancingDescriptor(string id, uint instances)
        {
            var descriptor = game.BufferManager.AddInstancingData<VertexInstancingData>(id, true, instances);

            game.ProcessBufferCreation();

            return descriptor;
        }
        /// <summary>
        /// Marks the processed instancing buffer descriptor as dirty (reallocation needed)
        /// </summary>
        static void MarkInstancingDescriptorDirty(BufferDescriptor descriptor)
        {
            var bufferDescriptor = (BufferManagerInstances<VertexInstancingData>)game.BufferManager.GetInstancingBufferDescriptors()[descriptor.BufferDescriptionIndex];

            bufferDescriptor.ReallocationNeeded = true;
        }
        /// <summary>
        /// Clears the dirty flag of every vertex descriptor so the binding paths can succeed
        /// </summary>
        static void ClearDirtyVertexDescriptors()
        {
            foreach (var bufferDescriptor in game.BufferManager.GetVertexBufferDescriptors())
            {
                if (bufferDescriptor is BufferManagerVertices<VertexFont> vertexDescriptor)
                {
                    vertexDescriptor.ReallocationNeeded = false;
                }
            }
        }
        /// <summary>
        /// Clears the dirty flag of every index descriptor so the binding paths can succeed
        /// </summary>
        static void ClearDirtyIndexDescriptors()
        {
            foreach (var bufferDescriptor in game.BufferManager.GetIndexBufferDescriptors())
            {
                if (bufferDescriptor is BufferManagerIndices indexDescriptor)
                {
                    indexDescriptor.ReallocationNeeded = false;
                }
            }
        }
        /// <summary>
        /// Setting vertex buffers with no device context must return false without raising errors
        /// </summary>
        [TestMethod()]
        public void SetVertexBuffersWithNoDeviceContext_ShouldReturnFalse()
        {
            Assert.IsFalse(game.SetVertexBuffers(null));

            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// A clean manager with ready descriptors must bind the vertex buffers to the device context
        /// </summary>
        [TestMethod()]
        public void SetVertexBuffersWithCleanDescriptors_ShouldBindVertexBuffers()
        {
            game.BufferManager.Initilialized = true;
            ClearDirtyVertexDescriptors();

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsTrue(game.SetVertexBuffers(dc.Object));

            dc.Verify(d => d.IASetVertexBuffers(0, It.IsAny<EngineVertexBufferBinding[]>()), Times.Once);
            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// A ready descriptor with an uninitialized manager must report ManagerNotInitialized when
        /// setting the vertex buffers
        /// </summary>
        [TestMethod()]
        public void SetVertexBuffersWithUninitializedManager_ShouldRaiseBufferWriteError()
        {
            AddReadyVertexDescriptor("VertexBuffersUninitialized");
            game.BufferManager.Initilialized = false;

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.SetVertexBuffers(dc.Object));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.ManagerNotInitialized, writeErrors[0].Reason);
        }
        /// <summary>
        /// Setting the input assembler with no device context must return false without raising errors
        /// </summary>
        [TestMethod()]
        public void SetInputAssemblerWithNoDeviceContext_ShouldReturnFalse()
        {
            Assert.IsFalse(game.SetInputAssembler(null, null, null, Topology.TriangleList, false));

            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// Setting the input assembler with a null descriptor must succeed, leaving the assembler
        /// untouched and raising no errors
        /// </summary>
        [TestMethod()]
        public void SetInputAssemblerWithNullDescriptor_ShouldReturnTrue()
        {
            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsTrue(game.SetInputAssembler(dc.Object, null, null, Topology.TriangleList, false));

            dc.VerifyNoOtherCalls();
            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// Setting the input assembler with a descriptor without a valid buffer description index
        /// must report DescriptorNotReady
        /// </summary>
        [TestMethod()]
        public void SetInputAssemblerWithDescriptorNotReady_ShouldRaiseBufferWriteError()
        {
            var descriptor = new BufferDescriptor { Id = "IANotReadyDescriptor" };

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.SetInputAssembler(dc.Object, null, descriptor, Topology.TriangleList, false));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, writeErrors[0].Reason);
        }
        /// <summary>
        /// Setting the index buffer with no device context must return false without raising errors
        /// </summary>
        [TestMethod()]
        public void SetIndexBufferWithNoDeviceContext_ShouldReturnFalse()
        {
            Assert.IsFalse(game.SetIndexBuffer(null, null));

            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// Setting the index buffer with a null descriptor must unbind the index buffer and succeed
        /// </summary>
        [TestMethod()]
        public void SetIndexBufferWithNullDescriptor_ShouldUnbindIndexBuffer()
        {
            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsTrue(game.SetIndexBuffer(dc.Object, null));

            dc.Verify(d => d.IASetIndexBuffer(null, Vortice.DXGI.Format.R32_UInt, 0), Times.Once);
            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// Setting the index buffer with a descriptor without a valid buffer description index must
        /// report DescriptorNotReady
        /// </summary>
        [TestMethod()]
        public void SetIndexBufferWithDescriptorNotReady_ShouldRaiseBufferWriteError()
        {
            var descriptor = new BufferDescriptor { Id = "IndexNotReadyDescriptor" };

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.SetIndexBuffer(dc.Object, descriptor));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, writeErrors[0].Reason);
        }
        /// <summary>
        /// A ready index descriptor must bind its allocated buffer to the device context
        /// </summary>
        [TestMethod()]
        public void SetIndexBufferWithReadyDescriptor_ShouldBindIndexBuffer()
        {
            var descriptor = game.BufferManager.AddIndexData("ReadyIndices", true, [0, 1, 2, 2, 1, 3]);
            game.ProcessBufferCreation();
            game.BufferManager.Initilialized = true;
            ClearDirtyIndexDescriptors();

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsTrue(game.SetIndexBuffer(dc.Object, descriptor));

            dc.Verify(d => d.IASetIndexBuffer(It.IsAny<EngineBuffer>(), Vortice.DXGI.Format.R32_UInt, 0), Times.Once);
            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// Writing instancing data into a descriptor without a valid buffer description index must
        /// report DescriptorNotReady
        /// </summary>
        [TestMethod()]
        public void WriteInstancingDataWithDescriptorNotReady_ShouldRaiseBufferWriteError()
        {
            var descriptor = new BufferDescriptor { Id = "InstancingNotReadyDescriptor" };

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.WriteInstancingData(dc.Object, descriptor, new VertexInstancingData[4]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, writeErrors[0].Reason);
        }
        /// <summary>
        /// Writing instancing data with an uninitialized manager must report ManagerNotInitialized
        /// </summary>
        [TestMethod()]
        public void WriteInstancingDataWithUninitializedManager_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyInstancingDescriptor("InstancingUninitialized", 4);
            game.BufferManager.Initilialized = false;

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.WriteInstancingData(dc.Object, descriptor, new VertexInstancingData[4]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.ManagerNotInitialized, writeErrors[0].Reason);
        }
        /// <summary>
        /// Writing instancing data into a dirty buffer descriptor must report BufferNotAllocated
        /// </summary>
        [TestMethod()]
        public void WriteInstancingDataWithDirtyDescriptor_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyInstancingDescriptor("InstancingDirty", 4);
            game.BufferManager.Initilialized = true;

            MarkInstancingDescriptorDirty(descriptor);

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.WriteInstancingData(dc.Object, descriptor, new VertexInstancingData[4]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.BufferNotAllocated, writeErrors[0].Reason);
        }
        /// <summary>
        /// When the GPU instancing write cannot be produced, the failure must be reported as GpuWriteFailed
        /// </summary>
        [TestMethod()]
        public void WriteInstancingDataWithFailedGpuWrite_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyInstancingDescriptor("InstancingGpuFailed", 4);
            game.BufferManager.Initilialized = true;

            //Data larger than the allocated buffer makes the real device reject the write range
            Assert.IsFalse(game.WriteInstancingData(game.Graphics.ImmediateContext, descriptor, new VertexInstancingData[8]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.GpuWriteFailed, writeErrors[0].Reason);
        }
        /// <summary>
        /// A successful GPU instancing write into the real immediate context must return true and
        /// raise no errors
        /// </summary>
        [TestMethod()]
        public void WriteInstancingDataWithSuccessfulGpuWrite_ShouldNotRaiseBufferWriteError()
        {
            var descriptor = AddReadyInstancingDescriptor("InstancingSuccessful", 4);
            game.BufferManager.Initilialized = true;

            Assert.IsTrue(game.WriteInstancingData(game.Graphics.ImmediateContext, descriptor, new VertexInstancingData[4]));

            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// Writing index data into a descriptor without a valid buffer description index must report
        /// DescriptorNotReady
        /// </summary>
        [TestMethod()]
        public void WriteIndexBufferWithDescriptorNotReady_ShouldRaiseBufferWriteError()
        {
            var descriptor = new BufferDescriptor { Id = "IndexWriteNotReadyDescriptor" };

            var dc = new Mock<IEngineDeviceContext>();

            Assert.IsFalse(game.WriteIndexBuffer(dc.Object, descriptor, [0, 1, 2]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, writeErrors[0].Reason);
        }
        /// <summary>
        /// When the GPU index write cannot be produced, the failure must be reported as GpuWriteFailed
        /// </summary>
        [TestMethod()]
        public void WriteIndexBufferWithFailedGpuWrite_ShouldRaiseBufferWriteError()
        {
            var descriptor = game.BufferManager.AddIndexData("IndexWriteGpuFailed", true, [0, 1, 2, 2, 1, 3]);
            game.ProcessBufferCreation();
            game.BufferManager.Initilialized = true;

            //Data larger than the allocated buffer makes the real device reject the write range
            Assert.IsFalse(game.WriteIndexBuffer(game.Graphics.ImmediateContext, descriptor, [0, 1, 2, 2, 1, 3, 0, 1, 2, 2, 1, 3]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.GpuWriteFailed, writeErrors[0].Reason);
        }
        /// <summary>
        /// A successful GPU index write into the real immediate context must return true and raise
        /// no errors
        /// </summary>
        [TestMethod()]
        public void WriteIndexBufferWithSuccessfulGpuWrite_ShouldNotRaiseBufferWriteError()
        {
            var descriptor = game.BufferManager.AddIndexData("IndexWriteSuccessful", true, [0, 1, 2, 2, 1, 3]);
            game.ProcessBufferCreation();
            game.BufferManager.Initilialized = true;

            Assert.IsTrue(game.WriteIndexBuffer(game.Graphics.ImmediateContext, descriptor, [0, 1, 2, 2, 1, 3]));

            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// The span overload of WriteVertexBuffer must write the data into the real immediate context
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithSpanAndSuccessfulGpuWrite_ShouldNotRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("WriteSpanSuccessfulVertices");
            game.BufferManager.Initilialized = true;

            VertexFont[] data = new VertexFont[8];

            Assert.IsTrue(game.WriteVertexBuffer(game.Graphics.ImmediateContext, descriptor, data.AsSpan()));

            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// The span overload of WriteVertexBuffer must report GpuWriteFailed when the write cannot
        /// be produced
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithSpanAndFailedGpuWrite_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("WriteSpanGpuFailedVertices");
            game.BufferManager.Initilialized = true;

            //Data larger than the allocated buffer makes the real device reject the write range
            Assert.IsFalse(game.WriteVertexBuffer(game.Graphics.ImmediateContext, descriptor, new VertexFont[16].AsSpan()));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.GpuWriteFailed, writeErrors[0].Reason);
        }
        /// <summary>
        /// The no-overwrite write mode into an immediate context must use the no-overwrite write and
        /// raise no errors
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithoutOverwriteOnImmediateContext_ShouldNotRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("WriteNoOverwriteImmediateVertices");
            game.BufferManager.Initilialized = true;

            Assert.IsTrue(game.WriteVertexBuffer(game.Graphics.ImmediateContext, descriptor, new VertexFont[8], false));

            Assert.IsEmpty(writeErrors);
        }
        /// <summary>
        /// Writing buffer data with no device context must report NoDeviceContext
        /// </summary>
        [TestMethod()]
        public void WriteVertexBufferWithNoDeviceContext_ShouldRaiseBufferWriteError()
        {
            var descriptor = AddReadyVertexDescriptor("WriteNoDeviceContextVertices");
            game.BufferManager.Initilialized = true;

            Assert.IsFalse(game.WriteVertexBuffer(null, descriptor, new VertexFont[8]));

            Assert.HasCount(1, writeErrors);
            Assert.AreEqual(BufferWriteErrorReason.NoDeviceContext, writeErrors[0].Reason);
        }
    }
}