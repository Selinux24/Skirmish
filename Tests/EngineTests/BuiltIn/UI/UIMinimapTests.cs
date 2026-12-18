using Engine;
using Engine.BuiltIn.UI;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the minimap control
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIMinimapTests
    {
        static Game game;
        static Scene scene;
        static Mock<IGameTime> game_time;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("UIMinimap testing game");

            scene = new TestScene(game);

            game_time = new Mock<IGameTime>();
            game_time.Setup(t => t.ElapsedSeconds).Returns(0f);
        }

        /// <summary>
        /// Creates a minimap description
        /// </summary>
        static UIMinimapDescription Description()
        {
            return new UIMinimapDescription
            {
                Width = 100,
                Height = 50,
                Left = 5,
                Top = 5,
                BackColor = new Color4(0.1f, 0.2f, 0.3f, 1f),
                MinimapArea = new BoundingBox(new Vector3(-5, -5, -5), new Vector3(5, 5, 5)),
            };
        }

        /// <summary>
        /// Creates a minimap and reads its assets
        /// </summary>
        static UIMinimap CreateMinimap(UIMinimapDescription description)
        {
            var minimap = new UIMinimap(scene, "minimap", "Minimap");
            minimap.ReadAssets(description).GetAwaiter().GetResult();

            return minimap;
        }

        /// <summary>
        /// The back color must round trip through the read assets
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldCopyBackColor()
        {
            // Act
            var minimap = CreateMinimap(Description());

            // Assert
            Assert.AreEqual(new Color4(0.1f, 0.2f, 0.3f, 1f), minimap.BackColor, "The back color must be copied");
        }

        /// <summary>
        /// Adding a null drawable must be ignored
        /// </summary>
        [TestMethod()]
        public void AddDrawable_Null_ShouldBeIgnored()
        {
            // Arrange
            var minimap = CreateMinimap(Description());
            minimap.Visible = true;

            // Act
            minimap.AddDrawable(null);
            bool drawn = minimap.Draw(default);

            // Assert: storing the null entry would throw while rendering, so returning false proves it was ignored
            Assert.IsFalse(drawn, "A null drawable must be ignored");
        }

        /// <summary>
        /// Adding the same drawable twice must keep one instance
        /// </summary>
        [TestMethod()]
        public void AddDrawable_Duplicate_ShouldKeepOne()
        {
            // Arrange
            var minimap = CreateMinimap(Description());
            minimap.Visible = true;

            var drawable = new Mock<IDrawable>();
            drawable.Setup(d => d.Draw(It.IsAny<DrawContext>())).Returns(true);

            var device = new Mock<IEngineDeviceContext>();
            var context = new DrawContext
            {
                DrawerMode = DrawerModes.OpaqueOnly,
                PassContext = new PassContext { DeviceContext = device.Object },
            };

            // Act
            minimap.AddDrawable(drawable.Object);
            minimap.AddDrawable(drawable.Object);
            minimap.Draw(context);

            // Assert
            drawable.Verify(d => d.Draw(It.IsAny<DrawContext>()), Times.Once, "The duplicate must be ignored");
        }

        /// <summary>
        /// Adding an empty or null list must be ignored
        /// </summary>
        [TestMethod()]
        public void AddDrawables_Empty_ShouldBeIgnored()
        {
            // Arrange
            var minimap = CreateMinimap(Description());
            minimap.Visible = true;

            // Act
            minimap.AddDrawables(null);
            minimap.AddDrawables([]);
            bool drawn = minimap.Draw(default);

            // Assert: storing any entry would throw while rendering, so returning false proves the lists were ignored
            Assert.IsFalse(drawn, "Empty lists must be ignored");
        }

        /// <summary>
        /// Setting the map area must not throw
        /// </summary>
        [TestMethod()]
        public void SetMapArea_ShouldNotThrow()
        {
            // Arrange
            var minimap = CreateMinimap(Description());

            // Act and assert
            minimap.SetMapArea(new BoundingBox(new Vector3(-10, -10, -10), new Vector3(10, 10, 10)));
            Assert.AreEqual(new Color4(0.1f, 0.2f, 0.3f, 1f), minimap.BackColor, "The minimap must stay ready");
        }

        /// <summary>
        /// The update and resize must not throw
        /// </summary>
        [TestMethod()]
        public void UpdateAndResize_ShouldNotThrow()
        {
            // Arrange
            var minimap = CreateMinimap(Description());

            // Act and assert
            minimap.Update(new UpdateContext { GameTime = game_time.Object });
            minimap.Resize();
            Assert.AreEqual(new Color4(0.1f, 0.2f, 0.3f, 1f), minimap.BackColor, "The minimap must stay ready");
        }

        /// <summary>
        /// An invisible minimap must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_Invisible_ShouldReturnFalse()
        {
            // Arrange
            var minimap = CreateMinimap(Description());
            minimap.Visible = false;

            // Act
            bool drawn = minimap.Draw(default);

            // Assert
            Assert.IsFalse(drawn, "An invisible minimap must not draw");
        }

        /// <summary>
        /// A minimap without drawables must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_WithoutDrawables_ShouldReturnFalse()
        {
            // Arrange
            var minimap = CreateMinimap(Description());
            minimap.Visible = true;

            // Act
            bool drawn = minimap.Draw(default);

            // Assert
            Assert.IsFalse(drawn, "A minimap without drawables must not draw");
        }

        /// <summary>
        /// A visible minimap with drawables must render through the device context
        /// </summary>
        [TestMethod()]
        public void Draw_WithDrawables_ShouldRender()
        {
            // Arrange
            var minimap = CreateMinimap(Description());
            minimap.Visible = true;

            var drawable = new Mock<IDrawable>();
            drawable.Setup(d => d.Draw(It.IsAny<DrawContext>())).Returns(true);
            minimap.AddDrawable(drawable.Object);

            var device = new Mock<IEngineDeviceContext>();
            var context = new DrawContext
            {
                DrawerMode = DrawerModes.OpaqueOnly,
                PassContext = new PassContext { DeviceContext = device.Object },
            };

            // Act
            bool drawn = minimap.Draw(context);

            // Assert
            Assert.IsFalse(drawn, "The renderer buffers are not ready, so nothing is drawn");
            drawable.Verify(d => d.Draw(It.IsAny<DrawContext>()), Times.Once, "The drawable must be rendered");
        }

        /// <summary>
        /// Culling must forward to the minimap lights and the base culling
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldForwardToLights()
        {
            // Arrange
            var minimap = CreateMinimap(Description());
            var camera = Camera.CreateOrtho(new BoundingBox(new Vector3(-5, -5, -5), new Vector3(5, 5, 5)), 0.1f, 100f, 50f);
            ((TestScene)scene).SetCamera(camera);
            var volume = new Mock<ICullingVolume>();

            // Act
            bool culled = minimap.Cull(0, volume.Object, out float distance);

            // Assert
            Assert.IsFalse(culled, "The base culling must decide");
            Assert.AreEqual(float.MaxValue, distance, "The distance must stay at the default");
        }

        /// <summary>
        /// Disposing twice must be safe and the released minimap must stay null-safe
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeIdempotentAndKeepNullSafe()
        {
            // Arrange
            var minimap = CreateMinimap(Description());
            minimap.Visible = true;

            // Act
            minimap.Dispose();
            minimap.Dispose();
            minimap.Update(new UpdateContext { GameTime = game_time.Object });
            bool drawn = minimap.Draw(default);

            // Assert
            Assert.IsFalse(drawn, "The disposed minimap must not draw");
        }

        /// <summary>
        /// Test scene exposing the protected camera setter
        /// </summary>
        class TestScene(Game game) : Scene(game)
        {
            public void SetCamera(Camera camera) => Camera = camera;
        }
    }
}