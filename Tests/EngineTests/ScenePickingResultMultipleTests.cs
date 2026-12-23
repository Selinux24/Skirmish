using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Linq;

namespace EngineTests
{
    /// <summary>
    /// Tests for the multiple picking results collection
    /// </summary>
    /// <remarks>
    /// The collection sorts the picking results by distance on construction and exposes the
    /// nearest, fartest and minimum/maximum distance over the sorted results
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ScenePickingResultMultipleTests
    {
        const float Tolerance = 1e-3f;

        /// <summary>
        /// Builds a triangle picking result at the given distance
        /// </summary>
        static PickingResult<Triangle> Hit(float distance)
        {
            return new PickingResult<Triangle>(new Vector3(0f, 0f, distance), distance, new Triangle(Vector3.Zero, Vector3.UnitX, Vector3.UnitZ));
        }

        /// <summary>
        /// A null result list must be exposed as an empty collection
        /// </summary>
        [TestMethod()]
        public void Constructor_WithNullResults_ShouldExposeAnEmptyCollection()
        {
            // Arrange
            var sceneObject = new Mock<ISceneObject>().Object;

            // Act
            var results = new ScenePickingResultMultiple<Triangle>(sceneObject, null);

            // Assert
            Assert.AreSame(sceneObject, results.SceneObject, "The scene object must be the given one");
            Assert.IsEmpty(results.GetResults(), "A null result list must be exposed as empty");
            Assert.AreEqual(0f, results.Nearest().Distance, Tolerance, "The nearest result of an empty collection must be default");
            Assert.AreEqual(0f, results.Fartest().Distance, Tolerance, "The fartest result of an empty collection must be default");
            Assert.AreEqual(0f, results.GetMinimumDistance(), Tolerance, "The minimum distance of an empty collection must be default");
            Assert.AreEqual(0f, results.GetMaximumDistance(), Tolerance, "The maximum distance of an empty collection must be default");
        }

        /// <summary>
        /// A single result must be exposed without sorting
        /// </summary>
        [TestMethod()]
        public void Constructor_WithASingleResult_ShouldExposeIt()
        {
            // Arrange
            var sceneObject = new Mock<ISceneObject>().Object;

            // Act
            var results = new ScenePickingResultMultiple<Triangle>(sceneObject, [Hit(7f)]);

            // Assert
            Assert.HasCount(1, results.GetResults(), "The single result must be exposed");
            Assert.AreEqual(7f, results.Nearest().Distance, Tolerance, "The only result must be the nearest");
            Assert.AreEqual(7f, results.Fartest().Distance, Tolerance, "The only result must be the fartest");
            Assert.AreEqual(7f, results.GetMinimumDistance(), Tolerance, "The minimum distance must be the result distance");
            Assert.AreEqual(7f, results.GetMaximumDistance(), Tolerance, "The maximum distance must be the result distance");
        }

        /// <summary>
        /// Multiple results must be sorted ascending by distance
        /// </summary>
        [TestMethod()]
        public void Constructor_WithMultipleResults_ShouldSortThemAscendingByDistance()
        {
            // Arrange
            var sceneObject = new Mock<ISceneObject>().Object;

            // Act
            var results = new ScenePickingResultMultiple<Triangle>(sceneObject, [Hit(15f), Hit(5f), Hit(10f)]);

            // Assert
            var sorted = results.GetResults().ToList();
            Assert.HasCount(3, sorted, "All the results must be exposed");
            Assert.AreEqual(5f, sorted[0].Distance, Tolerance, "The first result must be the closest");
            Assert.AreEqual(10f, sorted[1].Distance, Tolerance, "The second result must be the middle one");
            Assert.AreEqual(15f, sorted[2].Distance, Tolerance, "The last result must be the farthest");
            Assert.AreEqual(5f, results.Nearest().Distance, Tolerance, "The nearest result must be the minimum distance");
            Assert.AreEqual(15f, results.Fartest().Distance, Tolerance, "The fartest result must be the maximum distance");
            Assert.AreEqual(5f, results.GetMinimumDistance(), Tolerance, "The minimum distance must be the nearest distance");
            Assert.AreEqual(15f, results.GetMaximumDistance(), Tolerance, "The maximum distance must be the fartest distance");
        }

        /// <summary>
        /// An empty result list must expose the default values
        /// </summary>
        [TestMethod()]
        public void Constructor_WithAnEmptyList_ShouldExposeTheDefaults()
        {
            // Arrange
            var sceneObject = new Mock<ISceneObject>().Object;

            // Act
            var results = new ScenePickingResultMultiple<Triangle>(sceneObject, []);

            // Assert
            Assert.AreSame(sceneObject, results.SceneObject, "The scene object must be the given one");
            Assert.IsEmpty(results.GetResults(), "An empty list must be exposed as empty");
            Assert.AreEqual(0f, results.Nearest().Distance, Tolerance, "The nearest result must be default");
            Assert.AreEqual(0f, results.Fartest().Distance, Tolerance, "The fartest result must be default");
            Assert.AreEqual(0f, results.GetMinimumDistance(), Tolerance, "The minimum distance must be default");
            Assert.AreEqual(0f, results.GetMaximumDistance(), Tolerance, "The maximum distance must be default");
        }
    }
}