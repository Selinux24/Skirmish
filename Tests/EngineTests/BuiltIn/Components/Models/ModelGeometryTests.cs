using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Models
{
    /// <summary>
    /// Tests for the model geometry paths
    /// </summary>
    /// <remarks>
    /// These tests drive the model through a real box mesh built from scratch, so they cover the
    /// geometry initialization, the animation controller, the drawing loops, the state contract
    /// and the picking hits that the asset-less tests cannot reach.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModelGeometryTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Model geometry unit testing game");

            scene = new Scene(game);
            scene.Camera.Update(game.GameTime);
        }

        //ReadAssets builds its drawing data through awaits over GPU work. After the D3D device is
        //created, thread pool work items queued from the main thread can be lost, so the read is
        //launched in a Task.Run and awaited with a blocking wait (async continuations would be
        //scheduled on the broken pool and never resume). The timeout keeps any residual hang from
        //blocking the run
        const int ReadAssetsTimeoutMs = 30_000;

        Model ReadModel(string name = "model")
        {
            var box = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var description = new ModelDescription
            {
                Content = ContentDescription.FromContentData(VertexData.FromDescriptor(box), box.Indices, MaterialPhongContent.Default),
            };

            var model = new Model(scene, name, name);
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

        /// <summary>
        /// Reading assets with geometry must build the meshes and the animation controller
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldBuildTheModelGeometry()
        {
            // Arrange && Act
            var model = ReadModel();

            try
            {
                // Assert
                Assert.IsTrue(model.Active, "The model must start active");
                Assert.IsTrue(model.Visible, "The model must start visible");
                Assert.IsNotNull(model.AnimationController, "The animation controller must be built with the geometry");
                Assert.IsNotEmpty(model.GetPoints(), "The model must expose the box points");
                Assert.IsNotNull(model.GetDrawingData(LevelOfDetail.High), "The high drawing data must be registered");

                var box = model.GetBoundingBox();
                Assert.IsTrue(box.Size.X > 0f && box.Size.Y > 0f && box.Size.Z > 0f, "The bounding box must cover the box mesh");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Initializing assets must upload the mesh buffers without exceptions
        /// </summary>
        [TestMethod()]
        public void InitializeAssets_ShouldInitializeTheMeshes()
        {
            // Arrange
            var model = ReadModel();

            try
            {
                // Act
                RunSync(model.InitializeAssets());

                // Assert
                Assert.IsNotEmpty(model.GetPoints(), "The initialized model must keep its points");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Updating must drive the animation controller and keep the model active
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepTheModelActive()
        {
            // Arrange
            var model = ReadModel();
            var context = new UpdateContext { GameTime = game.GameTime };

            try
            {
                // Act
                model.Update(context);

                // Assert
                Assert.IsTrue(model.Active, "An active model must stay active while updating");
                Assert.IsNotNull(model.AnimationController, "The animation controller must survive the update");
                Assert.IsNotEmpty(model.GetPoints(), "The update must not drop the geometry");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// Drawing a visible model with a drawer mode must draw the box mesh
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldDrawTheVisibleMesh()
        {
            // Arrange
            var model = ReadModel();
            //The mesh buffers must be uploaded and processed for the mesh to be ready to draw
            RunSync(model.InitializeAssets());
            game.BufferManager.CreateBuffers("model geometry tests");
            //The drawing data is only bound once the level of detail resolves
            model.SetLOD(Vector3.Zero);
            //The built-in shader statics are shared across the game instances of the suite, so a
            //real device context could bind a buffer of another device and fault; a mocked context
            //keeps the draw order-independent
            var device = new Mock<IEngineDeviceContext>();
            var camera = scene.Camera;
            var context = new DrawContext
            {
                Camera = camera,
                DrawerMode = DrawerModes.Forward | DrawerModes.OpaqueOnly,
                PassContext = new PassContext { DeviceContext = device.Object },
            };
            var shadowsContext = new DrawContextShadows
            {
                Camera = camera,
                PassContext = new PassContext { DeviceContext = device.Object },
            };

            try
            {
                // Act
                var drawn = model.Draw(context);
                var discarded = model.Draw(new DrawContext
                {
                    Camera = camera,
                    DrawerMode = DrawerModes.Forward,
                    PassContext = new PassContext { DeviceContext = device.Object },
                });
                var shadows = model.DrawShadows(shadowsContext);

                // Assert
                Assert.IsTrue(drawn, "The visible opaque box mesh must draw in the opaque forward stage");
                Assert.IsFalse(discarded, "A draw stage without a blend contract must discard the mesh");
                Assert.IsFalse(shadows, "Without a shadow map the model must not cast shadows");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// A hidden model must neither draw nor cast shadows
        /// </summary>
        [TestMethod()]
        public void Draw_HiddenModel_ShouldDrawNothing()
        {
            // Arrange
            var model = ReadModel();
            model.Visible = false;

            try
            {
                // Act && Assert
                Assert.IsFalse(model.Draw(new DrawContext { DrawerMode = DrawerModes.Forward }), "A hidden model must not draw");
                Assert.IsFalse(model.DrawShadows(new DrawContextShadows { Camera = scene.Camera }), "A hidden model must not cast shadows");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// The game state must round-trip through the model
        /// </summary>
        [TestMethod()]
        public void State_ShouldRoundTrip()
        {
            // Arrange
            var model = ReadModel();

            try
            {
                // Act
                var state = (ModelState)model.GetState();
                Assert.AreEqual("model", state.Name, "The captured state must carry the model name");
                state.Name = "renamed";
                state.TextureIndex = 3;
                model.SetState(state);

                // Assert
                Assert.AreEqual("renamed", model.Name, "The name must be restored from the state");
                Assert.AreEqual(3u, model.TextureIndex, "The texture index must be restored from the state");
                Assert.IsTrue(model.Active, "The active flag must be restored from the state");
                Assert.IsTrue(model.Visible, "The visible flag must be restored from the state");
                Assert.IsNotNull(model.AnimationController, "The animation controller state must be restorable");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// The level of detail must resolve against the registered meshes
        /// </summary>
        [TestMethod()]
        public void SetLOD_ShouldResolveAgainstTheMeshes()
        {
            // Arrange
            var model = ReadModel();

            try
            {
                // Act
                model.SetLOD(Vector3.Zero);

                // Assert
                Assert.AreNotEqual(LevelOfDetail.None, model.LevelOfDetail, "The level of detail must resolve to a registered mesh");
                Assert.IsNotNull(model.GetDrawingData(model.LevelOfDetail), "The resolved level of detail must expose drawing data");
                Assert.IsNull(model.SkinningData, "The content carries no animation, so the skinning data stays null");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// The picking hull flags must drive the picking geometry and the ray hits
        /// </summary>
        [TestMethod()]
        public void Picking_ShouldHitTheBoxMesh()
        {
            // Arrange
            var model = ReadModel();
            model.PickingHull = PickingHullTypes.Geometry;
            var ray = new PickingRay(new Ray(Vector3.Zero - Vector3.UnitZ * 10, Vector3.UnitZ), PickingHullTypes.Geometry | PickingHullTypes.Coarse);

            try
            {
                // Act
                var nearest = model.PickNearest(in ray, out PickingResult<Triangle> nearestResult);
                var first = model.PickFirst(in ray, out PickingResult<Triangle> firstResult);
                var all = model.PickAll(in ray, out PickingResult<Triangle>[] results);

                // Assert
                Assert.IsTrue(nearest, "The ray must hit the box mesh");
                Assert.IsLessThan(float.MaxValue, nearestResult.Distance, "The nearest result must carry a distance");
                Assert.IsTrue(first, "The ray must hit the box mesh");
                Assert.IsLessThan(float.MaxValue, firstResult.Distance, "The first result must carry a distance");
                Assert.IsTrue(all, "The ray must hit the box mesh");
                Assert.IsNotEmpty(results, "The picking results must not be empty");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// The coarse hull must expose the bounding volume triangles
        /// </summary>
        [TestMethod()]
        public void GetGeometry_CoarseHull_ShouldReturnTheVolumeTriangles()
        {
            // Arrange
            var model = ReadModel();
            model.PickingHull = PickingHullTypes.Coarse;

            try
            {
                // Act && Assert
                Assert.HasCount(12, model.GetGeometry(PickingMode.Picking), "The coarse hull must expose the box volume triangles");
            }
            finally
            {
                model.Dispose();
            }
        }

        /// <summary>
        /// The sphere intersection must reach the mesh geometry
        /// </summary>
        [TestMethod()]
        public void Intersects_ShouldReachTheMeshGeometry()
        {
            // Arrange
            var model = ReadModel();

            try
            {
                // Act
                var hit = model.Intersects(new IntersectionVolumeSphere(Vector3.Zero, 1), out PickingResult<Triangle> result);
                var volume = model.GetIntersectionVolume(IntersectDetectionMode.Mesh);

                // Assert
                Assert.IsTrue(hit, "The sphere must hit the box mesh");
                Assert.IsLessThan(float.MaxValue, result.Distance, "The intersection result must carry a distance");
                Assert.IsInstanceOfType<IntersectionVolumeMesh>(volume, "The mesh mode must return the mesh volume");
            }
            finally
            {
                model.Dispose();
            }
        }
    }
}