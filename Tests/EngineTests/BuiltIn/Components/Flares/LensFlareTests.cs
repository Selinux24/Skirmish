using Engine;
using Engine.BuiltIn.Components.Flares;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Flares
{
    /// <summary>
    /// Tests for the lens flare component
    /// </summary>
    /// <remarks>
    /// The flare sprites and glow require texture content, so these tests cover the state, the
    /// drawing guards and the update guard reachable without loading any asset.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class LensFlareTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Lens flare unit testing game");

            scene = new Scene(game);
        }

        LensFlare CreateFlare(string name = "flare")
        {
            return new LensFlare(scene, name, name);
        }

        static DrawContext CreateDrawContext(Scene scene)
        {
            return new DrawContext
            {
                Camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600),
                PassContext = new PassContext(),
                Lights = scene.Lights,
            };
        }

        /// <summary>
        /// A new lens flare must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var flare = CreateFlare("flare");

            // Assert
            Assert.AreEqual("flare", flare.Id, "The id must be the one given to the constructor");
            Assert.AreEqual("flare", flare.Name, "The name must be the one given to the constructor");
            Assert.AreSame(scene, flare.Scene, "The scene must be the one given to the constructor");
            Assert.IsFalse(flare.Visible, "A new lens flare is hidden until read");
        }

        /// <summary>
        /// Drawing must be skipped until the update enables the flares
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWithoutEnabledFlares()
        {
            // Arrange
            var flare = CreateFlare();
            flare.Visible = true;

            // Act
            var drawn = flare.Draw(CreateDrawContext(scene));

            // Assert
            Assert.IsFalse(drawn, "A lens flare without enabled flares draws nothing");
        }

        /// <summary>
        /// Updating without an enabled key light must keep the flares disabled
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepFlaresDisabledWithoutKeyLight()
        {
            // Arrange
            var flare = CreateFlare();
            flare.Visible = true;
            scene.Lights.KeyLight.Enabled = false;

            // Act
            flare.Update(new UpdateContext { GameTime = game.GameTime });
            var drawn = flare.Draw(CreateDrawContext(scene));

            // Assert
            Assert.IsFalse(drawn, "A lens flare updated without a key light draws nothing");
        }

        /// <summary>
        /// Drawing must be skipped while the flare is invisible
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWhenInvisible()
        {
            // Arrange
            var flare = CreateFlare();
            flare.Visible = false;

            // Act
            var drawn = flare.Draw(CreateDrawContext(scene));

            // Assert
            Assert.IsFalse(drawn, "An invisible lens flare draws nothing");
        }

        /// <summary>
        /// A key light outside the vision cone must keep the flares disabled
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepFlaresDisabledWithSideLight()
        {
            // Arrange
            var flare = CreateFlare();
            flare.Visible = true;
            scene.Camera.Update(game.GameTime);
            scene.Lights.KeyLight.Enabled = true;
            scene.Lights.KeyLight.Direction = new Vector3(1f, 0f, 0f);
            scene.Lights.KeyLight.Brightness = 1f;

            // Act
            flare.Update(new UpdateContext { GameTime = game.GameTime });
            var drawn = flare.Draw(CreateDrawContext(scene));

            // Assert
            Assert.IsFalse(drawn, "A side key light outside the cone draws nothing");
        }

        /// <summary>
        /// A zero brightness key light must keep the flares disabled
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepFlaresDisabledWithZeroBrightness()
        {
            // Arrange
            var flare = CreateFlare();
            flare.Visible = true;
            scene.Camera.Update(game.GameTime);
            scene.Lights.KeyLight.Enabled = true;
            scene.Lights.KeyLight.Direction = new Vector3(0f, 0f, -1f);
            scene.Lights.KeyLight.Brightness = 0f;

            // Act
            flare.Update(new UpdateContext { GameTime = game.GameTime });
            var drawn = flare.Draw(CreateDrawContext(scene));

            // Assert
            Assert.IsFalse(drawn, "A zero brightness key light draws nothing");
        }

        /// <summary>
        /// Disposing must be safe and repeatable without assets
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutAssets()
        {
            // Arrange
            var flare = CreateFlare();

            // Act
            flare.Dispose();
            flare.Dispose();

            // Assert
            Assert.IsFalse(flare.Visible, "Disposing must not leave the flare visible");
        }
    }
}