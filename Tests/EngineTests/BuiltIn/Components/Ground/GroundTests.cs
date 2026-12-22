using Engine;
using Engine.BuiltIn.Components.Ground;
using Engine.Collections.Generic;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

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

        /// <summary>
        /// The picking hulls default to the full hull flag
        /// </summary>
        [TestMethod()]
        public void PickingHulls_ShouldDefaultToHull()
        {
            // Arrange & Act
            var terrain = CreateTerrain();

            // Assert
            Assert.AreEqual(PickingHullTypes.Hull, terrain.PickingHull, "The picking hull defaults to the hull");
            Assert.AreEqual(PickingHullTypes.Hull, terrain.PathFindingHull, "The pathfinding hull defaults to the hull");
        }

        /// <summary>
        /// Culling is disabled while there is no picking quadtree
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldNeverCullWithoutQuadtree()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act
            bool cull = terrain.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 5f), out float distance);

            // Assert
            Assert.IsFalse(cull, "A ground without quadtree is never culled");
            Assert.AreEqual(float.MaxValue, distance, Tolerance, "The distance must stay at the maximum value");
        }

        /// <summary>
        /// The bounding volumes collapse into the empty box at the origin
        /// </summary>
        [TestMethod()]
        public void BoundingVolumes_ShouldCollapseAtTheOriginWithoutQuadtree()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act
            BoundingBox box = terrain.GetBoundingBox();
            BoundingBox refreshedBox = terrain.GetBoundingBox(true);
            BoundingSphere sphere = terrain.GetBoundingSphere();
            OrientedBoundingBox oriented = terrain.GetOrientedBoundingBox();

            // Assert
            Assert.AreEqual(Vector3.Zero, box.Minimum, "An empty box collapses at the origin");
            Assert.AreEqual(Vector3.Zero, box.Maximum, "An empty box collapses at the origin");
            Assert.AreEqual(box, refreshedBox, "The refresh flag does not change the empty box");
            Assert.AreEqual(Vector3.Zero, sphere.Center, "The sphere is built from the empty box");
            Assert.AreEqual(0f, sphere.Radius, Tolerance, "The empty box yields a zero radius");
            Assert.AreEqual(Vector3.Zero, oriented.Size, "The oriented box wraps the empty box");
            Assert.AreEqual(box, oriented.GetBoundingBox(), "The oriented box wraps the empty box");
        }

        /// <summary>
        /// Geometry and bounding box queries return nothing while there is no quadtree
        /// </summary>
        [TestMethod()]
        public void GeometryQueries_ShouldReturnNothingWithoutQuadtree()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act & Assert
            Assert.IsEmpty(terrain.GetGeometry(), "A terrain without geometry exposes no triangles");
            Assert.IsEmpty(terrain.GetGeometry(true), "The refresh flag does not add triangles");
            Assert.IsEmpty(terrain.GetPoints(), "No triangle means no points");
            Assert.IsEmpty(terrain.GetBoundingBoxes(), "A terrain without quadtree exposes no bounding boxes");
            Assert.IsEmpty(terrain.GetBoundingBoxes(3), "A terrain without quadtree exposes no bounding boxes at any level");
        }

        /// <summary>
        /// The picking mode selects the hull flag before returning the geometry
        /// </summary>
        [TestMethod()]
        public void GeometryQueries_ShouldFollowThePickingModeAndTheHullFlags()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act
            bool picking = terrain.GetGeometry(PickingMode.Picking).Length > 0;
            bool pathFinding = terrain.GetGeometry(PickingMode.PathFinding).Length > 0;

            terrain.PickingHull = PickingHullTypes.Geometry;
            bool geometryHull = terrain.GetGeometry(PickingMode.Picking).Length > 0;

            terrain.PickingHull = PickingHullTypes.None;
            bool noneHull = terrain.GetGeometry(PickingMode.Picking).Length > 0;

            terrain.PathFindingHull = PickingHullTypes.Geometry;
            bool pathFindingGeometryHull = terrain.GetGeometry(PickingMode.PathFinding).Length > 0;

            // Assert
            Assert.IsFalse(picking, "The hull geometry is empty without quadtree");
            Assert.IsFalse(pathFinding, "The pathfinding hull geometry is empty without quadtree");
            Assert.IsFalse(geometryHull, "The raw geometry flag is empty without quadtree");
            Assert.IsFalse(noneHull, "The none hull returns nothing");
            Assert.IsFalse(pathFindingGeometryHull, "The pathfinding geometry flag is empty without quadtree");
        }

        /// <summary>
        /// The intersection volume follows the requested detection mode
        /// </summary>
        [TestMethod()]
        public void GetIntersectionVolume_ShouldFollowTheDetectionMode()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act
            ICullingVolume boxVolume = terrain.GetIntersectionVolume(IntersectDetectionMode.Box);
            ICullingVolume sphereVolume = terrain.GetIntersectionVolume(IntersectDetectionMode.Sphere);

            // Assert
            Assert.IsInstanceOfType<IntersectionVolumeAxisAlignedBox>(boxVolume, "The box mode builds a box volume");
            Assert.IsInstanceOfType<IntersectionVolumeSphere>(sphereVolume, "The sphere mode builds a sphere volume");
            Assert.AreEqual(0f, ((IntersectionVolumeSphere)sphereVolume).Sphere.Radius, Tolerance, "The sphere volume is degenerate");

            //A mesh volume requires at least one triangle, and the ground exposes none
            Assert.Throws<ArgumentException>(() => terrain.GetIntersectionVolume(IntersectDetectionMode.Mesh));
        }

        /// <summary>
        /// Grounds only expose a culling volume when the quadtree is available
        /// </summary>
        [TestMethod()]
        public void GetCullingVolume_ShouldBeNullWithoutQuadtree()
        {
            // Arrange
            var terrain = CreateTerrain();

            // Act
            ICullingVolume volume = terrain.GetCullingVolume();

            // Assert
            Assert.IsNull(volume, "A terrain without quadtree exposes no culling volume");
        }

        /// <summary>
        /// Culling uses the quadtree bounding box when the tree is available
        /// </summary>
        [TestMethod()]
        public void Cull_ShouldUseTheQuadtreeBoundingBox()
        {
            // Arrange
            var ground = CreateQuadGround("quad", GroundTriangles());

            // Act
            bool farCull = ground.Cull(0, new IntersectionVolumeSphere(new Vector3(1000f, 0f, 0f), 1f), out float farDistance);
            bool nearCull = ground.Cull(0, new IntersectionVolumeSphere(new Vector3(0.5f, 0f, 0.5f), 5f), out float nearDistance);

            // Assert
            Assert.IsTrue(farCull, "A volume far from the quadtree must cull the ground");
            Assert.AreEqual(float.MaxValue, farDistance, Tolerance, "A culled ground keeps the maximum distance");
            Assert.IsFalse(nearCull, "A volume overlapping the quadtree must not cull the ground");
            Assert.AreEqual(0f, nearDistance, Tolerance, "A visible ground is reported at zero distance");
        }

        /// <summary>
        /// The geometry queries read the quadtree leaf items
        /// </summary>
        [TestMethod()]
        public void GeometryQueries_WithQuadtree_ReturnTheLeafItems()
        {
            // Arrange
            var ground = CreateQuadGround("quad", GroundTriangles());

            // Act
            Triangle[] geometry = ground.GetGeometry();
            Vector3[] points = ground.GetPoints();
            BoundingBox box = ground.GetBoundingBox();

            // Assert
            Assert.IsGreaterThan(0, geometry.Length, "The leaf items are the ground triangles");
            Assert.HasCount(geometry.Length * 3, points, "Each triangle contributes three points");
            Assert.AreEqual(new Vector3(0f, 0f, 0f), box.Minimum, "The bounding box wraps the triangle");
            Assert.AreEqual(new Vector3(1f, 0f, 1f), box.Maximum, "The bounding box wraps the triangle");
            Assert.IsGreaterThan(0f, ground.GetBoundingSphere().Radius, "The sphere wraps the triangle");
            Assert.IsGreaterThan(0f, ground.GetOrientedBoundingBox().Size.X, "The oriented box wraps the triangle");
            Assert.IsGreaterThan(0, ground.GetBoundingBoxes().Length, "The quadtree exposes at least one bounding box");
        }

        /// <summary>
        /// The picking mode forwards to the quadtree with the configured hull
        /// </summary>
        [TestMethod()]
        public void GeometryQueries_WithQuadtree_ShouldFollowThePickingMode()
        {
            // Arrange
            var ground = CreateQuadGround("quad", GroundTriangles());

            // Act
            bool picking = ground.GetGeometry(PickingMode.Picking).Length > 0;
            bool pathFinding = ground.GetGeometry(PickingMode.PathFinding).Length > 0;

            ground.PickingHull = PickingHullTypes.None;
            bool noneHull = ground.GetGeometry(PickingMode.Picking).Length > 0;

            // Assert
            Assert.IsTrue(picking, "The hull geometry comes from the quadtree");
            Assert.IsTrue(pathFinding, "The pathfinding hull geometry comes from the quadtree");
            Assert.IsFalse(noneHull, "The none hull returns nothing");
        }

        /// <summary>
        /// The mesh intersection volume wraps the ground geometry
        /// </summary>
        [TestMethod()]
        public void GetIntersectionVolume_WithQuadtree_BuildsAMeshVolume()
        {
            // Arrange
            var ground = CreateQuadGround("quad", GroundTriangles());

            // Act
            ICullingVolume volume = ground.GetIntersectionVolume(IntersectDetectionMode.Mesh);

            // Assert
            Assert.IsInstanceOfType<IntersectionVolumeMesh>(volume, "The mesh mode builds a mesh volume");
            Assert.IsGreaterThan(0, ((IntersectionVolumeMesh)volume).Mesh.Length, "The mesh volume holds the ground triangles");
        }

        /// <summary>
        /// Ray picking is forwarded to the quadtree
        /// </summary>
        [TestMethod()]
        public void Pick_ShouldUseTheQuadtree()
        {
            // Arrange
            var ground = CreateQuadGround("quad", GroundTriangles());
            var ray = new PickingRay(new Vector3(0.2f, 10f, 0.2f), Vector3.UnitY * -1f, PickingHullTypes.Geometry, 100f);

            // Act
            bool nearest = ground.PickNearest(in ray, out PickingResult<Triangle> nearestResult);
            bool first = ground.PickFirst(in ray, out _);
            bool all = ground.PickAll(in ray, out PickingResult<Triangle>[] allResults);

            // Assert
            Assert.IsTrue(nearest, "The ray crosses the ground triangle");
            Assert.AreEqual(10f, nearestResult.Distance, Tolerance, "The triangle sits ten units below the ray origin");
            Assert.IsTrue(first, "The ray crosses the ground triangle");
            Assert.IsTrue(all, "The ray crosses the ground triangle");
            Assert.HasCount(1, allResults, "A single triangle is returned");
        }

        /// <summary>
        /// The sphere intersection walks the quadtree nodes
        /// </summary>
        [TestMethod()]
        public void IntersectsSphere_ShouldUseTheQuadtreeNodes()
        {
            // Arrange
            var ground = CreateQuadGround("quad", GroundTriangles());

            // Act
            bool near = ground.Intersects(new IntersectionVolumeSphere(new Vector3(0.5f, 0f, 0.5f), 2f), out PickingResult<Triangle> nearResult);
            bool far = ground.Intersects(new IntersectionVolumeSphere(new Vector3(100f, 0f, 0f), 1f), out _);

            // Assert
            Assert.IsTrue(near, "The sphere overlaps the ground triangle");
            Assert.AreEqual(0f, nearResult.Distance, Tolerance, "The intersection point is reported");
            Assert.IsFalse(far, "A sphere far from the quadtree finds no node");
        }

        /// <summary>
        /// Concrete description used to build a ground with a picking quadtree
        /// </summary>
        sealed class TestGroundDescription : GroundDescription
        {
        }

        /// <summary>
        /// Ground backed by a picking quadtree, to exercise the quadtree paths
        /// </summary>
        sealed class QuadGround : Ground<TestGroundDescription>
        {
            public QuadGround(Scene scene, string id, string name, Triangle[] triangles) : base(scene, id, name)
            {
                GroundPickingQuadtree = new PickingQuadTree<Triangle>(triangles, new Engine.Collections.QuadTreeOptions(3));
            }
        }

        /// <summary>
        /// Single triangle lying in the XZ plane
        /// </summary>
        static Triangle[] GroundTriangles()
        {
            return [new Triangle(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f))];
        }

        static QuadGround CreateQuadGround(string name, Triangle[] triangles)
        {
            return new QuadGround(scene, name, name, triangles);
        }
    }
}