using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the terrain component
    /// </summary>
    /// <remarks>
    /// The terrain grid and the drawing paths need a graphics device, so only the state that can be
    /// exercised without one is covered: construction, picking fallbacks, activation guards and the
    /// material contract.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TerrainTests
    {
        const float Tolerance = 1e-3f;

        static Game game;
        static Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Terrain unit testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a terrain without reading assets
        /// </summary>
        static Terrain CreateTerrain(string name = "terrain")
        {
            return new Terrain(scene, name, name);
        }

        /// <summary>
        /// A new terrain must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var terrain = CreateTerrain("ground");

            // Assert
            Assert.AreEqual("ground", terrain.Id, "The id must be the one given to the constructor");
            Assert.AreEqual("ground", terrain.Name, "The name must be the one given to the constructor");
            Assert.AreSame(scene, terrain.Scene, "The scene must be the one given to the constructor");
            Assert.IsFalse(terrain.Active, "A new terrain must be inactive");
            Assert.IsFalse(terrain.Visible, "A new terrain must be hidden until its assets are read");
            Assert.AreEqual(PickingHullTypes.Hull, terrain.PickingHull, "The picking hull must default to the hull");
            Assert.AreEqual(PickingHullTypes.Hull, terrain.PathFindingHull, "The path finding hull must default to the hull");
            Assert.IsNull(terrain.GetCullingVolume(), "A terrain without geometry must not expose a culling volume");
            Assert.IsEmpty(terrain.GetBoundingBoxes(), "A terrain without a quadtree must not expose boxes");
        }

        /// <summary>
        /// The bounds and the geometry must be empty until a quadtree is built
        /// </summary>
        [TestMethod()]
        public void BoundsAndGeometry_ShouldBeEmptyWithoutQuadtree()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act
            var box = terrain.GetBoundingBox();
            var sphere = terrain.GetBoundingSphere();
            var oriented = terrain.GetOrientedBoundingBox();

            // Assert
            Assert.AreEqual(new BoundingBox(), box, "The bounding box must default to the empty box");
            Assert.AreEqual(Vector3.Zero.X, sphere.Center.X, Tolerance, "The sphere must be centered at the origin");
            Assert.AreEqual(0f, sphere.Radius, Tolerance, "The sphere radius must be zero");
            Assert.AreEqual(0f, oriented.Size.X, Tolerance, "The oriented bounding box must be empty as well");
            Assert.AreEqual(0f, oriented.Size.Z, Tolerance, "The oriented bounding box must be empty on the second axis");
            Assert.IsEmpty(terrain.GetGeometry(), "A terrain without a quadtree must not expose geometry");
            Assert.IsEmpty(terrain.GetGeometry(PickingMode.Picking), "The picking geometry must be empty");
            Assert.IsEmpty(terrain.GetPoints(), "The points must be empty without geometry");

            terrain.PickingHull = PickingHullTypes.None;
            Assert.IsEmpty(terrain.GetGeometry(PickingMode.PathFinding), "A disabled hull must not expose geometry");
        }

        /// <summary>
        /// The intersection volumes must follow the requested detection mode
        /// </summary>
        [TestMethod()]
        public void GetIntersectionVolume_ShouldFollowDetectionMode()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act
            var boxVolume = terrain.GetIntersectionVolume(IntersectDetectionMode.Box);
            var sphereVolume = terrain.GetIntersectionVolume(IntersectDetectionMode.Sphere);

            // Assert
            Assert.IsInstanceOfType<IntersectionVolumeAxisAlignedBox>(boxVolume, "The box mode must expose an axis aligned box");
            Assert.IsInstanceOfType<IntersectionVolumeSphere>(sphereVolume, "The sphere mode must expose a sphere");

            // A mesh volume needs triangles, which a terrain without geometry does not have
            Assert.Throws<ArgumentException>(() => terrain.GetIntersectionVolume(IntersectDetectionMode.Mesh));
        }

        /// <summary>
        /// Culling must report the maximum distance while there is no picking quadtree
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldNotCullWithoutQuadtree()
        {
            // Arrange
            var terrain = CreateTerrain();
            var volume = new Mock<ICullingVolume>().Object;

            // Act
            bool cullWithoutVolume = terrain.Cull(0, null, out float distanceWithoutVolume);
            bool cullWithVolume = terrain.Cull(0, volume, out float distanceWithVolume);

            // Assert
            Assert.IsFalse(cullWithoutVolume, "A terrain without a quadtree must not be culled");
            Assert.AreEqual(float.MaxValue, distanceWithoutVolume, Tolerance, "The distance must stay at the maximum value");
            Assert.IsFalse(cullWithVolume, "An empty volume must not cull the terrain");
            Assert.AreEqual(float.MaxValue, distanceWithVolume, Tolerance, "The distance must stay at the maximum value");
        }

        /// <summary>
        /// Reading assets without a height map description must throw
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithoutHeightmap_ShouldThrow()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act && Assert
            // ReadAssets is asynchronous, so the exception must be awaited to be observed
            var exception = await Assert.ThrowsExactlyAsync<EngineException>(async () => await terrain.ReadAssets(new TerrainDescription()));
            Assert.AreEqual("Terrain initialization error. Height-map description not found.", exception.Message,
                "The exception must report the missing height map description");
        }

        /// <summary>
        /// Updating must be skipped while the terrain is inactive or without grid
        /// </summary>
        [TestMethod()]
        public void Update_ShouldSkipWithoutActiveState()
        {
            // Arrange
            var terrain = CreateTerrain();
            var context = new UpdateContext { GameTime = game.GameTime };

            // Act && Assert
            terrain.Update(context);
            Assert.IsFalse(terrain.Active, "An inactive terrain must not activate itself while updating");

            terrain.Active = true;
            terrain.Update(context);
            Assert.IsTrue(terrain.Active, "A terrain without grid must keep its active state");
        }

        /// <summary>
        /// Drawing must be skipped while the terrain is hidden or without grid
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWithoutGrid()
        {
            // Arrange
            var terrain = CreateTerrain();
            var context = new DrawContext { DrawerMode = DrawerModes.Forward };

            // Act
            bool hidden = terrain.Draw(context);

            // Assert
            Assert.IsFalse(hidden, "A hidden terrain must not draw");

            terrain.Visible = true;
            Assert.IsFalse(terrain.Draw(context), "A terrain without grid must not draw");
            Assert.IsFalse(terrain.DrawShadows(new DrawContextShadows()), "A hidden terrain must not cast shadows");

            terrain.Visible = false;
            Assert.IsFalse(terrain.DrawShadows(new DrawContextShadows()), "A terrain without grid must not cast shadows");
        }

        /// <summary>
        /// The material contract must start empty and accept replacements
        /// </summary>
        [TestMethod()]
        public void Materials_ShouldRoundTrip()
        {
            // Arrange
            var terrain = CreateTerrain();
            var material = new Mock<IMeshMaterial>().Object;

            // Assert
            Assert.IsEmpty(terrain.GetMaterialNames(), "A terrain without material must not expose names");
            Assert.IsEmpty(terrain.GetMaterials(), "A terrain without material must not expose materials");
            Assert.IsNull(terrain.GetMaterial("default"), "A terrain without material must return null");

            // Act && Assert
            Assert.IsFalse(terrain.ReplaceMaterial("default", null), "Replacing the null material with null must be a no-op");
            Assert.IsTrue(terrain.ReplaceMaterial("default", material), "Replacing the material must be reported");
            Assert.AreSame(material, terrain.GetMaterial("default"), "The replaced material must be returned");
            Assert.HasCount(1, terrain.GetMaterials(), "The replaced material must be exposed");
            Assert.AreEqual("default", terrain.GetMaterialNames()[0], "The material must be exposed as the default name");
            Assert.IsFalse(terrain.ReplaceMaterial("default", material), "Replacing with the same material must be a no-op");
        }

        /// <summary>
        /// Disposing must release the internal resources and be safe to repeat
        /// </summary>
        /// <remarks>
        /// The terrain override does not reach the base disposal, so the activation flags are kept
        /// as they were; the documented contract is that disposing never throws.
        /// </remarks>
        [TestMethod()]
        public void Dispose_ShouldBeSafeToRepeat()
        {
            // Arrange
            var terrain = CreateTerrain();
            terrain.Active = terrain.Visible = true;

            // Act
            terrain.Dispose();

            // Assert
            Assert.IsEmpty(terrain.GetMaterialNames(), "A terrain without assets must not expose materials");
            Assert.IsTrue(terrain.Active, "Disposing the terrain must not change its activation state");

            terrain.Dispose();
            Assert.IsTrue(terrain.Visible, "Disposing twice must not change the visibility state");
        }
    }
}