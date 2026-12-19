using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the text buffer pipeline fixes:
    /// <list type="bullet">
    /// <item><description>Descriptor requests queued in the buffer manager must never stay stuck
    /// when no resource integration is active (they are processed on the main thread every frame)</description></item>
    /// <item><description>Requests enqueued from the background integration thread must be processable
    /// later on the main thread (buffer reallocation is deferred between frames, never racing with drawing)</description></item>
    /// <item><description>Silent skips (uninitialized manager, descriptor not ready, dirty descriptors)
    /// must be observable through the BufferWriteError event</description></item>
    /// <item><description>Repeated identical write errors must be deduplicated within the same frame,
    /// and deduplication must reset on each new frame</description></item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// The TextDrawer skip branches themselves (FontMapNotLoaded / DescriptorNotReady) cannot be
    /// exercised directly because TextDrawer is an internal class requiring a full scene; the
    /// GameDrawingHelper equivalents cover the same observable mechanism (event raised + reason).
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TextBufferPipelineTests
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
        /// Vertex and index descriptor requests queued outside of an integration cycle must be
        /// processed on the main thread without requiring any resource request (fix for stuck buffers)
        /// </summary>
        [TestMethod()]
        public void PendingDescriptorRequests_ShouldBeProcessedOnMainThread_WithoutResourceRequests()
        {
            var vertexDescriptor = game.BufferManager.AddVertexData("PipelineTestVertices", true, new VertexFont[8]);
            var indexDescriptor = game.BufferManager.AddIndexData("PipelineTestIndices", true, [0, 1, 2, 2, 1, 3]);

            Assert.IsFalse(vertexDescriptor.Ready, "Vertex descriptor should not be ready until the request is processed");
            Assert.IsFalse(indexDescriptor.Ready, "Index descriptor should not be ready until the request is processed");

            //Replicates the per-frame main-thread processing performed by the game loop
            game.ProcessBufferCreation();

            Assert.IsFalse(game.BufferManager.HasPendingRequests, "Pending requests should have been processed");
            Assert.IsTrue(vertexDescriptor.Ready, "Vertex descriptor should be ready after processing on the main thread");
            Assert.IsTrue(indexDescriptor.Ready, "Index descriptor should be ready after processing on the main thread");
        }

        /// <summary>
        /// Requests enqueued from a background thread (as the resource integration thread does)
        /// must survive the handoff and be processed on the main thread afterwards
        /// </summary>
        [TestMethod()]
        public void RequestEnqueuedFromBackgroundThread_ShouldBeProcessedOnMainThread()
        {
            BufferDescriptor descriptor = null;

            //Simulates the background resource integration thread queuing buffer requests.
            //A dedicated thread is used instead of Task.Run/async: awaiting the task from the
            //test thread deadlocks in the test host context, while Join is deterministic here
            var enqueuingThread = new Thread(() =>
            {
                descriptor = game.BufferManager.AddVertexData("PipelineTestBackgroundVertices", true, new VertexFont[8]);
            })
            {
                IsBackground = true
            };

            enqueuingThread.Start();
            enqueuingThread.Join();

            Assert.IsNotNull(descriptor, "Descriptor should be returned to the caller");
            Assert.IsFalse(descriptor.Ready, "Descriptor should not be ready until processed on the main thread");

            game.ProcessBufferCreation();

            Assert.IsTrue(descriptor.Ready, "Descriptor queued from a background thread must become ready after main-thread processing");
        }

        /// <summary>
        /// Processing again with no pending requests must be a no-op (the frame loop calls it every frame)
        /// </summary>
        [TestMethod()]
        public void ProcessBufferCreation_WithoutPendingRequests_ShouldNotFail()
        {
            game.ProcessBufferCreation();

            Assert.IsFalse(game.BufferManager.HasPendingRequests, "There should be no pending requests");
        }

        /// <summary>
        /// Setting vertex buffers with an uninitialized buffer manager must not fail silently:
        /// the application must be able to observe the skip and react
        /// </summary>
        [TestMethod()]
        public void SetVertexBuffersWithUninitializedManager_ShouldRaiseBufferWriteErrorEvent()
        {
            //The game is shared across tests, so the uninitialized state is forced here
            bool wasInitialized = game.BufferManager.Initilialized;
            game.BufferManager.Initilialized = false;

            BufferWriteErrorEventArgs errorArgs = null;

            void Handler(object sender, BufferWriteErrorEventArgs e)
            {
                errorArgs ??= e;
            }

            game.BufferWriteError += Handler;

            try
            {
                Assert.IsFalse(game.SetVertexBuffers(game.Graphics.ImmediateContext), "SetVertexBuffers should fail with an uninitialized manager");

                Assert.IsNotNull(errorArgs, "Skip was silent: BufferWriteError event was not raised");
                Assert.AreEqual(BufferWriteErrorReason.ManagerNotInitialized, errorArgs.Reason, "Unexpected error reason");
            }
            finally
            {
                game.BufferWriteError -= Handler;
                game.BufferManager.Initilialized = wasInitialized;
            }
        }

        /// <summary>
        /// Setting the input assembler with a descriptor not ready for use must be observable
        /// (this is the equivalent skip that TextDrawer performs when its buffers are not ready)
        /// </summary>
        [TestMethod()]
        public void SetInputAssemblerWithDescriptorNotReady_ShouldRaiseBufferWriteErrorEvent()
        {
            BufferWriteErrorEventArgs errorArgs = null;

            void Handler(object sender, BufferWriteErrorEventArgs e)
            {
                errorArgs ??= e;
            }

            game.BufferWriteError += Handler;

            try
            {
                var descriptor = new BufferDescriptor() { Id = "NotReadyDescriptor" };

                //Descriptor without a buffer description index is not ready for use
                Assert.IsFalse(descriptor.Ready, "Descriptor should not be ready");

                Assert.IsFalse(game.SetInputAssembler(game.Graphics.ImmediateContext, null, descriptor, Topology.TriangleList, false), "SetInputAssembler should fail with a descriptor not ready");

                Assert.IsNotNull(errorArgs, "Skip was silent: BufferWriteError event was not raised");
                Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, errorArgs.Reason, "Unexpected error reason");
                Assert.AreEqual("NotReadyDescriptor", errorArgs.BufferId, "Buffer Id was not propagated with the error");
            }
            finally
            {
                game.BufferWriteError -= Handler;
            }
        }

        /// <summary>
        /// Setting the index buffer with a descriptor not ready for use must be observable
        /// </summary>
        [TestMethod()]
        public void SetIndexBufferWithDescriptorNotReady_ShouldRaiseBufferWriteErrorEvent()
        {
            BufferWriteErrorEventArgs errorArgs = null;

            void Handler(object sender, BufferWriteErrorEventArgs e)
            {
                errorArgs ??= e;
            }

            game.BufferWriteError += Handler;

            try
            {
                var descriptor = new BufferDescriptor() { Id = "NotReadyIndexDescriptor" };

                Assert.IsFalse(game.SetIndexBuffer(game.Graphics.ImmediateContext, descriptor), "SetIndexBuffer should fail with a descriptor not ready");

                Assert.IsNotNull(errorArgs, "Skip was silent: BufferWriteError event was not raised");
                Assert.AreEqual(BufferWriteErrorReason.DescriptorNotReady, errorArgs.Reason, "Unexpected error reason");
            }
            finally
            {
                game.BufferWriteError -= Handler;
            }
        }

        /// <summary>
        /// Repeated identical write errors within the same frame must be raised only once
        /// (draw passes can hit the same failure many times per frame), and the deduplication
        /// must reset when a new frame begins
        /// </summary>
        [TestMethod()]
        public void RepeatedIdenticalWriteErrors_ShouldBeRaisedOncePerFrame()
        {
            int errorCount = 0;

            void Handler(object sender, BufferWriteErrorEventArgs e)
            {
                errorCount++;
            }

            game.BufferWriteError += Handler;

            try
            {
                var descriptor = new BufferDescriptor() { Id = "DedupBuffer" };

                //Several identical failures within the same frame
                Assert.IsFalse(game.WriteVertexBuffer(null, descriptor, Array.Empty<VertexFont>()));
                Assert.IsFalse(game.WriteVertexBuffer(null, descriptor, Array.Empty<VertexFont>()));
                Assert.IsFalse(game.WriteVertexBuffer(null, descriptor, Array.Empty<VertexFont>()));

                Assert.AreEqual(1, errorCount, "Identical write errors within the same frame should be deduplicated");

                //A new frame resets the deduplication (ProcessBufferCreation runs at frame start)
                game.ProcessBufferCreation();

                Assert.IsFalse(game.WriteVertexBuffer(null, descriptor, Array.Empty<VertexFont>()));

                Assert.AreEqual(2, errorCount, "Deduplication must reset on each new frame");
            }
            finally
            {
                game.BufferWriteError -= Handler;
            }
        }
    }
}