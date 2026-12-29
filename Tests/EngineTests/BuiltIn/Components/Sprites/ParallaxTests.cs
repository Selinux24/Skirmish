using Engine;
using Engine.BuiltIn.Components.Sprites;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.BuiltIn.Components.Sprites
{
    /// <summary>
    /// Tests for the parallax component
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParallaxTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Parallax testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a parallax description with deterministic values
        /// </summary>
        static ParallaxDescription Description(params (Vector2 Factor, Vector2 TileSize)[] layers)
        {
            var descriptions = new ParallaxLayerDescription[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                descriptions[i] = new ParallaxLayerDescription
                {
                    //The test content folder only has the font images
                    Texture = i == 0 ? "Font.png" : "FontBad.png",
                    Factor = layers[i].Factor,
                    TileSize = layers[i].TileSize,
                    Color = new Color4(0.2f * i, 0.3f, 0.4f, 1f),
                };
            }

            return new ParallaxDescription
            {
                ContentPath = "Resources",
                Layers = descriptions,
                BlendMode = BlendModes.Transparent,
            };
        }

        /// <summary>
        /// Creates a parallax and reads its assets
        /// </summary>
        static Parallax CreateParallax(ParallaxDescription description)
        {
            var parallax = new Parallax(scene, "parallax", "Parallax");
            parallax.ReadAssets(description).GetAwaiter().GetResult();

            return parallax;
        }

        /// <summary>
        /// The default factory must keep the layers and blend by default
        /// </summary>
        [TestMethod()]
        public void Default_ShouldKeepLayers()
        {
            // Act
            var description = ParallaxDescription.Default([new ParallaxLayerDescription()]);

            // Assert
            Assert.HasCount(1, description.Layers, "The layers must be kept");
            Assert.AreEqual(BlendModes.Alpha, description.BlendMode, "The parallax must blend by default");
            Assert.IsFalse(description.DepthEnabled, "The parallax must not use depth by default");
        }

        /// <summary>
        /// A read parallax must initialize the layers and calculate the tile capacity
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldInitializeLayers()
        {
            // Act
            var parallax = CreateParallax(Description(
                (Vector2.One, new Vector2(64f, 64f)),
                (Vector2.One, new Vector2(64f, 64f))));

            // Assert
            Assert.AreEqual(2, parallax.LayerCount, "The layers must be copied");
            Assert.IsGreaterThan(0, parallax.Capacity, "The tile capacity must be calculated");
            Assert.AreEqual(0, parallax.Count, "The parallax must start with no tiles drawn");
            Assert.IsTrue(parallax.Active, "The parallax must start active");
        }

        /// <summary>
        /// The tile data must wrap the reference position by the tile size and cover the screen
        /// </summary>
        [TestMethod()]
        public void PrepareTileData_ShouldWrapReferenceAndCoverScreen()
        {
            // Arrange
            var tile = 64f;
            var parallax = CreateParallax(Description((Vector2.One, new Vector2(tile, tile))));
            parallax.Reference = new Vector2(100f, 0f);

            // The offset must wrap inside the first tile
            float expectedStartX = -(100f % tile);

            // Act
            var data = parallax.PrepareTileData();

            // Assert
            Assert.AreEqual(parallax.Capacity, parallax.Count, "The tiles must fill the capacity");
            Assert.HasCount(parallax.Capacity, data, "One instancing entry must be prepared per tile");

            //The first tile must start at the wrapped negative offset
            var expectedCenter = game.Form.ToScreenSpace(new Vector2(expectedStartX + tile * 0.5f, tile * 0.5f));
            var expected = Matrix4x4.Transformation2D(Vector2.Zero, 0f, new Vector2(tile, tile), Vector2.Zero, 0f, expectedCenter);
            Assert.AreEqual(expected, data[0].Local, "The first tile must start at the wrapped offset");
        }

        /// <summary>
        /// The tile data must scale the reference by the layer factor
        /// </summary>
        [TestMethod()]
        public void PrepareTileData_ShouldApplyLayerFactor()
        {
            // Arrange
            var tile = 64f;
            var parallax = CreateParallax(Description(
                (Vector2.One, new Vector2(tile, tile)),
                (new Vector2(0.5f, 0f), new Vector2(tile, tile))));
            parallax.Reference = new Vector2(100f, 0f);

            // Act
            var data = parallax.PrepareTileData();

            // Assert: the second layer moves half the reference, so its first tile starts at -50
            float halfStartX = -(100f * 0.5f);
            var expectedCenter = game.Form.ToScreenSpace(new Vector2(halfStartX + tile * 0.5f, tile * 0.5f));
            var expected = Matrix4x4.Transformation2D(Vector2.Zero, 0f, new Vector2(tile, tile), Vector2.Zero, 0f, expectedCenter);

            int tilesX = (int)((game.Form.RenderWidth + tile - 1f) / tile) + 2;
            int tilesY = (int)((game.Form.RenderHeight + tile - 1f) / tile) + 2;
            Assert.AreEqual(expected, data[tilesX * tilesY].Local, "The second layer must move at half the reference speed");
            Assert.AreEqual(1u, data[tilesX * tilesY].TextureIndex, "The second layer must use its texture slice");
            Assert.AreEqual(new Color4(0.2f, 0.3f, 0.4f, 1f), data[tilesX * tilesY].TintColor, "The layer tint must be used");
        }

        /// <summary>
        /// A hidden parallax must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_NotVisible_ShouldReturnFalse()
        {
            // Arrange
            var parallax = CreateParallax(Description((Vector2.One, new Vector2(64f, 64f))));
            parallax.Visible = false;

            // Act
            bool drawn = parallax.Draw(new DrawContext());

            // Assert
            Assert.IsFalse(drawn, "A hidden parallax must not draw");
        }

        /// <summary>
        /// A parallax without layers must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_NoLayers_ShouldReturnFalse()
        {
            // Arrange
            var parallax = CreateParallax(new ParallaxDescription());

            // Act
            bool drawn = parallax.Draw(new DrawContext
            {
                DrawerMode = DrawerModes.OpaqueOnly,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            });

            // Assert
            Assert.IsFalse(drawn, "A parallax without layers must not draw");
        }

        /// <summary>
        /// The dispose must release the parallax buffers without throwing
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldNotThrow()
        {
            // Arrange
            var parallax = CreateParallax(Description((Vector2.One, new Vector2(64f, 64f))));

            // Act
            parallax.Dispose();

            // Assert
            Assert.IsFalse(parallax.BuffersReady, "The buffers must be released after dispose");
            Assert.IsFalse(parallax.Active, "The parallax must be deactivated after dispose");
        }
    }
}