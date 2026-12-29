using Engine;
using Engine.Mathematics;
using Engine.Vision;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.Vision
{
    /// <summary>
    /// Scene-defined vision layer masks shared by the vision tests
    /// </summary>
    static class VisionLayers
    {
        public const int Unit = 1 << 0;
        public const int Vehicle = 1 << 1;
        public const int Structure = 1 << 2;
    }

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

        /// <summary>
        /// A sphere inside the cone and range must be contained
        /// </summary>
        [TestMethod()]
        public void ContainsSphere_ShouldReturnTrueForSphereInsideCone()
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
            Assert.IsTrue(area.Contains(new BoundingSphere(new Vector3(0f, 0f, 5f), 1f)), "A sphere inside the cone and range must be contained");
        }

        /// <summary>
        /// A sphere beyond the maximum distance must not be contained
        /// </summary>
        [TestMethod()]
        public void ContainsSphere_ShouldReturnFalseBeyondDistance()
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
            Assert.IsFalse(area.Contains(new BoundingSphere(new Vector3(0f, 0f, 20f), 1f)), "A sphere beyond the maximum distance must not be contained");
        }

        /// <summary>
        /// A sphere entirely inside the near distance must not be contained
        /// </summary>
        [TestMethod()]
        public void ContainsSphere_ShouldReturnFalseInsideNearDistance()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 20f,
                NearDistance = 5f,
                Angle = HalfPi,
            };

            // Act && Assert
            Assert.IsFalse(area.Contains(new BoundingSphere(new Vector3(0f, 0f, 2f), 1f)), "A sphere entirely inside the near distance must not be contained");
            Assert.IsTrue(area.Contains(new BoundingSphere(new Vector3(0f, 0f, 8f), 1f)), "A sphere beyond the near distance must be contained");
        }

        /// <summary>
        /// A sphere outside the horizontal angle must not be contained
        /// </summary>
        [TestMethod()]
        public void ContainsSphere_ShouldReturnFalseOutsideAngle()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 20f,
                Angle = MathF.PI * 0.1f,
            };

            // Act && Assert
            Assert.IsFalse(area.Contains(new BoundingSphere(new Vector3(5f, 0f, 5f), 0.1f)), "A sphere outside the horizontal angle must not be contained");
            Assert.IsTrue(area.Contains(new BoundingSphere(new Vector3(5f, 0f, 5f), 4f)), "A wide enough sphere must reach into the cone angle");
        }

        /// <summary>
        /// A sphere containing the origin skips the angle test
        /// </summary>
        [TestMethod()]
        public void ContainsSphere_ShouldIgnoreAngleWhenTheSphereContainsTheOrigin()
        {
            // Arrange
            var area = new VisionArea
            {
                Origin = Vector3.Zero,
                Direction = Vector3.UnitZ,
                Distance = 10f,
                Angle = MathF.PI * 0.01f,
            };

            // Act && Assert
            Assert.IsTrue(area.Contains(new BoundingSphere(new Vector3(0f, 0f, 0.5f), 2f)), "A sphere containing the origin must be contained whatever the angle");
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

        const float Tolerance = 1e-3f;

        // Scene-defined layer masks (int bit flags, see ISceneObject.VisionLayers)
        const int UnitLayer = VisionLayers.Unit;
        const int VehicleLayer = VisionLayers.Vehicle;
        const int StructureLayer = VisionLayers.Structure;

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
        /// QueryVisible must keep the detected objects with a clear line of sight
        /// </summary>
        [TestMethod()]
        public void QueryVisible_ShouldKeepObjectsWithClearLineOfSight()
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

            // Act
            ISceneObject[] visible = VisionSystem.QueryVisible(scene, area);

            // Assert
            Assert.HasCount(1, visible, "An object with a clear line of sight must stay visible");
            Assert.AreEqual("target", visible[0].Id, "The visible object must be the detected one");
        }

        /// <summary>
        /// Query must skip the detected objects without a position
        /// </summary>
        [TestMethod()]
        public void Query_ShouldSkipObjectsWithoutPosition()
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
            scene.Components.AddComponent(new FakeStaticObject("noPosition"), SceneObjectUsages.Object, 0);

            // Act
            ISceneObject[] result = VisionSystem.Query(scene, area);

            // Assert
            Assert.IsEmpty(result, "An object without a position must not be detected");
        }

        /// <summary>
        /// The line of sight between the same point must be clear
        /// </summary>
        [TestMethod()]
        public void HasLineOfSight_SamePoint_ShouldReturnTrue()
        {
            // Arrange
            var point = new Vector3(0f, 0f, 5f);
            var occluder = new FakeOccluder("wall", new BoundingSphere(point, 1f), new PickingResult<Triangle>(point, 5f, default))
            {
                VisionLayers = StructureLayer
            };
            scene.Components.AddComponent(occluder, SceneObjectUsages.Object, 0);

            // Act && Assert
            Assert.IsTrue(VisionSystem.HasLineOfSight(scene, point, point, StructureLayer), "The line of sight between the same point must be clear");
        }

        /// <summary>
        /// CollectOccluders must return the active objects matching the occlusion layers
        /// </summary>
        [TestMethod()]
        public void CollectOccluders_ShouldReturnActiveObjectsInLayers()
        {
            // Arrange
            scene.Components.AddComponent(new FakeOccluder("wall", new BoundingSphere(Vector3.Zero, 1f), default) { VisionLayers = StructureLayer }, SceneObjectUsages.Object, 0);
            scene.Components.AddComponent(new FakeOccluder("vehicle", new BoundingSphere(Vector3.Zero, 1f), default) { VisionLayers = VehicleLayer }, SceneObjectUsages.Object, 0);
            scene.Components.AddComponent(new FakeOccluder("inactive", new BoundingSphere(Vector3.Zero, 1f), default) { VisionLayers = StructureLayer, Active = false }, SceneObjectUsages.Object, 0);

            // Act
            ISceneObject[] occluders = VisionSystem.CollectOccluders(scene, StructureLayer);

            // Assert
            Assert.HasCount(1, occluders, "Only the active objects in the occlusion layers must be collected");
            Assert.AreEqual("wall", occluders[0].Id, "The collected occluder must be the active one in the layers");
        }

        /// <summary>
        /// A ray cast must report the occluder hit collected by layers
        /// </summary>
        [TestMethod()]
        public void CastRay_ShouldHitTheOccluderInLayers()
        {
            // Arrange
            var occluder = new FakeOccluder("wall", new BoundingSphere(new Vector3(0f, 0f, 5f), 1f), new PickingResult<Triangle>(new Vector3(0f, 0f, 5f), 5f, default))
            {
                VisionLayers = StructureLayer
            };
            scene.Components.AddComponent(occluder, SceneObjectUsages.Object, 0);

            // Act
            VisionRayHit hit = VisionSystem.CastRay(scene, Vector3.Zero, Vector3.UnitZ, 10f, StructureLayer);

            // Assert
            Assert.IsTrue(hit.Hit, "The occluder in the layers must be hit");
            Assert.AreEqual(5f, hit.Distance, Tolerance, "The hit distance must be the occluder distance");
            Assert.AreEqual(5f, hit.Position.Z, Tolerance, "The hit position must be the occluder position");
            Assert.IsFalse(hit.Terrain, "An object hit is not a terrain hit");
        }

        /// <summary>
        /// A ray cast without hits must keep the maximum distance
        /// </summary>
        [TestMethod()]
        public void CastRay_ShouldMissWithoutHits()
        {
            // Act
            VisionRayHit hit = VisionSystem.CastRay(scene, Vector3.Zero, Vector3.UnitZ, 7f, StructureLayer);

            // Assert
            Assert.IsFalse(hit.Hit, "Without occluders or ground the ray must miss");
            Assert.AreEqual(7f, hit.Distance, Tolerance, "A missed ray must keep the maximum distance");
            Assert.IsFalse(hit.Terrain, "A missed ray is not a terrain hit");
        }

        /// <summary>
        /// A ray cast must report the ground hit as a terrain hit
        /// </summary>
        [TestMethod()]
        public void CastRay_ShouldReportTerrainHit()
        {
            // Arrange
            scene.Components.AddComponent(new FakeGround("ground", new Vector3(0f, 0f, 6f), 6f), SceneObjectUsages.Ground, 0);

            // Act
            VisionRayHit hit = VisionSystem.CastRay(scene, Vector3.Zero, Vector3.UnitZ, 10f, StructureLayer);

            // Assert
            Assert.IsTrue(hit.Hit, "The ground must be hit");
            Assert.IsTrue(hit.Terrain, "The ground hit must be reported as terrain");
            Assert.AreEqual(6f, hit.Distance, Tolerance, "The terrain hit distance must be the ground distance");
            Assert.AreEqual(6f, hit.Position.Z, Tolerance, "The terrain hit position must be the ground position");
        }

        /// <summary>
        /// An object hit closer than the ground must win over the terrain
        /// </summary>
        [TestMethod()]
        public void CastRay_ShouldPreferObjectHitOverTerrain()
        {
            // Arrange
            scene.Components.AddComponent(new FakeGround("ground", new Vector3(0f, 0f, 8f), 8f), SceneObjectUsages.Ground, 0);
            var occluder = new FakeOccluder("wall", new BoundingSphere(new Vector3(0f, 0f, 4f), 1f), new PickingResult<Triangle>(new Vector3(0f, 0f, 4f), 4f, default))
            {
                VisionLayers = StructureLayer
            };
            scene.Components.AddComponent(occluder, SceneObjectUsages.Object, 0);

            // Act
            VisionRayHit hit = VisionSystem.CastRay(scene, Vector3.Zero, Vector3.UnitZ, 10f, StructureLayer);

            // Assert
            Assert.AreEqual(4f, hit.Distance, Tolerance, "The nearest occluder must win over the ground");
            Assert.IsFalse(hit.Terrain, "The winning hit must be the occluder, not the terrain");
        }

        /// <summary>
        /// GetPosition must use the manipulator of a transformable object
        /// </summary>
        [TestMethod()]
        public void GetPosition_ShouldUseTheTransformableManipulator()
        {
            // Arrange
            var obj = new FakeTransformableObject("transformable", new Vector3(1f, 2f, 3f));

            // Act && Assert
            Vector3? position = VisionSystem.GetPosition(obj);
            Assert.IsNotNull(position, "A transformable object must report a position");
            Assert.AreEqual(2f, position.Value.Y, Tolerance, "The manipulator position must be used");
        }

        /// <summary>
        /// GetPosition must return no position for objects without a transform
        /// </summary>
        [TestMethod()]
        public void GetPosition_ShouldReturnNullWithoutTransform()
        {
            // Act && Assert
            Assert.IsNull(VisionSystem.GetPosition(new FakeStaticObject("static")), "An object without a transform must report no position");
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

    /// <summary>
    /// Base fake shared by the vision scene object fakes
    /// </summary>
    abstract class FakeSceneObject(string id) : ISceneObject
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
    }

    /// <summary>
    /// Scene object fake with a position for detection queries
    /// </summary>
    sealed class FakeVisionObject : FakeSceneObject, ITransform
    {
        private readonly Vector3 position;

        public FakeVisionObject(string id, Vector3 position, int layers) : base(id)
        {
            this.position = position;
            VisionLayers = layers;
        }

        /// <inheritdoc/>
        public Vector3 Position => position;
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
    /// Scene object fake without any transform
    /// </summary>
    sealed class FakeStaticObject(string id) : FakeSceneObject(id)
    {
    }

    /// <summary>
    /// Scene object fake reporting its manipulator position
    /// </summary>
    sealed class FakeTransformableObject : FakeSceneObject, ITransformable3D
    {
        public FakeTransformableObject(string id, Vector3 position) : base(id)
        {
            var manipulator = new Manipulator3D();
            manipulator.SetPosition(position);

            Manipulator = manipulator;
        }

        /// <inheritdoc/>
        public IManipulator3D Manipulator { get; private set; }

        /// <inheritdoc/>
        public void SetManipulator(IManipulator3D manipulator)
        {
            if (manipulator != null)
            {
                Manipulator = manipulator;
            }
        }
    }

    /// <summary>
    /// Occluder fake implementing ray picking with a fixed hit
    /// </summary>
    sealed class FakeOccluder(string id, BoundingSphere sphere, PickingResult<Triangle> pick) : FakeSceneObject(id), IRayPickable<Triangle>
    {
        private readonly BoundingSphere sphere = sphere;
        private readonly PickingResult<Triangle> pick = pick;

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

    /// <summary>
    /// Ground fake reporting a fixed hit for any ray, wide enough to always pass the coarse test
    /// </summary>
    sealed class FakeGround : FakeSceneObject, IRayPickable<Triangle>
    {
        private readonly Vector3 position;
        private readonly float distance;

        public FakeGround(string id, Vector3 position, float distance) : base(id)
        {
            this.position = position;
            this.distance = distance;
            Usage = SceneObjectUsages.Ground;
        }

        /// <inheritdoc/>
        public PickingHullTypes PickingHull { get; set; } = PickingHullTypes.Default;
        /// <inheritdoc/>
        public PickingHullTypes PathFindingHull { get; set; } = PickingHullTypes.None;

        /// <inheritdoc/>
        public bool PickNearest(in PickingRay ray, out PickingResult<Triangle> result)
        {
            result = new PickingResult<Triangle>(position, distance, new Triangle(Vector3.Zero, Vector3.UnitX, Vector3.UnitZ));
            return true;
        }
        /// <inheritdoc/>
        public bool PickFirst(in PickingRay ray, out PickingResult<Triangle> result)
        {
            result = new PickingResult<Triangle>(position, distance, new Triangle(Vector3.Zero, Vector3.UnitX, Vector3.UnitZ));
            return true;
        }
        /// <inheritdoc/>
        public bool PickAll(in PickingRay ray, out PickingResult<Triangle>[] results)
        {
            results = [];
            return false;
        }
        /// <inheritdoc/>
        public BoundingSphere GetBoundingSphere(bool refresh = false) => new(Vector3.Zero, 1000f);
        /// <inheritdoc/>
        public BoundingBox GetBoundingBox(bool refresh = false) => new(Vector3.One * -1000f, Vector3.One * 1000f);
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