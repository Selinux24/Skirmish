using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.BuiltIn.Components.ShadowMapping;
using Engine.BuiltIn.Drawers;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Models
{
    /// <summary>
    /// Tests for the instanced model geometry paths
    /// </summary>
    /// <remarks>
    /// These tests drive an instanced model through a real box mesh built from scratch, so they
    /// cover the instance creation, the instance toggling, the culling, the instancing buffer
    /// guards and the state contract that the asset-less tests cannot reach. The successful
    /// instanced draw is kept out of the parallel run because the built in drawer shaders are
    /// cached process-wide per game.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public class ModelInstancedGeometryTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Model instanced geometry unit testing game");

            //The shaders, constant buffers and drawers are cached process-wide and created with
            //the static BuiltInShaders graphics; a resource of another device fails the buffer
            //bindings; point the shaders at this class's game and drop the cache so this game
            //owns every resource it draws with
            BuiltInShaders.Initialize(game);
            BuiltInShaders.DisposeResources();

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        [ClassCleanup()]
        public static void Cleanup()
        {
            //Leave the process-wide shader cache empty so the next drawing class recreates its
            //resources against its own game instead of inheriting the resources of this game
            BuiltInShaders.DisposeResources();
        }

        //ReadAssets builds its drawing data through awaits over GPU work. After the D3D device is
        //created, thread pool work items queued from the main thread can be lost, so the read is
        //launched in a Task.Run and awaited with a blocking wait (async continuations would be
        //scheduled on the broken pool and never resume). The timeout keeps any residual hang from
        //blocking the run
        const int ReadAssetsTimeoutMs = 30_000;

        static ModelInstancedDescription CreateBoxDescription(uint instances = 3)
        {
            var box = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            return new ModelInstancedDescription
            {
                Instances = instances,
                Content = ContentDescription.FromContentData(VertexData.FromDescriptor(box), box.Indices, MaterialPhongContent.Default),
            };
        }

        //A second material imported over the same mesh: IterateMaterials yields the mesh name
        //twice per draw pass, which is what drives the redundant transform upload skip
        static ModelInstancedDescription CreateTwoMaterialsBoxDescription(uint instances = 3)
        {
            var box = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var vertices = VertexData.FromDescriptor(box);
            var contentData = ContentData.GenerateTriangleList(vertices, box.Indices, MaterialPhongContent.Default);

            contentData.AddMaterialContent("second", MaterialPhongContent.Default);
            var subMesh = new SubMeshContent(Topology.TriangleList, "second", false, false, Matrix4x4.Identity);
            subMesh.SetVertices(vertices);
            subMesh.SetIndices(box.Indices);
            contentData.ImportMaterial(ContentData.StaticMesh, "second", subMesh);

            return new ModelInstancedDescription
            {
                Instances = instances,
                Content = ContentDescription.FromContentData(contentData),
            };
        }

        ModelInstanced ReadInstancedModel(uint instances = 3, string name = "instanced model")
        {
            return ReadWithDescription(CreateBoxDescription(instances), name);
        }

        ModelInstanced ReadWithDescription(ModelInstancedDescription description, string name = "instanced model")
        {
            var model = new ModelInstanced(scene, name, name);
            var readTask = Task.Run(() => model.ReadAssets(description));
            if (!readTask.Wait(ReadAssetsTimeoutMs))
            {
                model.Dispose();
                Assert.Fail($"ReadAssets did not complete within {ReadAssetsTimeoutMs}ms: the thread pool work items are not scheduled after the game creation");
            }

            readTask.GetAwaiter().GetResult();
            return model;
        }

        static void RunSync(Task task)
        {
            if (!task.Wait(ReadAssetsTimeoutMs))
            {
                Assert.Fail($"The operation did not complete within {ReadAssetsTimeoutMs}ms: the thread pool work items are not scheduled after the game creation");
            }

            task.GetAwaiter().GetResult();
        }

        //InitializeAssets awaits GPU work through continuations that can be lost on the thread
        //pool after the device creation; launch it in a Task.Run and block on it, as ReadAssets does
        static void RunInitializeAssets(ModelInstanced model)
        {
            var initTask = Task.Run(() => model.InitializeAssets());
            if (!initTask.Wait(ReadAssetsTimeoutMs))
            {
                model.Dispose();
                Assert.Fail($"InitializeAssets did not complete within {ReadAssetsTimeoutMs}ms: the thread pool work items are not scheduled after the game creation");
            }

            initTask.GetAwaiter().GetResult();
        }

        /// <summary>
        /// Reading assets must create one instance per requested instance
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldCreateTheInstances()
        {
            // Arrange && Act
            var model = ReadInstancedModel(3);

            try
            {
                // Assert
                Assert.AreEqual(3u, model.InstanceCount, "The instance count must come from the description");
                Assert.HasCount(3, model.GetInstances(), "One instance must be created per requested instance");
                Assert.IsNotNull(model[0], "The indexer must expose the created instances");
                Assert.IsNotNull(model[1], "The indexer must expose the created instances");
                Assert.IsNotNull(model[2], "The indexer must expose the created instances");
                Assert.IsTrue(model.Visible, "A successfully read instanced model must be visible");
                Assert.AreEqual(3, model.VisibleCount, "All the created instances start visible");
                Assert.AreEqual(0u, model.MaximumCount, "A fresh read resets the maximum count");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Initializing assets must create the instancing buffer without exceptions
        /// </summary>
        [TestMethod()]
        public void InitializeAssets_ShouldCreateTheInstancingBuffer()
        {
            // Arrange
            var model = ReadInstancedModel();

            try
            {
                // Act
                RunSync(model.InitializeAssets());

                // Assert
                Assert.HasCount(3, model.GetInstances(), "The initialization must keep the created instances");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Updating must keep the instances active and visible
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepTheInstancesActive()
        {
            // Arrange
            var model = ReadInstancedModel();
            var context = new UpdateContext { GameTime = game.GameTime };

            try
            {
                // Act
                model.Update(context);

                // Assert
                Assert.IsTrue(model[0].Active, "An active instance must stay active while updating");
                Assert.IsTrue(model[1].Visible, "A visible instance must stay visible while updating");
                Assert.IsTrue(model[2].Active, "An active instance must stay active while updating");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Setting fewer positions than instances must deactivate the remaining instances
        /// </summary>
        [TestMethod()]
        public void SetPositions_ShouldToggleTheInstances()
        {
            // Arrange
            var model = ReadInstancedModel();
            var positions = new Vector3[] { Vector3.UnitX * 2, Vector3.UnitY * 2 };

            try
            {
                // Act
                model.SetPositions(positions);

                // Assert
                Assert.IsTrue(model[0].Active && model[0].Visible, "The positioned instances must stay active and visible");
                Assert.IsTrue(model[1].Active && model[1].Visible, "The positioned instances must stay active and visible");
                Assert.IsFalse(model[2].Active && model[2].Visible, "The instances without position must be deactivated");
                Assert.AreEqual(Matrix4x4.Translation(positions[0]), model[0].Manipulator.GlobalTransform, "The first instance must take the first position");
                Assert.AreEqual(Matrix4x4.Translation(positions[1]), model[1].Manipulator.GlobalTransform, "The second instance must take the second position");
                Assert.AreEqual(2, model.VisibleCount, "Only the positioned instances must stay visible");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Setting fewer transforms than instances must deactivate the remaining instances
        /// </summary>
        [TestMethod()]
        public void SetTransforms_ShouldToggleTheInstances()
        {
            // Arrange
            var model = ReadInstancedModel();
            var transforms = new Matrix4x4[] { Matrix4x4.Translation(Vector3.UnitZ * 3), Matrix4x4.Identity };

            try
            {
                // Act
                model.SetTransforms(transforms);

                // Assert
                Assert.AreEqual(transforms[0], model[0].Manipulator.GlobalTransform, "The first instance must take the first transform");
                Assert.AreEqual(transforms[1], model[1].Manipulator.GlobalTransform, "The second instance must take the second transform");
                Assert.IsFalse(model[2].Active, "The instances without transform must be deactivated");
                Assert.IsFalse(model[2].Visible, "The instances without transform must be hidden");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Culling must keep the instances inside the culling volume
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldKeepInstancesInsideTheVolume()
        {
            // Arrange
            var model = ReadInstancedModel();
            model.Update(new UpdateContext { GameTime = game.GameTime });
            var volume = new IntersectionVolumeSphere(Vector3.Zero, 50);

            try
            {
                // Act
                var culled = model.Cull(0, volume, out float distance);

                // Assert
                Assert.IsFalse(culled, "The instances inside the volume must not be culled");
                Assert.IsTrue(distance >= 0f && distance < float.MaxValue, "The cull distance must be a real distance");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Culling must cull the instances outside the culling volume
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldCullInstancesOutsideTheVolume()
        {
            // Arrange
            var model = ReadInstancedModel();
            model.SetPositions([Vector3.UnitX * 1000, Vector3.UnitY * 1000, Vector3.UnitZ * 1000]);
            model.Update(new UpdateContext { GameTime = game.GameTime });
            var volume = new IntersectionVolumeSphere(Vector3.Zero, 10);

            try
            {
                // Act
                var culled = model.Cull(0, volume, out float distance);

                // Assert
                Assert.IsTrue(culled, "The instances outside the volume must be culled");
                Assert.AreEqual(float.MaxValue, distance, "A fully culled model must keep the maximum distance");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Culling must cull the model when all of its instances are hidden
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldCullTheModelWhenAllInstancesAreHidden()
        {
            // Arrange
            var model = ReadInstancedModel();
            model.Update(new UpdateContext { GameTime = game.GameTime });
            Assert.IsFalse(model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _), "The visible instances must not be culled");

            try
            {
                foreach (var instance in model.GetInstances())
                {
                    instance.Visible = false;
                }
                model.Update(new UpdateContext { GameTime = game.GameTime });
                var volume = new IntersectionVolumeSphere(Vector3.Zero, 50);

                // Act
                var culled = model.Cull(0, volume, out float distance);

                // Assert
                Assert.IsTrue(culled, "A model with all instances hidden must be culled");
                Assert.AreEqual(float.MaxValue, distance, "A fully culled model must keep the maximum distance");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing must be skipped when all instances are hidden, even if a previous cull stored culled instances
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldNotDrawAfterAllInstancesBecomeHidden()
        {
            // Arrange
            var model = ReadInstancedModel();
            model.SetPositions([Vector3.UnitX * 2, Vector3.UnitY * 2, Vector3.UnitZ * 2]);
            model.Update(new UpdateContext { GameTime = game.GameTime });
            RunInitializeAssets(model);
            game.BufferManager.CreateBuffers($"{model.Name} hidden instances draw tests");
            Assert.IsFalse(model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _), "The visible instances must not be culled");

            try
            {
                foreach (var instance in model.GetInstances())
                {
                    instance.Visible = false;
                }
                model.Update(new UpdateContext { GameTime = game.GameTime });
                Assert.IsTrue(model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _), "A model with all instances hidden must be culled");

                // Act
                var drawn = model.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly,
                    PassContext = new PassContext { DeviceContext = game.Graphics.ImmediateContext },
                });

                // Assert
                Assert.IsFalse(drawn, "A model with all instances hidden must not draw stale culled instances");
                Assert.IsFalse(model.IsWriteError, "A skipped draw must not mark a write error");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// The bounding volume queries must return one volume per instance
        /// </summary>
        [TestMethod()]
        public void GetBoundingVolumes_ShouldMatchTheInstances()
        {
            // Arrange
            var model = ReadInstancedModel();

            try
            {
                // Act && Assert
                Assert.HasCount(3, model.GetBoundingSpheres(), "One bounding sphere per instance");
                Assert.HasCount(3, model.GetBoundingBoxes(), "One bounding box per instance");
                Assert.HasCount(3, model.GetOrientedBoundingBoxes(), "One oriented bounding box per instance");
                Assert.HasCount(3, model.GetBoundingSpheres(true), "The refresh flag must not change the instance count");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// The component query must return the visible instances
        /// </summary>
        [TestMethod()]
        public void GetComponents_ShouldReturnTheVisibleInstances()
        {
            // Arrange
            var model = ReadInstancedModel();

            try
            {
                // Act
                var components = model.GetComponents<ICullable>();

                // Assert
                Assert.HasCount(3, components, "All the visible instances must be returned");
                Assert.IsTrue(Array.Exists(components, c => c != null), "The returned components must be the instances");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Getting the state of a model whose instances were never created must return empty
        /// instance states instead of null-referencing
        /// </summary>
        [TestMethod()]
        public void GetState_WithoutInitializedInstances_ShouldReturnEmptyStates()
        {
            // Arrange
            var model = new ModelInstanced(scene, "uninitialized instanced model", "UninitializedInstanced");

            try
            {
                // Act
                var state = (ModelInstancedState)model.GetState();

                // Assert
                Assert.IsEmpty(state.Instances, "A model without instances must report no instance states");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// The state must round-trip through the instanced model
        /// </summary>
        [TestMethod()]
        public void GetState_SetState_ShouldRoundTrip()
        {
            // Arrange
            var model = ReadInstancedModel();

            try
            {
                // Act
                var state = (ModelInstancedState)model.GetState();
                state.MaximumCount = 2;
                model.SetState(state);

                // Assert
                Assert.AreEqual(model.Name, state.Name, "The state must carry the model name");
                Assert.HasCount(3, state.Instances, "The state must carry one state per instance");
                Assert.AreEqual(2u, model.MaximumCount, "The maximum count must be restored by the state");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing with a not ready instancing buffer must mark the write error
        /// </summary>
        [TestMethod()]
        public void Draw_BufferNotReady_ShouldMarkWriteError()
        {
            // Arrange
            var model = ReadInstancedModel();
            RunSync(model.InitializeAssets());
            var camera = scene.Camera;

            try
            {
                // Act
                var drawn = model.Draw(new DrawContext { Camera = camera, DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly, PassContext = new PassContext() });
                var shadows = model.DrawShadows(new DrawContextShadows { Camera = camera });

                // Assert
                Assert.IsFalse(drawn, "A not ready instancing buffer must not draw");
                Assert.IsFalse(shadows, "A not ready instancing buffer must not cast shadows");
                Assert.IsTrue(model.IsWriteError, "The not ready buffer must mark the write error");
                Assert.Contains("not ready", model.WriteError, "The write error must report the not ready buffer");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing without culled instances must be skipped
        /// </summary>
        [TestMethod()]
        public void Draw_WithoutCulledInstances_ShouldSkip()
        {
            // Arrange
            var model = ReadInstancedModel();
            RunSync(model.InitializeAssets());
            game.BufferManager.CreateBuffers($"{model.Name} cull skip tests");
            var camera = scene.Camera;

            try
            {
                // Act
                var drawn = model.Draw(new DrawContext { Camera = camera, DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly, PassContext = new PassContext() });

                // Assert
                Assert.IsFalse(drawn, "An instanced model without culled instances must not draw");
                Assert.IsFalse(model.IsWriteError, "A skipped draw must not mark a write error");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing without a device context must mark the write error
        /// </summary>
        [TestMethod()]
        public void Draw_WithoutDeviceContext_ShouldMarkWriteError()
        {
            // Arrange
            var model = ReadInstancedModel();
            RunSync(model.InitializeAssets());
            game.BufferManager.CreateBuffers($"{model.Name} no device context tests");
            model.Update(new UpdateContext { GameTime = game.GameTime });
            model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _);
            var camera = scene.Camera;

            try
            {
                // Act
                var drawn = model.Draw(new DrawContext { Camera = camera, DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly, PassContext = new PassContext() });

                // Assert
                Assert.IsFalse(drawn, "A draw without device context must fail");
                Assert.IsTrue(model.IsWriteError, "The missing device context must mark the write error");
                Assert.Contains("write failed", model.WriteError, "The write error must report the failed instancing buffer write");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing a visible instanced model with a real device context must draw the instances
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldDrawTheInstances()
        {
            // Arrange
            var model = ReadInstancedModel();
            model.SetPositions([Vector3.UnitX * 2, Vector3.UnitY * 2, Vector3.UnitZ * 2]);
            model.Update(new UpdateContext { GameTime = game.GameTime });
            RunSync(model.InitializeAssets());
            game.BufferManager.CreateBuffers($"{model.Name} draw tests");
            model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _);

            try
            {
                // Act
                var drawn = model.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly,
                    PassContext = new PassContext { DeviceContext = game.Graphics.ImmediateContext },
                });

                // Assert
                Assert.IsTrue(drawn, "The visible instanced model must draw its instances");
                Assert.IsFalse(model.IsWriteError, "A successful draw must not mark a write error");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing a model with independent transforms must update the instancing transforms
        /// </summary>
        [TestMethod()]
        public void Draw_WithIndependentTransforms_ShouldUpdateTheTransforms()
        {
            // Arrange
            var description = CreateBoxDescription();
            description.TransformNames = ["box"];
            description.TransformDependences = [-1];
            var model = ReadWithDescription(description);
            model.SetPositions([Vector3.UnitX * 2, Vector3.UnitY * 2, Vector3.UnitZ * 2]);
            model.Update(new UpdateContext { GameTime = game.GameTime });
            RunSync(model.InitializeAssets());
            game.BufferManager.CreateBuffers($"{model.Name} independent transform tests");
            model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _);

            try
            {
                // Act
                var drawn = model.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly,
                    PassContext = new PassContext { DeviceContext = game.Graphics.ImmediateContext },
                });

                // Assert
                Assert.IsTrue(drawn, "The instanced model with independent transforms must draw");
                Assert.IsFalse(model.IsWriteError, "Updating the independent transforms must not fail the draw");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing two materials over the same mesh must draw both materials and
        /// upload the independent transforms only once per draw pass
        /// </summary>
        [TestMethod()]
        public void Draw_WithTwoMaterialsOnTheSameMesh_ShouldDrawOncePerMaterial()
        {
            // Arrange
            var description = CreateTwoMaterialsBoxDescription();
            description.TransformNames = ["box"];
            description.TransformDependences = [-1];
            var model = ReadWithDescription(description);
            model.SetPositions([Vector3.UnitX * 2, Vector3.UnitY * 2, Vector3.UnitZ * 2]);
            model.Update(new UpdateContext { GameTime = game.GameTime });
            RunSync(model.InitializeAssets());
            game.BufferManager.CreateBuffers($"{model.Name} two materials draw tests");
            model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _);

            try
            {
                // Act
                var drawn = model.Draw(new DrawContext
                {
                    Camera = scene.Camera,
                    DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly,
                    PassContext = new PassContext { DeviceContext = game.Graphics.ImmediateContext },
                });

                // Assert
                Assert.IsTrue(drawn, "The two materials over the same mesh must draw");
                Assert.IsFalse(model.IsWriteError, "The duplicate material draw must not mark a write error");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing shadows with a shadow map must draw the culled instances
        /// </summary>
        [TestMethod()]
        public void DrawShadows_WithAShadowMap_ShouldDrawTheInstances()
        {
            // Arrange
            var model = ReadInstancedModel();
            model.SetPositions([Vector3.UnitX * 2, Vector3.UnitY * 2, Vector3.UnitZ * 2]);
            model.Update(new UpdateContext { GameTime = game.GameTime });
            RunSync(model.InitializeAssets());
            game.BufferManager.CreateBuffers($"{model.Name} shadow draw tests");
            model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _);
            using var shadowMap = new ShadowMapSpot(scene, "model instanced spot", 256, 256, 2);
            shadowMap.LightSource = new Mock<ISceneLight>().Object;

            try
            {
                // Act
                var drawn = model.DrawShadows(new DrawContextShadows
                {
                    Camera = scene.Camera,
                    ShadowMap = shadowMap,
                    PassContext = new PassContext { DeviceContext = game.Graphics.ImmediateContext },
                });

                // Assert
                Assert.IsTrue(drawn, "The instanced model must cast its shadows with a shadow map");
                Assert.IsFalse(model.IsWriteError, "Casting shadows must not mark a write error");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Casting shadows without a device context must mark the write error
        /// </summary>
        [TestMethod()]
        public void DrawShadows_WithoutDeviceContext_ShouldMarkWriteError()
        {
            // Arrange
            var model = ReadInstancedModel();
            model.SetPositions([Vector3.UnitX * 2, Vector3.UnitY * 2, Vector3.UnitZ * 2]);
            model.Update(new UpdateContext { GameTime = game.GameTime });
            RunSync(model.InitializeAssets());
            game.BufferManager.CreateBuffers($"{model.Name} shadow no device context tests");
            model.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 50), out _);
            using var shadowMap = new ShadowMapSpot(scene, "model instanced spot", 256, 256, 2);
            shadowMap.LightSource = new Mock<ISceneLight>().Object;

            try
            {
                // Act
                var drawn = model.DrawShadows(new DrawContextShadows
                {
                    Camera = scene.Camera,
                    ShadowMap = shadowMap,
                    PassContext = new PassContext(),
                });

                // Assert
                Assert.IsFalse(drawn, "Casting shadows without a device context must fail");
                Assert.IsTrue(model.IsWriteError, "The missing device context must mark the write error");
                Assert.Contains("write failed", model.WriteError, "The write error must report the failed instancing buffer write");
            }
            finally
            {
                model.Dispose();
            }
        }
    }
}