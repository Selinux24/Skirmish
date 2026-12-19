using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the scenery component
    /// </summary>
    /// <remarks>
    /// The scenery builds its patches from the model content, so only the state reachable without
    /// loading a model is covered here: construction, the material contract, the drawing guards and
    /// disposal.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneryTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Scenery unit testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a scenery without reading any assets
        /// </summary>
        static Scenery CreateScenery(string name = "scenery")
        {
            return new Scenery(scene, name, name);
        }

        /// <summary>
        /// A new scenery must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var scenery = CreateScenery("model");

            // Assert
            Assert.AreEqual("model", scenery.Id, "The id must be the one given to the constructor");
            Assert.AreEqual("model", scenery.Name, "The name must be the one given to the constructor");
            Assert.AreSame(scene, scenery.Scene, "The scene must be the one given to the constructor");
            Assert.IsFalse(scenery.Active, "A new scenery must be inactive");
            Assert.IsFalse(scenery.Visible, "A scenery is only visible once its assets are read");
            Assert.AreEqual(0, scenery.VisiblePatchesCount, "A scenery without patches reports no visible patches");
            Assert.IsNull(scenery.Lights, "The lights stay unset until the content is read");
        }

        /// <summary>
        /// The material contract must stay empty until patches are created
        /// </summary>
        [TestMethod()]
        public void Materials_ShouldBeEmptyWithoutPatches()
        {
            // Arrange
            var scenery = CreateScenery();

            // Act
            var names = scenery.GetMaterialNames();
            var materials = scenery.GetMaterials();
            var material = scenery.GetMaterial("rock");
            var replaced = scenery.ReplaceMaterial("rock", null);

            // Assert
            Assert.IsEmpty(names, "A scenery without patches exposes no material names");
            Assert.IsEmpty(materials, "A scenery without patches exposes no materials");
            Assert.IsNull(material, "An unknown material must not be found");
            Assert.IsFalse(replaced, "Replacing a material without patches reports no change");
        }

        /// <summary>
        /// Drawing without visible nodes must not draw anything
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWithoutVisibleNodes()
        {
            // Arrange
            var scenery = CreateScenery();
            var camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600);
            camera.Update(game.GameTime);
            var context = new DrawContext
            {
                Camera = camera,
                PassContext = new PassContext(),
            };
            var shadowsContext = new DrawContextShadows
            {
                Camera = camera,
                PassContext = new PassContext(),
            };

            // Act
            var drawn = scenery.Draw(context);
            var shadowed = scenery.DrawShadows(shadowsContext);

            // Assert
            Assert.IsFalse(drawn, "A scenery without visible nodes draws nothing");
            Assert.IsFalse(shadowed, "A scenery without visible nodes casts no shadows");
            Assert.AreEqual(0, scenery.VisiblePatchesCount, "Drawing must not create visible nodes");
        }

        /// <summary>
        /// Reading assets without geometry must fail before any patch is created
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithoutGeometry_ShouldFail()
        {
            // Arrange
            var scenery = CreateScenery();

            // Act && Assert
            // ReadAssets is asynchronous, so the exception must be awaited to be observed
            var exception = await Assert.ThrowsExactlyAsync<EngineException>(async () => await scenery.ReadAssets(new SceneryDescription()));
            Assert.Contains("No geometry found", exception.Message, "The exception must report the missing geometry");

            Assert.IsNull(scenery.Lights, "A failed read must not set the lights");
            Assert.AreEqual(0, scenery.VisiblePatchesCount, "A failed read must not create patches");
        }

        /// <summary>
        /// Disposing must be safe and repeatable without patches
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutPatches()
        {
            // Arrange
            var scenery = CreateScenery();

            // Act
            scenery.Dispose();
            scenery.Dispose();

            // Assert
            Assert.AreEqual(0, scenery.VisiblePatchesCount, "Disposing must not create visible nodes");
            Assert.IsEmpty(scenery.GetMaterials(), "Disposing must leave no materials behind");
        }
    }
}