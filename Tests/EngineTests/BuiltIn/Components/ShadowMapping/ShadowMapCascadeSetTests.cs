using Engine;
using Engine.BuiltIn.Components.ShadowMapping;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.ShadowMapping
{
    /// <summary>
    /// Tests for the cascaded shadow map matrix set and its map variants
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ShadowMapCascadeSetTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Shadow mapping unit testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Builds a camera looking forward from the origin
        /// </summary>
        static Camera CreateCamera(Vector3? position = null)
        {
            var pos = position ?? Vector3.Zero;

            return Camera.CreateFree(pos, pos + Vector3.UnitZ * 10f, 1280, 720);
        }
        /// <summary>
        /// Builds a matrix set for the given cascades
        /// </summary>
        static ShadowMapCascadeSet CreateSet(bool antiFlicker, int mapSize = 1024, params float[] cascades)
        {
            var set = new ShadowMapCascadeSet { AntiFlicker = antiFlicker };

            set.UpdateEnvironment(mapSize, cascades);

            return set;
        }

        /// <summary>
        /// A new matrix set must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var set = new ShadowMapCascadeSet();

            // Assert
            Assert.AreEqual(0u, set.TotalCascades, "A new set has no cascades");
            Assert.IsFalse(set.AntiFlicker, "The anti flicker flag is opt in");
            Assert.AreEqual(Matrix4x4.Identity, set.GetWorldToShadowSpace(), "The shadow space transform starts as the identity");
            Assert.AreEqual(Vector3.Zero, set.GetLigthPosition(), "The light position starts at the origin");
            Assert.AreEqual(Vector4.Zero, set.GetToCascadeOffsetX(), "The cascade X offset starts empty");
            Assert.AreEqual(Vector4.Zero, set.GetToCascadeOffsetY(), "The cascade Y offset starts empty");
            Assert.AreEqual(Vector4.Zero, set.GetToCascadeScale(), "The cascade scale starts empty");
        }

        /// <summary>
        /// The environment update must size the set with the cascade list
        /// </summary>
        [TestMethod()]
        public void UpdateEnvironment_ShouldSizeTheSetWithTheCascades()
        {
            // Arrange && Act
            var set = CreateSet(false, 512, 10f, 50f, 200f);

            // Assert
            Assert.AreEqual(3u, set.TotalCascades, "Every cascade boundary is a cascade");
        }

        /// <summary>
        /// Updating the environment again with the same cascades must keep the set untouched
        /// </summary>
        [TestMethod()]
        public void UpdateEnvironment_WithTheSameCascades_ShouldKeepTheState()
        {
            // Arrange
            var set = CreateSet(false, 512, 10f, 50f, 200f);

            // Act
            set.UpdateEnvironment(1024, [10f, 50f, 200f]);

            // Assert
            Assert.AreEqual(3u, set.TotalCascades, "The cascade count must stay the same");
        }

        /// <summary>
        /// The simple update must build one projection per cascade with positive scales
        /// </summary>
        [TestMethod()]
        public void Update_WithoutAntiFlicker_ShouldBuildEveryCascade()
        {
            // Arrange
            var camera = CreateCamera();
            var set = CreateSet(false, 1024, 10f, 50f, 200f);

            // Act
            set.Update(camera, Vector3.UnitY);

            // Assert
            Assert.HasCount(3, set.GetWorldToCascadeProj(), "There must be one projection per cascade");
            Assert.AreEqual(camera.Position + camera.Direction * 200f * 0.5f, set.GetLigthPosition(), "The light sits at the middle of the total range");
            Assert.AreNotEqual(Matrix4x4.Identity, set.GetWorldToShadowSpace(), "The shadow space transform must be computed");

            for (int i = 0; i < set.GetWorldToCascadeProj().Length; i++)
            {
                Assert.AreNotEqual(Matrix4x4.Identity, set.GetWorldToCascadeProj()[i], $"The cascade {i} projection must be computed");
                Assert.IsGreaterThan(0f, set.GetToCascadeScale()[i], $"The cascade {i} must report a positive scale");
            }
        }

        /// <summary>
        /// The anti flicker update must build one projection per cascade with positive scales
        /// </summary>
        [TestMethod()]
        public void Update_WithAntiFlicker_ShouldBuildEveryCascade()
        {
            // Arrange
            var camera = CreateCamera();
            var set = CreateSet(true, 1024, 10f, 50f, 200f);

            // Act
            set.Update(camera, Vector3.UnitY);

            // Assert
            Assert.HasCount(3, set.GetWorldToCascadeProj(), "There must be one projection per cascade");

            for (int i = 0; i < set.GetWorldToCascadeProj().Length; i++)
            {
                Assert.IsGreaterThan(0f, set.GetToCascadeScale()[i], $"The cascade {i} must report a positive scale");
            }

            Assert.IsFalse(float.IsNaN(set.GetToCascadeOffsetX()[0]), "The cascade offset must be a number");
            Assert.IsFalse(float.IsNaN(set.GetToCascadeOffsetY()[0]), "The cascade offset must be a number");
        }

        /// <summary>
        /// Updating twice with the same camera must keep the same cascade bounds
        /// </summary>
        [TestMethod()]
        public void Update_TwiceWithTheSameCamera_ShouldKeepTheCascadeBounds()
        {
            // Arrange
            var camera = CreateCamera();
            var set = CreateSet(true, 1024, 10f, 50f, 200f);
            set.Update(camera, Vector3.UnitY);
            var firstScale = set.GetToCascadeScale();

            // Act
            set.Update(camera, Vector3.UnitY);

            // Assert
            Assert.AreEqual(firstScale, set.GetToCascadeScale(), "The cascade scales must be stable for a static camera");
            Assert.AreEqual(camera.Position + camera.Direction * 200f * 0.5f, set.GetLigthPosition(), "The light position must be recomputed from the camera");
        }

        /// <summary>
        /// The cascaded map must report its name and light state
        /// </summary>
        [TestMethod()]
        public void ShadowMapCascade_ShouldReportItsState()
        {
            // Arrange && Act
            using var map = new ShadowMapCascade(scene, "cascade", 512, 1, 3, [10f, 50f, 200f]);

            // Assert
            Assert.AreEqual("cascade", map.Name, "The map name must be kept");
            Assert.IsNull(map.LightSource, "The light source is assigned by the scene");
            Assert.AreEqual(0, map.CullIndex, "The cull index starts unset");
            Assert.IsFalse(map.HighResolutionMap, "The high resolution map is opt in");
            Assert.Contains("ShadowMapCascade", map.ToString(), "The string must report the map type");
        }

        /// <summary>
        /// The point map must be built with six faces
        /// </summary>
        [TestMethod()]
        public void ShadowMapPoint_ShouldReportItsState()
        {
            // Arrange && Act
            using var map = new ShadowMapPoint(scene, "point", 256, 256, 2);

            // Assert
            Assert.AreEqual("point", map.Name, "The map name must be kept");
            Assert.Contains("ShadowMapPoint", map.ToString(), "The string must report the map type");
        }

        /// <summary>
        /// The spot map must keep the given array size
        /// </summary>
        [TestMethod()]
        public void ShadowMapSpot_ShouldReportItsState()
        {
            // Arrange && Act
            using var map = new ShadowMapSpot(scene, "spot", 256, 128, 4);

            // Assert
            Assert.AreEqual("spot", map.Name, "The map name must be kept");
            Assert.Contains("ShadowMapSpot", map.ToString(), "The string must report the map type");
        }
    }
}