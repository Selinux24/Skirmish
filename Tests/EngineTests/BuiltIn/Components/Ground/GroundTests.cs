using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the shared ground behavior
    /// </summary>
    /// <remarks>
    /// The ground base class is abstract, so it is exercised through the terrain component. Only the
    /// paths reachable without a picking quadtree are covered: the ray picking fallbacks and the
    /// intersection delegation.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class GroundTests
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
            game ??= new Game("Ground unit testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a terrain to exercise the ground base class
        /// </summary>
        static Terrain CreateTerrain(string name = "ground")
        {
            return new Terrain(scene, name, name);
        }

        /// <summary>
        /// The ray picking helpers must be used while there is no picking quadtree
        /// </summary>
        [TestMethod()]
        public void Pick_ShouldFailWithoutGeometry()
        {
            // Arrange
            var terrain = CreateTerrain();
            var ray = new PickingRay(Vector3.Zero, Vector3.UnitY, PickingHullTypes.Geometry, 100f);

            // Act
            bool nearest = terrain.PickNearest(in ray, out PickingResult<Triangle> nearestResult);
            bool first = terrain.PickFirst(in ray, out PickingResult<Triangle> firstResult);
            bool all = terrain.PickAll(in ray, out PickingResult<Triangle>[] allResults);

            // Assert
            Assert.IsFalse(nearest, "A terrain without geometry must not pick anything");
            Assert.AreEqual(float.MaxValue, nearestResult.Distance, Tolerance, "The nearest result must stay empty");
            Assert.IsFalse(first, "A terrain without geometry must not pick anything");
            Assert.AreEqual(float.MaxValue, firstResult.Distance, Tolerance, "The first result must stay empty");
            Assert.IsFalse(all, "A terrain without geometry must not pick anything");
            Assert.IsEmpty(allResults, "No intersection must be listed");
        }

        /// <summary>
        /// The sphere intersection must fall back to the brute force mesh test
        /// </summary>
        /// <remarks>
        /// Without a quadtree the ground exposes no triangles, and the closest point of an empty mesh
        /// keeps the default distance, so every sphere reports an intersection.
        /// </remarks>
        [TestMethod()]
        public void IntersectsSphere_ShouldUseBruteForceWithoutQuadtree()
        {
            // Arrange
            var terrain = CreateTerrain();
            var volume = new IntersectionVolumeSphere(Vector3.Zero, 5f);

            // Act
            bool intersects = terrain.Intersects(volume, out PickingResult<Triangle> result);

            // Assert
            Assert.IsTrue(intersects, "An empty mesh reports the default distance, which the sphere contains");
            Assert.AreEqual(0f, result.Distance, Tolerance, "An empty mesh keeps the default zero distance");
            Assert.AreEqual(0f, result.Position.X, Tolerance, "An empty mesh keeps the default zero position");
            Assert.AreEqual(0f, result.Position.Z, Tolerance, "An empty mesh keeps the default zero position on the second axis");
        }

        /// <summary>
        /// The intersection detection must delegate to the collision helper
        /// </summary>
        /// <remarks>
        /// Grounds without a quadtree collapse into empty volumes at the origin, so two of them always
        /// report an intersection. A null intersectable and an unsupported volume type never do.
        /// </remarks>
        [TestMethod()]
        public void Intersects_ShouldFollowTheRequestedDetectionMode()
        {
            // Arrange
            var terrain = CreateTerrain("one");
            var other = CreateTerrain("two");
            var volume = new Mock<ICullingVolume>().Object;

            // Act
            bool boxToBox = terrain.Intersects(IntersectDetectionMode.Box, other, IntersectDetectionMode.Box);
            bool sphereToBox = terrain.Intersects(IntersectDetectionMode.Sphere, other, IntersectDetectionMode.Box);
            bool boxToVolume = terrain.Intersects(IntersectDetectionMode.Box, volume);
            bool nullOther = terrain.Intersects(IntersectDetectionMode.Box, null, IntersectDetectionMode.Box);

            // Assert
            Assert.IsTrue(boxToBox, "Two empty ground volumes collapse at the origin and do intersect");
            Assert.IsTrue(sphereToBox, "The degenerate sphere volume still collapses at the origin");
            Assert.IsFalse(boxToVolume, "An unsupported culling volume must not intersect the terrain");
            Assert.IsFalse(nullOther, "A null intersectable must not intersect the terrain");
        }
    }
}