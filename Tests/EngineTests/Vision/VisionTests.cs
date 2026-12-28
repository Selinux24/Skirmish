using Engine;
using Engine.Mathematics;
using Engine.Vision;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.Vision
{
    /// <summary>
    /// Math tests for the vision area (no scene required)
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class VisionAreaTests
    {
        const float Tolerance = 1e-3f;
        static readonly float HalfPi = MathF.PI * 0.5f;

        /// <summary>
        /// A point inside the cone and range must be contained
        /// </summary>
        [TestMethod()]
        public void Contains_ShouldReturnTrueForPointInsideCone()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                Angle = HalfPi,
            };

            // Act && Assert
            Assert.IsTrue(area.Contains(new Vector3(0f, 0f, 5f)), "A point inside the cone and range must be contained");
            Assert.IsTrue(area.Contains(new Vector3(0f, 0f, 10f)), "A point at the maximum distance must be contained");
        }

        /// <summary>
        /// A point beyond the maximum distance must not be contained
        /// </summary>
        [TestMethod()]
        public void Contains_ShouldReturnFalseBeyondDistance()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                Angle = HalfPi,
            };

            // Act && Assert
            Assert.IsFalse(area.Contains(new Vector3(0f, 0f, 10.5f)), "A point beyond the maximum distance must not be contained");
        }

        /// <summary>
        /// A point inside the near distance must not be contained
        /// </summary>
        [TestMethod()]
        public void Contains_ShouldReturnFalseInsideNearDistance()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                NearDistance = 3f,
                Angle = HalfPi,
            };

            // Act && Assert
            Assert.IsFalse(area.Contains(new Vector3(0f, 0f, 1f)), "A point inside the near distance must not be contained");
            Assert.IsTrue(area.Contains(new Vector3(0f, 0f, 5f)), "A point beyond the near distance must be contained");
        }

        /// <summary>
        /// A point outside the horizontal angle must not be contained
        /// </summary>
        [TestMethod()]
        public void Contains_ShouldReturnFalseOutsideAngle()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                Angle = MathF.PI * 0.25f,
            };

            // Act && Assert
            Assert.IsFalse(area.Contains(new Vector3(5f, 0f, 1f)), "A point outside the horizontal angle must not be contained");
            Assert.IsTrue(area.Contains(new Vector3(1f, 0f, 5f)), "A point inside the horizontal angle must be contained");
        }

        /// <summary>
        /// A point beyond the vertical angle must not be contained
        /// </summary>
        [TestMethod()]
        public void Contains_ShouldReturnFalseOutsideVerticalAngle()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                Angle = HalfPi,
                VerticalAngle = MathF.PI * 0.1f,
            };

            // Act && Assert
            Assert.IsFalse(area.Contains(new Vector3(0f, 5f, 5f)), "A point beyond the vertical angle must not be contained");
            Assert.IsTrue(area.Contains(new Vector3(0f, 0.1f, 5f)), "A point inside the vertical angle must be contained");
        }

        /// <summary>
        /// Sync must copy the transform position and direction
        /// </summary>
        [TestMethod()]
        public void Sync_ShouldCopyTransform()
        {
            // Arrange
            var area = new VisionArea();
            var transform = new FakeTransform(new Vector3(1f, 2f, 3f), Vector3.UnitZ);

            // Act
            area.Sync(transform);

            // Assert
            Assert.AreEqual(1f, area.Origin.X, Tolerance, "Sync must copy the position X");
            Assert.AreEqual(2f, area.Origin.Y, Tolerance, "Sync must copy the position Y");
            Assert.AreEqual(3f, area.Origin.Z, Tolerance, "Sync must copy the position Z");
            Assert.AreEqual(0f, area.Direction.X, Tolerance, "Sync must copy the forward X");
            Assert.AreEqual(1f, area.Direction.Z, Tolerance, "Sync must copy the forward Z");
        }
    }

    /// <summary>
    /// Scene-based tests for the vision system queries and line of sight
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class VisionSystemTests
    {
        static readonly float HalfPi = MathF.PI * 0.5f;

        // Scene-defined layer masks (int bit flags, see ISceneObject.VisionLayers)
        const int UnitLayer = 1 << 0;
        const int VehicleLayer = 1 << 1;
        const int StructureLayer = 1 << 2;

        static Game game;
        static Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();
            game ??= new Game("Vision unit testing game");
            scene = new Scene(game);
        }

        [TestCleanup()]
        public void Cleanup()
        {
            scene?.Dispose();
            scene = null;
        }

        /// <summary>
        /// Query must detect objects inside the area and matching the detection layers
        /// </summary>
        [TestMethod()]
        public void Query_ShouldDetectObjectsInsideAreaAndLayers()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                Angle = HalfPi,
                DetectionLayers = UnitLayer,
            };
            scene.Components.AddComponent(new FakeVisionObject("in", new Vector3(0f, 0f, 5f), UnitLayer), SceneObjectUsages.Object, 0);
            scene.Components.AddComponent(new FakeVisionObject("wrongLayer", new Vector3(0f, 0f, 5f), VehicleLayer), SceneObjectUsages.Object, 0);
            scene.Components.AddComponent(new FakeVisionObject("far", new Vector3(0f, 0f, 50f), UnitLayer), SceneObjectUsages.Object, 0);

            // Act
            ISceneObject[] result = VisionSystem.Query(scene, area);

            // Assert
            Assert.HasCount(1, result, "Only the object inside the area and with the detection layer must be detected");
            Assert.AreEqual("in", result[0].Id, "The detected object must be the one inside the area");
        }

        /// <summary>
        /// Query must not detect objects outside the horizontal angle
        /// </summary>
        [TestMethod()]
        public void Query_ShouldNotDetectObjectsOutsideAngle()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                Angle = MathF.PI * 0.25f,
                DetectionLayers = UnitLayer,
            };
            scene.Components.AddComponent(new FakeVisionObject("side", new Vector3(5f, 0f, 1f), UnitLayer), SceneObjectUsages.Object, 0);

            // Act
            ISceneObject[] result = VisionSystem.Query(scene, area);

            // Assert
            Assert.IsEmpty(result, "An object outside the horizontal angle must not be detected");
        }

        /// <summary>
        /// Line of sight must be blocked by an occluder in the occlusion layers
        /// </summary>
        [TestMethod()]
        public void HasLineOfSight_ShouldReturnFalseWhenBlockedByOccluder()
        {
            // Arrange
            var occluder = new FakeOccluder("wall", new BoundingSphere(new Vector3(0f, 0f, 5f), 1f), new PickingResult<Triangle>(new Vector3(0f, 0f, 5f), 5f, default))
            {
                VisionLayers = StructureLayer
            };
            scene.Components.AddComponent(occluder, SceneObjectUsages.Object, 0);

            // Act
            bool visible = VisionSystem.HasLineOfSight(scene, Vector3.Zero, new Vector3(0f, 0f, 10f), StructureLayer);

            // Assert
            Assert.IsFalse(visible, "An occluder in the occlusion layers between the points must block the line of sight");
        }

        /// <summary>
        /// Line of sight must ignore occluders not in the occlusion layers
        /// </summary>
        [TestMethod()]
        public void HasLineOfSight_ShouldReturnTrueWhenOccluderLayerDoesNotMatch()
        {
            // Arrange
            var occluder = new FakeOccluder("wall", new BoundingSphere(new Vector3(0f, 0f, 5f), 1f), new PickingResult<Triangle>(new Vector3(0f, 0f, 5f), 5f, default))
            {
                VisionLayers = VehicleLayer
            };
            scene.Components.AddComponent(occluder, SceneObjectUsages.Object, 0);

            // Act
            bool visible = VisionSystem.HasLineOfSight(scene, Vector3.Zero, new Vector3(0f, 0f, 10f), StructureLayer);

            // Assert
            Assert.IsTrue(visible, "An occluder not in the occlusion layers must not block the line of sight");
        }

        /// <summary>
        /// Line of sight must be clear when there is no occluder
        /// </summary>
        [TestMethod()]
        public void HasLineOfSight_ShouldReturnTrueWithoutOccluders()
        {
            // Act
            bool visible = VisionSystem.HasLineOfSight(scene, Vector3.Zero, new Vector3(0f, 0f, 10f), StructureLayer);

            // Assert
            Assert.IsTrue(visible, "Without occluders the line of sight must be clear");
        }

        /// <summary>
        /// QueryVisible must exclude objects blocked by an occluder
        /// </summary>
        [TestMethod()]
        public void QueryVisible_ShouldExcludeBlockedObjects()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                Angle = HalfPi,
                DetectionLayers = UnitLayer,
                OcclusionLayers = StructureLayer,
            };
            scene.Components.AddComponent(new FakeVisionObject("target", new Vector3(0f, 0f, 8f), UnitLayer), SceneObjectUsages.Object, 0);
            var occluder = new FakeOccluder("wall", new BoundingSphere(new Vector3(0f, 0f, 4f), 1f), new PickingResult<Triangle>(new Vector3(0f, 0f, 4f), 4f, default))
            {
                VisionLayers = StructureLayer
            };
            scene.Components.AddComponent(occluder, SceneObjectUsages.Object, 0);

            // Act
            ISceneObject[] visible = VisionSystem.QueryVisible(scene, area);

            // Assert
            Assert.IsEmpty(visible, "An object blocked by an occluder must not be visible");
        }

        /// <summary>
        /// Vision object fake with a position for detection queries
        /// </summary>
        sealed class FakeVisionObject(string id, Vector3 position, int layers) : ISceneObject, ITransform
        {
            /// <inheritdoc/>
            public string Id { get; } = id;
            /// <inheritdoc/>
            public string Name { get; set; } = id;
            /// <inheritdoc/>
            public bool Active { get; set; } = true;
            /// <inheritdoc/>
            public Scene Scene { get; set; }
            /// <inheritdoc/>
            public SceneObjectUsages Usage { get; set; }
            /// <inheritdoc/>
            public int ProcessingLayer { get; set; }
            /// <inheritdoc/>
            public int VisionLayers { get; set; } = layers;
            /// <inheritdoc/>
            public bool HasOwner => Owner != null;
            /// <inheritdoc/>
            public ISceneObject Owner { get; set; }

            /// <inheritdoc/>
            public Vector3 Position { get; } = position;
            /// <inheritdoc/>
            public Vector3 Forward => Vector3.UnitZ;
            /// <inheritdoc/>
            public Vector3 Backward => Vector3.BackwardLH;
            /// <inheritdoc/>
            public Vector3 Left => Vector3.Left;
            /// <inheritdoc/>
            public Vector3 Right => Vector3.Right;
            /// <inheritdoc/>
            public Vector3 Up => Vector3.Up;
            /// <inheritdoc/>
            public Vector3 Down => Vector3.Down;
            /// <inheritdoc/>
            public Vector3 Velocity => Vector3.Zero;
            /// <inheritdoc/>
            public Vector3 Scaling => Vector3.One;
            /// <inheritdoc/>
            public Quaternion Rotation => Quaternion.Identity;
            /// <inheritdoc/>
            public Matrix4x4 LocalTransform => Matrix4x4.Identity;
            /// <inheritdoc/>
            public Matrix4x4 GlobalTransform => Matrix4x4.Identity;
        }

        /// <summary>
        /// Occluder fake implementing ray picking with a fixed hit
        /// </summary>
        sealed class FakeOccluder(string id, BoundingSphere sphere, PickingResult<Triangle> pick) : ISceneObject, IRayPickable<Triangle>
        {
            /// <inheritdoc/>
            public string Id { get; } = id;
            /// <inheritdoc/>
            public string Name { get; set; } = id;
            /// <inheritdoc/>
            public bool Active { get; set; } = true;
            /// <inheritdoc/>
            public Scene Scene { get; set; }
            /// <inheritdoc/>
            public SceneObjectUsages Usage { get; set; }
            /// <inheritdoc/>
            public int ProcessingLayer { get; set; }
            /// <inheritdoc/>
            public int VisionLayers { get; set; }
            /// <inheritdoc/>
            public bool HasOwner => Owner != null;
            /// <inheritdoc/>
            public ISceneObject Owner { get; set; }

            /// <inheritdoc/>
            public PickingHullTypes PickingHull { get; set; } = PickingHullTypes.Default;
            /// <inheritdoc/>
            public PickingHullTypes PathFindingHull { get; set; } = PickingHullTypes.None;

            /// <inheritdoc/>
            public bool PickNearest(in PickingRay ray, out PickingResult<Triangle> result)
            {
                result = pick;
                return true;
            }
            /// <inheritdoc/>
            public bool PickFirst(in PickingRay ray, out PickingResult<Triangle> result)
            {
                result = pick;
                return true;
            }
            /// <inheritdoc/>
            public bool PickAll(in PickingRay ray, out PickingResult<Triangle>[] results)
            {
                results = [pick];
                return true;
            }
            /// <inheritdoc/>
            public BoundingSphere GetBoundingSphere(bool refresh = false) => sphere;
            /// <inheritdoc/>
            public BoundingBox GetBoundingBox(bool refresh = false) => BoundingBox.FromSphere(sphere);
            /// <inheritdoc/>
            public OrientedBoundingBox GetOrientedBoundingBox(bool refresh = false) => new(GetBoundingBox());
            /// <inheritdoc/>
            public Triangle[] GetGeometry(PickingMode geometryType, bool refresh = false) => [];
            /// <inheritdoc/>
            public Triangle[] GetGeometry(bool refresh = false) => [];
            /// <inheritdoc/>
            public Vector3[] GetPoints(bool refresh = false) => [];
        }
    }

    /// <summary>
    /// Transform fake used to sync the vision area
    /// </summary>
    sealed class FakeTransform(Vector3 position, Vector3 forward) : ITransform
    {
        /// <inheritdoc/>
        public Vector3 Position { get; } = position;
        /// <inheritdoc/>
        public Vector3 Forward { get; } = forward;
        /// <inheritdoc/>
        public Vector3 Backward => Vector3.BackwardLH;
        /// <inheritdoc/>
        public Vector3 Left => Vector3.Left;
        /// <inheritdoc/>
        public Vector3 Right => Vector3.Right;
        /// <inheritdoc/>
        public Vector3 Up => Vector3.Up;
        /// <inheritdoc/>
        public Vector3 Down => Vector3.Down;
        /// <inheritdoc/>
        public Vector3 Velocity => Vector3.Zero;
        /// <inheritdoc/>
        public Vector3 Scaling => Vector3.One;
        /// <inheritdoc/>
        public Quaternion Rotation => Quaternion.Identity;
        /// <inheritdoc/>
        public Matrix4x4 LocalTransform => Matrix4x4.Identity;
        /// <inheritdoc/>
        public Matrix4x4 GlobalTransform => Matrix4x4.Identity;
    }
}