using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.Common
{
    /// <summary>
    /// Tests for the buffer manager
    /// </summary>
    /// <remarks>
    /// The manager queues descriptor requests, creates the reserved slots on the first creation
    /// and then allocates one graphics buffer per dirty descriptor. Requests, reallocations and
    /// disposal are driven here with static, dynamic and instanced data.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class BufferManagerTests
    {
        static Game game;

        [TestInitialize]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Buffer manager unit testing game");
        }

        /// <summary>
        /// Queued requests must be reported until the buffers are created
        /// </summary>
        [TestMethod()]
        public void AddVertexData_ShouldQueueARequestUntilTheBuffersAreCreated()
        {
            // Arrange
            using var manager = new BufferManager(game);

            // Act
            var beforeCreation = manager.AddVertexData("vertices", false, new VertexFont[4]);

            // Assert
            Assert.IsFalse(manager.Initilialized, "The manager must not be initialized before creating the buffers");
            Assert.IsFalse(manager.HasPendingRequests, "The pending requests are not reported before initialization");
            Assert.AreEqual(0, manager.PendingRequestCount, "The pending count is not reported before initialization");
            Assert.IsFalse(beforeCreation.Ready, "The descriptor must not be ready before its request is processed");

            manager.CreateBuffers(null);

            // Assert
            Assert.IsTrue(manager.Initilialized, "The manager must be initialized after creating the buffers");
            Assert.IsFalse(manager.HasPendingRequests, "The processed requests must be dropped");
            Assert.AreEqual(0, manager.PendingRequestCount, "No pending request must remain");
            Assert.IsTrue(beforeCreation.Ready, "The descriptor must be ready once its request is processed");
            Assert.AreEqual(4u, beforeCreation.Count, "The descriptor must carry the vertex count");
            Assert.AreEqual(0u, beforeCreation.BufferOffset, "The first descriptor must start at the buffer beginning");

            // Act
            manager.AddVertexData("more vertices", false, new VertexFont[2]);

            // Assert
            Assert.IsTrue(manager.HasPendingRequests, "A queued request must be reported once initialized");
            Assert.AreEqual(1, manager.PendingRequestCount, "The queued request must be counted");

            manager.CreateBuffers("more vertices group");

            // Assert
            Assert.IsFalse(manager.HasPendingRequests, "The processed requests must be dropped");
            Assert.HasCount(2, manager.GetVertexBufferDescriptors(), "The same type and usage must reuse the descriptor");
        }

        /// <summary>
        /// Creation without requests must only create the reserved descriptors
        /// </summary>
        [TestMethod()]
        public void CreateBuffers_WithoutRequests_ShouldCreateOnlyTheReservedDescriptors()
        {
            // Arrange
            using var manager = new BufferManager(game, 2);

            // Act
            manager.CreateBuffers("reserved group");

            // Assert
            Assert.IsTrue(manager.Initilialized, "The manager must be initialized after the first creation");
            Assert.IsFalse(manager.HasPendingRequests, "Without requests there is nothing pending");
            Assert.HasCount(2, manager.GetVertexBufferDescriptors(), "One reserved descriptor per reserved slot");
            Assert.HasCount(2, manager.GetVertexBuffers(), "One reserved slot per reserved descriptor");
            Assert.HasCount(2, manager.GetVertexBufferBindings(), "One reserved binding per reserved descriptor");
            Assert.IsNull(manager.GetVertexBuffer(0), "The reserved buffers stay empty until they are requested");
            Assert.IsEmpty(manager.GetIndexBufferDescriptors(), "No index descriptor must be created");
            Assert.IsEmpty(manager.GetInstancingBufferDescriptors(), "No instancing descriptor must be created");
            Assert.IsFalse(manager.HasVertexBufferDescriptorsDirty(), "The reserved descriptors must stay allocated");
        }

        /// <summary>
        /// Creation without reserved slots must not create any descriptor
        /// </summary>
        [TestMethod()]
        public void CreateBuffers_WithoutReservedSlots_ShouldNotCreateDescriptors()
        {
            // Arrange
            using var manager = new BufferManager(game, 0);

            // Act
            manager.CreateBuffers("no reserved group");
            manager.CreateBuffers("no reserved group");

            // Assert
            Assert.IsTrue(manager.Initilialized, "The manager must be initialized after the first creation");
            Assert.IsEmpty(manager.GetVertexBufferDescriptors(), "No reserved descriptor must be created");
            Assert.IsEmpty(manager.GetVertexBuffers(), "No reserved buffer must be created");
            Assert.IsEmpty(manager.GetVertexBufferBindings(), "No reserved binding must be created");
        }

        /// <summary>
        /// Index data must allocate its own buffer
        /// </summary>
        [TestMethod()]
        public void AddIndexData_ShouldCreateTheIndexBuffer()
        {
            // Arrange
            using var manager = new BufferManager(game);
            uint[] indices = [0, 1, 2, 3, 4, 5];

            // Act
            var descriptor = manager.AddIndexData("indices", false, indices);
            manager.CreateBuffers("indices group");

            // Assert
            Assert.HasCount(1, manager.GetIndexBufferDescriptors(), "One index descriptor must be created");
            Assert.AreEqual(0, manager.FindIndexBufferDescription(false), "The static index description must be found");
            Assert.AreEqual(-1, manager.FindIndexBufferDescription(true), "The dynamic index description must not be found");
            Assert.IsNotNull(manager.GetIndexBuffer(0), "The index buffer must be created");
            Assert.HasCount(1, manager.GetIndexBuffers(), "One index buffer must be created");
            Assert.AreEqual(0, descriptor.BufferDescriptionIndex, "The descriptor must point to the created description");
            Assert.AreEqual(6u, descriptor.Count, "The descriptor must carry the index count");
        }

        /// <summary>
        /// Instancing data must allocate a vertex slot with its instances
        /// </summary>
        [TestMethod()]
        public void AddInstancingData_ShouldCreateTheInstancingBuffer()
        {
            // Arrange
            using var manager = new BufferManager(game);

            // Act
            // The instancing buffers are sized instead of data initialized, so the device only
            // accepts them as dynamic resources
            var descriptor = manager.AddInstancingData<VertexInstancingData>("instances", true, 4);
            manager.CreateBuffers("instances group");

            // Assert
            Assert.HasCount(1, manager.GetInstancingBufferDescriptors(), "One instancing description must be created");
            Assert.AreEqual(0, manager.FindInstancingBufferDescription<VertexInstancingData>(true), "The dynamic instancing description must be found");
            Assert.AreEqual(-1, manager.FindInstancingBufferDescription<VertexInstancingData>(false), "The static instancing description must not be found");
            Assert.AreEqual(4u, manager.GetInstancingBufferDescription(0).Instances, "The description must carry the instance count");
            Assert.HasCount(2, manager.GetVertexBuffers(), "The instancing buffer shares the vertex buffer slot");
            Assert.IsNotNull(manager.GetVertexBuffer(1), "The instancing buffer must be created after the reserved slot");
            Assert.AreEqual(4u, descriptor.Count, "The descriptor must carry the instance count");
        }

        /// <summary>
        /// Dynamic instancing descriptions of different data types must not share the same slot
        /// </summary>
        [TestMethod()]
        public void AddInstancingData_WithMixedDynamicTypes_ShouldCreateSeparateDescriptions()
        {
            // Arrange
            using var manager = new BufferManager(game);

            // Act
            // Mirrors navigating from an instanced model scene to a sprite scene: the dynamic
            // slot left by the first data type must not be reused by the second one
            manager.AddInstancingData<VertexInstancingData>("model instances", true, 4);
            manager.AddInstancingData<SpriteBatchInstancingData>("sprite instances", true, 2);
            manager.CreateBuffers("mixed group");

            // Assert
            // The request bag does not guarantee processing order, so the slots are located by type
            Assert.HasCount(2, manager.GetInstancingBufferDescriptors(), "Each dynamic data type must get its own description");

            int vertexSlot = manager.FindInstancingBufferDescription<VertexInstancingData>(true);
            int spriteSlot = manager.FindInstancingBufferDescription<SpriteBatchInstancingData>(true);

            Assert.IsGreaterThanOrEqualTo(0, vertexSlot, "The model instancing description must be found");
            Assert.IsGreaterThanOrEqualTo(0, spriteSlot, "The sprite instancing description must be found");
            Assert.AreNotEqual(vertexSlot, spriteSlot, "Each data type must have a dedicated description");
            Assert.AreEqual(4u, manager.GetInstancingBufferDescription(vertexSlot).Instances, "The model description must carry its instances");
            Assert.AreEqual(2u, manager.GetInstancingBufferDescription(spriteSlot).Instances, "The sprite description must carry its instances");
        }

        /// <summary>
        /// Requests without data must be discarded
        /// </summary>
        [TestMethod()]
        public void AddData_WithoutContent_ShouldBeDiscarded()
        {
            // Arrange
            using var manager = new BufferManager(game);

            // Act
            var emptyVertices = manager.AddVertexData("empty vertices", false, System.Array.Empty<VertexFont>());
            var emptyIndices = manager.AddIndexData("empty indices", false, []);
            var emptyInstances = manager.AddInstancingData<VertexInstancingData>("empty instances", false, 0);
            manager.CreateBuffers("empty group");

            // Assert
            Assert.HasCount(1, manager.GetVertexBufferDescriptors(), "Only the reserved descriptor must remain");
            Assert.IsEmpty(manager.GetIndexBufferDescriptors(), "No index descriptor must be created");
            Assert.IsEmpty(manager.GetInstancingBufferDescriptors(), "No instancing description must be created");
            Assert.IsFalse(emptyVertices.Ready, "The empty vertex descriptor must be discarded");
            Assert.IsFalse(emptyIndices.Ready, "The empty index descriptor must be discarded");
            Assert.IsFalse(emptyInstances.Ready, "The empty instancing descriptor must be discarded");
        }

        /// <summary>
        /// Instanced vertices must add the instancing inputs to their descriptor
        /// </summary>
        [TestMethod()]
        public void AddInstancedVertexData_ShouldLinkTheInstancingInputs()
        {
            // Arrange
            using var manager = new BufferManager(game);

            // Act
            var instancing = manager.AddInstancingData<VertexInstancingData>("instanced", true, 4);
            manager.AddVertexData("instanced vertices", false, new VertexFont[4], instancing);
            manager.CreateBuffers("instanced group");

            // Assert
            Assert.HasCount(2, manager.GetVertexBufferDescriptors(), "The reserved and the instanced descriptors must exist");

            var instancedDescriptor = manager.GetVertexBufferDescriptor(1);

            Assert.IsNotNull(instancedDescriptor.InstancingDescriptor, "The descriptor must link the instancing descriptor");
            Assert.AreEqual(0, instancedDescriptor.InstancingDescriptor.BufferDescriptionIndex, "The link must point to the instancing description");
            Assert.DoesNotContain(i => i.Classification == EngineInputClassification.PerInstanceData, instancedDescriptor.GetInput(false),
                "The non instanced input must not carry the instancing elements");
            Assert.HasCount(3, instancedDescriptor.GetInput(false), "The vertex type contributes three input elements");
            Assert.HasCount(13, instancedDescriptor.GetInput(true), "The instancing type contributes ten more input elements");
        }

        /// <summary>
        /// Removing vertices must reallocate the shared descriptor buffer
        /// </summary>
        [TestMethod()]
        public void RemoveVertexData_ShouldReallocateTheDescriptorBuffer()
        {
            // Arrange
            using var manager = new BufferManager(game);
            var first = manager.AddVertexData("first", false, new VertexFont[4]);
            manager.AddVertexData("second", false, new VertexFont[2]);
            manager.CreateBuffers("vertices group");

            var descriptor = manager.GetVertexBufferDescriptor(1);
            int stride = (int)descriptor.GetStride();
            int sizeBefore = (int)descriptor.SizeInBytes();

            // Act
            manager.RemoveVertexData(first);
            manager.CreateBuffers("vertices group");

            // Assert
            Assert.AreEqual(sizeBefore - 4 * stride, (int)descriptor.SizeInBytes(), "The removed vertices must be dropped from the buffer");
            Assert.HasCount(2, manager.GetVertexBuffers(), "The reallocation must reuse the reserved slot and the data slot");
            Assert.IsNotNull(manager.GetVertexBuffer(1), "The reallocated buffer must be created");
            Assert.IsFalse(manager.HasVertexBufferDescriptorsDirty(), "The reallocated descriptor must stay allocated");
        }

        /// <summary>
        /// Removing indices must reallocate the index buffer
        /// </summary>
        [TestMethod()]
        public void RemoveIndexData_ShouldReallocateTheIndexBuffer()
        {
            // Arrange
            using var manager = new BufferManager(game);
            var first = manager.AddIndexData("first indices", false, [0u, 1u, 2u, 3u]);
            manager.AddIndexData("second indices", false, [4u, 5u]);
            manager.CreateBuffers("indices group");

            var description = manager.GetIndexBufferDescription(0);
            int stride = (int)description.GetStride();
            int sizeBefore = (int)description.SizeInBytes();

            // Act
            manager.RemoveIndexData(first);
            manager.CreateBuffers("indices group");

            // Assert
            Assert.AreEqual(sizeBefore - 4 * stride, (int)description.SizeInBytes(), "The removed indices must be dropped from the buffer");
            Assert.HasCount(1, manager.GetIndexBuffers(), "The reallocation must reuse the same buffer slot");
            Assert.IsNotNull(manager.GetIndexBuffer(0), "The reallocated index buffer must be created");
            Assert.IsFalse(description.Dirty, "The reallocated description must stay allocated");
        }

        /// <summary>
        /// Removing instances must reallocate the instancing buffer
        /// </summary>
        [TestMethod()]
        public void RemoveInstancingData_ShouldReallocateTheInstancingBuffer()
        {
            // Arrange
            using var manager = new BufferManager(game);
            var first = manager.AddInstancingData<VertexInstancingData>("first instances", true, 4);
            manager.AddInstancingData<VertexInstancingData>("second instances", true, 2);
            manager.CreateBuffers("instances group");

            uint instancesBefore = manager.GetInstancingBufferDescription(0).Instances;

            // Act
            manager.RemoveInstancingData(first);
            manager.CreateBuffers("instances group");

            // Assert
            Assert.AreEqual(instancesBefore - 4u, manager.GetInstancingBufferDescription(0).Instances, "The removed instances must be dropped from the description");
            Assert.HasCount(2, manager.GetVertexBuffers(), "The reallocation must reuse the reserved slot and the instancing slot");
            Assert.IsNotNull(manager.GetVertexBuffer(1), "The reallocated instancing buffer must be created");
        }

        /// <summary>
        /// Null descriptors must be ignored by the removal requests
        /// </summary>
        [TestMethod()]
        public void RemoveData_WithNullDescriptors_ShouldNotQueueRequests()
        {
            // Arrange
            using var manager = new BufferManager(game);

            // Act
            manager.RemoveVertexData(null);
            manager.RemoveIndexData(null);
            manager.RemoveInstancingData(null);
            manager.CreateBuffers("null removal group");

            // Assert
            Assert.IsFalse(manager.HasPendingRequests, "Null descriptors must not queue any request");
            Assert.AreEqual(0, manager.PendingRequestCount, "Null descriptors must not be counted");
            Assert.HasCount(1, manager.GetVertexBufferDescriptors(), "Only the reserved descriptor must remain");
            Assert.IsEmpty(manager.GetIndexBufferDescriptors(), "No index descriptor must be created");
        }

        /// <summary>
        /// Dynamic and static data must live in different descriptors
        /// </summary>
        [TestMethod()]
        public void AddDynamicVertexData_ShouldUseADedicatedDescriptor()
        {
            // Arrange
            using var manager = new BufferManager(game);

            // Act
            manager.AddVertexData("static vertices", false, new VertexFont[4]);
            manager.AddVertexData("dynamic vertices", true, new VertexFont[4]);
            manager.CreateBuffers("mixed group");

            // Assert
            int staticSlot = manager.FindVertexBufferDescription<VertexFont>(false);
            int dynamicSlot = manager.FindVertexBufferDescription<VertexFont>(true);

            Assert.AreEqual(-1, manager.FindVertexBufferDescription<VertexPosition>(false), "An unused vertex type must not be found");
            Assert.HasCount(3, manager.GetVertexBuffers(), "One buffer per descriptor, the reserved one stays empty");
            Assert.IsGreaterThan(0, staticSlot, "The static descriptor must be created after the reserved one");
            Assert.IsGreaterThan(0, dynamicSlot, "The dynamic descriptor must be created after the reserved one");
            Assert.AreNotEqual(staticSlot, dynamicSlot, "Static and dynamic data must live in different descriptors");
            Assert.IsFalse(manager.GetVertexBufferDescriptor(staticSlot).Dynamic, "The static slot must report a static descriptor");
            Assert.IsTrue(manager.GetVertexBufferDescriptor(dynamicSlot).Dynamic, "The dynamic slot must report a dynamic descriptor");
        }

        /// <summary>
        /// The copy must carry the descriptors and their buffers into a new manager
        /// </summary>
        [TestMethod()]
        public void Copy_ShouldCreateAnIndependentManager()
        {
            // Arrange
            using var manager = new BufferManager(game);
            manager.AddVertexData("copied vertices", false, new VertexFont[4]);
            manager.AddIndexData("copied indices", false, [0u, 1u, 2u]);
            manager.AddInstancingData<VertexInstancingData>("copied instances", true, 4);
            manager.CreateBuffers("source group");

            // Act
            using var copy = manager.Copy();

            // Assert
            Assert.IsTrue(copy.Initilialized, "The copy must be initialized");
            Assert.HasCount(manager.GetVertexBufferDescriptors().Length, copy.GetVertexBufferDescriptors(), "The vertex descriptions must be copied");
            Assert.HasCount(manager.GetIndexBufferDescriptors().Length, copy.GetIndexBufferDescriptors(), "The index descriptions must be copied");
            Assert.HasCount(manager.GetVertexBuffers().Length, copy.GetVertexBuffers(), "The vertex buffers must be copied");
            Assert.HasCount(manager.GetIndexBuffers().Length, copy.GetIndexBuffers(), "The index buffers must be copied");
            Assert.AreEqual(manager.GetVertexBufferDescriptor(1).SizeInBytes(), copy.GetVertexBufferDescriptor(1).SizeInBytes(), "The copied descriptor must keep its size");
            Assert.IsFalse(copy.HasVertexBufferDescriptorsDirty(), "The copied descriptors must stay allocated");
            Assert.IsNotNull(manager.GetVertexBuffer(1), "The source manager must keep its buffers");
        }

        /// <summary>
        /// Disposal must release every managed buffer and descriptor
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldReleaseEveryBuffer()
        {
            // Arrange
            var manager = new BufferManager(game);
            manager.AddVertexData("disposed vertices", false, new VertexFont[4]);
            manager.AddIndexData("disposed indices", false, [0, 1, 2]);
            manager.CreateBuffers("disposed group");

            // Act
            manager.Dispose();

            // Assert
            Assert.IsEmpty(manager.GetVertexBuffers(), "The vertex buffers must be released");
            Assert.IsEmpty(manager.GetIndexBuffers(), "The index buffers must be released");
            Assert.IsEmpty(manager.GetVertexBufferDescriptors(), "The vertex descriptions must be released");
            Assert.IsEmpty(manager.GetIndexBufferDescriptors(), "The index descriptions must be released");
            Assert.IsEmpty(manager.GetInstancingBufferDescriptors(), "The instancing descriptions must be released");
            Assert.IsEmpty(manager.GetVertexBufferBindings(), "The vertex bindings must be released");
            Assert.IsFalse(manager.Initilialized, "The disposed manager must report itself as uninitialized");
            Assert.IsFalse(manager.HasPendingRequests, "The disposed manager must not report pending requests");

            // Act: a second disposal must be a no-op
            manager.Dispose();

            // Assert
            Assert.IsEmpty(manager.GetVertexBuffers(), "The second disposal must not break the manager");
            Assert.IsFalse(manager.HasPendingRequests, "The pending requests must stay empty after disposing twice");
        }

        /// <summary>
        /// The description lookups must report the created descriptions
        /// </summary>
        [TestMethod()]
        public void GetDescriptions_ShouldReportTheCreatedDescriptors()
        {
            // Arrange
            using var manager = new BufferManager(game);
            manager.AddIndexData("lookup indices", false, [0, 1, 2]);
            manager.CreateBuffers("lookup group");

            // Act
            var indexDescription = manager.GetIndexBufferDescription(0);
            var vertexDescription = manager.GetVertexBufferDescriptor(0);

            // Assert
            Assert.IsNotNull(indexDescription, "The created index description must be returned");
            Assert.IsFalse(indexDescription.Dynamic, "The created index description must be static");
            Assert.IsNotNull(vertexDescription, "The reserved vertex description must be returned");
            Assert.IsNull(manager.GetVertexBuffer(0), "The reserved slot stays empty until its descriptor is requested");
            Assert.HasCount(1, manager.GetIndexBuffers(), "One index buffer must be created");
        }
    }
}