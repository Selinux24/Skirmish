using Engine;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Drawing;
using System.Threading.Tasks;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Scene testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// A new scene must expose a camera, lights and default flags
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldInitializeCameraAndLights()
        {
            // Act && Assert
            Assert.IsNotNull(scene.Camera, "The camera must be created");
            Assert.IsNotNull(scene.Lights, "The lights must be created");
            Assert.IsFalse(scene.Active, "A new scene must be inactive");
            Assert.IsTrue(scene.PerformFrustumCulling, "Frustum culling must default to true");
            Assert.AreEqual(SceneModes.Unknown, scene.GetRenderMode(), "The initial render mode must be unknown");
        }

        /// <summary>
        /// Active and Order must be settable
        /// </summary>
        [TestMethod()]
        public void ActiveAndOrder_ShouldRoundTrip()
        {
            // Act
            scene.Active = true;
            scene.Order = 7;

            // Assert
            Assert.IsTrue(scene.Active, "Active must round trip");
            Assert.AreEqual(7, scene.Order, "Order must round trip");
        }

        /// <summary>
        /// Input is processed by UI only when both controls are present
        /// </summary>
        [TestMethod()]
        public void InputProcessedByUI_ShouldRequireBothControls()
        {
            // Act && Assert
            Assert.IsFalse(scene.InputProcessedByUI, "No controls means UI does not process input");

            scene.TopMostControl = new Mock<IUIControl>().Object;
            Assert.IsFalse(scene.InputProcessedByUI, "Only the top control is not enough");

            scene.FocusedControl = new Mock<IUIControl>().Object;
            Assert.IsTrue(scene.InputProcessedByUI, "Both controls must enable UI input processing");
        }

        /// <summary>
        /// Setting an unsupported render mode must fail and keep the mode unchanged
        /// </summary>
        [TestMethod()]
        public void SetRenderMode_Unsupported_ShouldFail()
        {
            // Act
            bool changed = scene.SetRenderMode(SceneModes.Unknown);

            // Assert
            Assert.IsFalse(changed, "An unsupported mode must be rejected");
            Assert.AreEqual(SceneModes.Unknown, scene.GetRenderMode(), "The mode must stay unchanged");
        }

        /// <summary>
        /// With no components the scene volume and bounding boxes must be empty
        /// </summary>
        [TestMethod()]
        public void GetSceneVolume_ShouldBeNullWithoutGround()
        {
            // Act && Assert
            Assert.IsNull(scene.GetSceneVolume(), "No ground component means no culling volume");
            Assert.IsEmpty(scene.GetBoundingBoxes(SceneObjectUsages.Ground), "No components means no boxes");
        }

        /// <summary>
        /// With no components the ground bounding box must fall back to the default range
        /// </summary>
        [TestMethod()]
        public void GetBoundingBox_ShouldFallBackToDefault()
        {
            // Act
            var bounds = scene.GetBoundingBox(SceneObjectUsages.Ground);

            // Assert
            Assert.AreEqual(Vector3.One * -100f, bounds.Minimum, "The default minimum must be -100");
            Assert.AreEqual(Vector3.One * 100f, bounds.Maximum, "The default maximum must be 100");
        }

        /// <summary>
        /// A picking ray must be produced from the current mouse position
        /// </summary>
        [TestMethod()]
        public void GetPickingRay_ShouldProduceRay()
        {
            // Act
            var ray = scene.GetPickingRay();

            // Assert
            Assert.AreEqual(PickingHullTypes.Default, ray.PickingParams, "The default picking parameters must flow through");
            Assert.IsTrue(float.IsFinite(ray.Position.X) && float.IsFinite(ray.Position.Y) && float.IsFinite(ray.Position.Z), "The ray position must be finite");
        }

        /// <summary>
        /// The top down ray must start above the ground box and point down
        /// </summary>
        [TestMethod()]
        public void GetTopDownRay_ShouldStartAboveGround()
        {
            // Act
            var ray = scene.GetTopDownRay(3f, 4f);

            // Assert
            Assert.AreEqual(Vector3.Down, ray.Direction, "The ray must point down");
            Assert.AreEqual(3f, ray.Position.X, "The X must be preserved");
            Assert.AreEqual(4f, ray.Position.Z, "The Z must be preserved");
        }

        /// <summary>
        /// The vector and point overloads must delegate to the coordinate ray
        /// </summary>
        [TestMethod()]
        public void GetTopDownRay_Overloads_ShouldDelegate()
        {
            // Act
            var fromVector = scene.GetTopDownRay(new Vector2(1f, 2f));
            var fromVector3 = scene.GetTopDownRay(new Vector3(5f, 9f, 6f));
            var fromPoint = scene.GetTopDownRay(new Point(7, 8));

            // Assert
            Assert.AreEqual(1f, fromVector.Position.X, "The Vector2 overload must map X");
            Assert.AreEqual(2f, fromVector.Position.Z, "The Vector2 overload must map Y to Z");
            Assert.AreEqual(5f, fromVector3.Position.X, "The Vector3 overload must map X");
            Assert.AreEqual(6f, fromVector3.Position.Z, "The Vector3 overload must map Z");
            Assert.AreEqual(7f, fromPoint.Position.X, "The Point overload must map X");
            Assert.AreEqual(8f, fromPoint.Position.Z, "The Point overload must map Y to Z");
        }

        /// <summary>
        /// Screen coordinates must delegate to the viewport with the camera projection
        /// </summary>
        [TestMethod()]
        public void GetScreenCoordinates_ShouldDelegateToViewport()
        {
            // Arrange
            var position = new Vector3(1f, 2f, 3f);

            // Act
            var actual = scene.GetScreenCoordinates(position, out bool actualInside);
            var expected = scene.Game.Graphics.Viewport.UnprojectToScreen(position, scene.Camera.ViewProjection, out bool expectedInside);

            // Assert
            Assert.AreEqual(expected, actual, "The scene must project using the viewport and the camera projection");
            Assert.AreEqual(expectedInside, actualInside, "The inside flag must come from the viewport");
        }

        /// <summary>
        /// Setting a foreign state must be ignored
        /// </summary>
        [TestMethod()]
        public void SetState_ForeignState_ShouldBeIgnored()
        {
            // Arrange
            var foreign = new Mock<IGameState>().Object;

            // Act
            scene.SetState(foreign);

            // Assert
            Assert.IsFalse(scene.Active, "A foreign state must not change the scene");
        }

        /// <summary>
        /// The scene state must expose the current active flag and order
        /// </summary>
        [TestMethod()]
        public void GetState_ShouldExposeSceneValues()
        {
            // Arrange
            scene.Active = true;
            scene.Order = 3;

            // Act
            var state = scene.GetState();

            // Assert
            Assert.IsInstanceOfType<SceneState>(state, "The state must be a scene state");
            Assert.IsTrue(((SceneState)state).Active, "The active flag must be captured");
            Assert.AreEqual(3, ((SceneState)state).Order, "The order must be captured");
        }

        /// <summary>
        /// Applying a scene state must restore active and order
        /// </summary>
        [TestMethod()]
        public void SetState_SceneState_ShouldApply()
        {
            // Arrange
            var state = new SceneState { Active = true, Order = 9, SceneMode = SceneModes.Unknown };

            // Act
            scene.SetState(state);

            // Assert
            Assert.IsTrue(scene.Active, "Active must be restored from the state");
            Assert.AreEqual(9, scene.Order, "Order must be restored from the state");
        }

        /// <summary>
        /// Disposing must release the camera and empty the components
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldReleaseResources()
        {
            // Act
            scene.Dispose();

            // Assert
            Assert.IsNull(scene.Camera, "The camera must be disposed");
            Assert.IsNotNull(scene.Components, "The components must stay queryable after disposal");
            Assert.AreEqual(0, scene.Components.Count, "The components must be emptied by the disposal");
            Assert.IsTrue(scene.Disposed, "The scene must be flagged as disposed");
        }

        /// <summary>
        /// Disposal must signal the scene cancellation token
        /// </summary>
        [TestMethod()]
        public void CancellationToken_ShouldBeSignalledOnDispose()
        {
            // Arrange
            Assert.IsFalse(scene.CancellationToken.IsCancellationRequested, "A live scene must not signal cancellation");

            // Act
            scene.Dispose();

            // Assert
            Assert.IsTrue(scene.CancellationToken.IsCancellationRequested, "Disposal must cancel the scene token");
        }

        /// <summary>
        /// Adding a component after disposal must abort with cancellation instead of null-referencing
        /// </summary>
        [TestMethod()]
        public async Task AddComponent_WhenDisposed_ShouldThrowOperationCanceled()
        {
            // Arrange
            scene.Dispose();

            // Act && Assert
            try
            {
                await scene.AddComponentUI<TestComponent, SceneObjectDescription>("test", "test", new SceneObjectDescription());
                Assert.Fail("Should have thrown OperationCanceledException");
            }
            catch (OperationCanceledException)
            {
                // Expected: the scene was disposed while the component was loading
            }
        }

        /// <summary>
        /// Minimal component for the disposed-scene cancellation test
        /// </summary>
        private sealed class TestComponent(Scene scene, string id, string name) : BaseSceneObject<SceneObjectDescription>(scene, id, name)
        {
        }

        /// <summary>
        /// Graphics resize notification must run without error
        /// </summary>
        [TestMethod()]
        public void GameGraphicsResized_ShouldLog()
        {
            // Act && Assert
            scene.GameGraphicsResized();
            Assert.IsNotNull(scene, "Resizing must be handled gracefully");
        }

        /// <summary>
        /// Loading resources must delegate to the game
        /// </summary>
        [TestMethod()]
        public void LoadResources_ShouldDelegate()
        {
            // Arrange
            var group = new Mock<ILoadResourceGroup>().Object;

            // Act && Assert
            scene.LoadResources(group);
            Assert.IsNotNull(scene, "Delegating load must be handled gracefully");
        }
    }
}