using Engine;
using Engine.BuiltIn.Components.Sprites;
using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Drawers.Sprites;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.BuiltIn.Components.Sprites
{
    /// <summary>
    /// Tests for the sprite batch component
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SpriteBatchTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Sprite batch testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a sprite batch description with deterministic values
        /// </summary>
        static SpriteBatchDescription Description(int capacity = 4)
        {
            return new SpriteBatchDescription
            {
                Capacity = capacity,
                DefaultColor = new Color4(0.2f, 0.3f, 0.4f, 1f),
                BlendMode = BlendModes.Transparent,
            };
        }

        /// <summary>
        /// Creates a sprite batch and reads its assets
        /// </summary>
        static SpriteBatch CreateBatch(SpriteBatchDescription description)
        {
            var batch = new SpriteBatch(scene, "spriteBatch", "SpriteBatch");
            batch.ReadAssets(description).GetAwaiter().GetResult();

            return batch;
        }

        /// <summary>
        /// The default factory must keep the textures and the capacity
        /// </summary>
        [TestMethod()]
        public void Default_ShouldKeepTexturesAndCapacity()
        {
            // Act
            var description = SpriteBatchDescription.Default(["Font.png", "FontBad.png"], 32);

            // Assert
            Assert.HasCount(2, description.Textures, "The texture list must be kept");
            Assert.AreEqual(32, description.Capacity, "The capacity must be kept");
            Assert.AreEqual(BlendModes.Alpha, description.BlendMode, "The batch must blend by default");
        }

        /// <summary>
        /// The color batch factory must not set textures
        /// </summary>
        [TestMethod()]
        public void Default_Color_ShouldNotSetTextures()
        {
            // Act
            var description = SpriteBatchDescription.Default(16);

            // Assert
            Assert.IsEmpty(description.Textures, "The color batch must not have textures");
            Assert.AreEqual(16, description.Capacity, "The capacity must be kept");
        }

        /// <summary>
        /// A read batch must take the description capacity and start empty
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldInitializeFromDescription()
        {
            // Act
            var batch = CreateBatch(Description(8));

            // Assert
            Assert.AreEqual(8, batch.Capacity, "The capacity must be copied");
            Assert.AreEqual(0, batch.Count, "The batch must start empty");
            Assert.IsTrue(batch.Active, "The batch must start active");
        }

        /// <summary>
        /// A batch read without textures must take the color path, drawing colored sprites only
        /// </summary>
        [TestMethod()]
        public void ReadAssets_NoTextures_ShouldNotBeTextured()
        {
            // Act
            var batch = CreateBatch(Description(4));

            // Assert
            Assert.IsFalse(batch.Textured, "The batch without textures must draw colors");
        }

        /// <summary>
        /// The color batch shaders must compile, because a shader compilation failure leaves a null shader
        /// </summary>
        [TestMethod()]
        public void ColorBatch_Shaders_ShouldCompile()
        {
            // Arrange
            CreateBatch(Description(2));

            // Assert
            Assert.IsNotNull(BuiltInShaders.GetVertexShader<SpriteBatchColorVs>()?.Shader, "The color batch vertex shader must compile");
            Assert.IsNotNull(BuiltInShaders.GetPixelShader<SpriteBatchColorPs>()?.Shader, "The color batch pixel shader must compile");
        }

        /// <summary>
        /// Adding sprites must fill the batch sequentially
        /// </summary>
        [TestMethod()]
        public void Add_ShouldFillBatchSequentially()
        {
            // Arrange
            var batch = CreateBatch(Description(4));

            // Act
            int i0 = batch.Add(new Vector2(10f, 20f), new Vector2(32f, 16f));
            int i1 = batch.Add(new Vector2(50f, 60f), new Vector2(8f, 8f), 2, new Color4(1f, 0f, 0f, 1f), 1.5f);

            // Assert
            Assert.AreEqual(0, i0, "The first sprite must get index 0");
            Assert.AreEqual(1, i1, "The second sprite must get index 1");
            Assert.AreEqual(2, batch.Count, "Both sprites must be counted");

            Assert.IsTrue(batch.TryGet(0, out var sprite0), "The first sprite must be readable");
            Assert.AreEqual(new Vector2(10f, 20f), sprite0.Position, "The position must be kept");
            Assert.AreEqual(new Vector2(32f, 16f), sprite0.Size, "The size must be kept");
            Assert.AreEqual(0f, sprite0.Rotation, "The rotation must default to 0");
            Assert.AreEqual(new Color4(0.2f, 0.3f, 0.4f, 1f), sprite0.Color, "The default color must be used");
            Assert.AreEqual(0u, sprite0.TextureIndex, "The texture index must default to 0");

            Assert.IsTrue(batch.TryGet(1, out var sprite1), "The second sprite must be readable");
            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), sprite1.Color, "The specified color must be used");
            Assert.AreEqual(2u, sprite1.TextureIndex, "The specified texture index must be used");
            Assert.AreEqual(1.5f, sprite1.Rotation, "The specified rotation must be used");
        }

        /// <summary>
        /// Adding sprites to a full batch must be rejected
        /// </summary>
        [TestMethod()]
        public void Add_FullBatch_ShouldReturnMinusOne()
        {
            // Arrange
            var batch = CreateBatch(Description(2));

            // Act
            batch.Add(Vector2.Zero, Vector2.One);
            batch.Add(Vector2.One, Vector2.One);
            int index = batch.Add(Vector2.One, Vector2.One);

            // Assert
            Assert.AreEqual(-1, index, "A full batch must reject the sprite");
            Assert.AreEqual(2, batch.Count, "The batch count must not grow");
        }

        /// <summary>
        /// The sprite setters must update the stored sprite data
        /// </summary>
        [TestMethod()]
        public void Setters_ShouldUpdateSpriteData()
        {
            // Arrange
            var batch = CreateBatch(Description(2));
            int index = batch.Add(Vector2.Zero, Vector2.One);

            // Act
            batch.SetPosition(index, new Vector2(5f, 6f));
            batch.SetSize(index, new Vector2(7f, 8f));
            batch.SetRotation(index, 0.5f);
            batch.SetColor(index, new Color4(1f, 1f, 1f, 1f));
            batch.SetTextureIndex(index, 3);

            // Assert
            Assert.IsTrue(batch.TryGet(index, out var sprite), "The sprite must be readable");
            Assert.AreEqual(new Vector2(5f, 6f), sprite.Position, "The position must be updated");
            Assert.AreEqual(new Vector2(7f, 8f), sprite.Size, "The size must be updated");
            Assert.AreEqual(0.5f, sprite.Rotation, "The rotation must be updated");
            Assert.AreEqual(new Color4(1f, 1f, 1f, 1f), sprite.Color, "The color must be updated");
            Assert.AreEqual(3u, sprite.TextureIndex, "The texture index must be updated");
        }

        /// <summary>
        /// Setting data with an out of range index must be ignored
        /// </summary>
        [TestMethod()]
        public void Setters_InvalidIndex_ShouldBeIgnored()
        {
            // Arrange
            var batch = CreateBatch(Description(2));
            batch.Add(Vector2.Zero, Vector2.One);

            // Act
            batch.SetPosition(1, new Vector2(5f, 6f));
            batch.SetPosition(-1, new Vector2(5f, 6f));

            // Assert
            Assert.IsFalse(batch.TryGet(1, out _), "The sprite out of the batch range must not exist");
            Assert.IsTrue(batch.TryGet(0, out var sprite), "The first sprite must be kept");
            Assert.AreEqual(Vector2.Zero, sprite.Position, "The stored sprite must not change");
        }

        /// <summary>
        /// Clearing the batch must remove all its sprites
        /// </summary>
        [TestMethod()]
        public void Clear_ShouldEmptyBatch()
        {
            // Arrange
            var batch = CreateBatch(Description(4));
            batch.Add(Vector2.Zero, Vector2.One);
            batch.Add(Vector2.One, Vector2.One);

            // Act
            batch.Clear();

            // Assert
            Assert.AreEqual(0, batch.Count, "The batch must be empty");
            Assert.IsFalse(batch.TryGet(0, out _), "The sprites must be unreachable");
        }

        /// <summary>
        /// A hidden batch must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_NotVisible_ShouldReturnFalse()
        {
            // Arrange
            var batch = CreateBatch(Description());
            batch.Add(Vector2.Zero, Vector2.One);
            batch.Visible = false;

            // Act
            bool drawn = batch.Draw(new DrawContext());

            // Assert
            Assert.IsFalse(drawn, "A hidden batch must not draw");
        }

        /// <summary>
        /// An empty batch must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_NoSprites_ShouldReturnFalse()
        {
            // Arrange
            var batch = CreateBatch(Description());

            // Act
            bool drawn = batch.Draw(new DrawContext
            {
                DrawerMode = DrawerModes.OpaqueOnly,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            });

            // Assert
            Assert.IsFalse(drawn, "An empty batch must not draw");
        }

        /// <summary>
        /// A batch with unready buffers must not draw
        /// </summary>
        [TestMethod()]
        public void Draw_BuffersNotReady_ShouldReturnFalse()
        {
            // Arrange
            var batch = CreateBatch(Description());
            batch.Add(Vector2.Zero, Vector2.One);

            // Act
            bool drawn = batch.Draw(new DrawContext
            {
                DrawerMode = DrawerModes.OpaqueOnly,
                PassContext = new PassContext { DeviceContext = new Mock<IEngineDeviceContext>().Object },
            });

            // Assert
            Assert.IsFalse(drawn, "A batch with unready buffers must not draw");
        }

        /// <summary>
        /// The instancing data must store the sprite transform without transposing it, because the
        /// per-instance data is row major in the shader, unlike the per-sprite constant buffer
        /// </summary>
        [TestMethod()]
        public void PrepareInstancingData_ShouldStoreUntransposedSpriteTransform()
        {
            // Arrange
            var batch = CreateBatch(Description(2));
            var position = new Vector2(10f, 20f);
            var size = new Vector2(32f, 16f);
            batch.Add(position, size, 0, Color4.White, 0.4f);

            //The unit sprite is centered in the origin, so the rotation pivots over the sprite center
            var center = game.Form.ToScreenSpace(position + size * 0.5f);
            var expected = Matrix4x4.Transformation2D(Vector2.Zero, 0f, size, Vector2.Zero, 0.4f, center);

            // Act
            var data = batch.PrepareInstancingData();

            // Assert
            Assert.HasCount(1, data, "One instancing entry must be prepared per sprite");
            Assert.AreEqual(expected, data[0].Local, "The sprite transform must place the sprite center at the sprite center");
            Assert.AreNotEqual(Matrix4x4.Transpose(expected), data[0].Local, "The sprite transform must not be transposed");
        }

        /// <summary>
        /// The instancing data must store the sprite tint and texture slice
        /// </summary>
        [TestMethod()]
        public void PrepareInstancingData_ShouldStoreSpriteTintAndTextureIndex()
        {
            // Arrange
            var batch = CreateBatch(Description(4));
            batch.Add(Vector2.Zero, Vector2.One);
            batch.Add(new Vector2(4f, 5f), Vector2.One, 3, new Color4(1f, 0f, 0f, 1f));

            // Act
            var data = batch.PrepareInstancingData();

            // Assert
            Assert.HasCount(2, data, "One instancing entry must be prepared per sprite");
            Assert.AreEqual(new Color4(0.2f, 0.3f, 0.4f, 1f), data[0].TintColor, "The default color must be used");
            Assert.AreEqual(0u, data[0].TextureIndex, "The first texture slice must be used");
            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), data[1].TintColor, "The specified color must be used");
            Assert.AreEqual(3u, data[1].TextureIndex, "The specified texture slice must be used");
        }

        /// <summary>
        /// The dispose must release the batch buffers without throwing
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldNotThrow()
        {
            // Arrange
            var batch = CreateBatch(Description());
            batch.Add(Vector2.Zero, Vector2.One);

            // Act
            batch.Dispose();

            // Assert
            Assert.IsFalse(batch.BuffersReady, "The buffers must be released after dispose");
            Assert.IsFalse(batch.Active, "The batch must be deactivated after dispose");
        }
    }
}