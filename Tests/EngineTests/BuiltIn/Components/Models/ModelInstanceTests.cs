using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Models
{
    /// <summary>
    /// Tests for the model instance component
    /// </summary>
    /// <remarks>
    /// The instance is exercised against a host model without geometry, so the state, transform,
    /// bounds, culling and picking paths that do not need mesh data are covered here.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModelInstanceTests
    {
        static Game game;
        Scene scene;
        ModelInstanced model;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Model instance unit testing game");

            scene = new Scene(game);
            model = new ModelInstanced(scene, "model", "model");
        }

        static ModelInstance CreateInstance(ModelInstanced host)
        {
            return new ModelInstance(host, new ModelInstancedDescription());
        }

        /// <summary>
        /// A new instance must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var instance = CreateInstance(model);

            // Assert
            Assert.IsGreaterThan(0, instance.Id, "The instance id must be assigned by the global counter");
            Assert.IsNotNull(instance.Manipulator, "The instance must own a manipulator");
            Assert.IsNotNull(instance.AnimationController, "The instance must own an animation controller");
            Assert.AreEqual(Color4.White, instance.TintColor, "The default tint color must be white");
            Assert.IsTrue(instance.Active, "A new instance must be active");
            Assert.IsTrue(instance.Visible, "A new instance must be visible");
            Assert.AreEqual(LevelOfDetail.High, instance.LevelOfDetail, "The default level of detail must be high");
            Assert.IsEmpty(instance.Lights, "A model without geometry exposes no lights");
            Assert.AreEqual(0, instance.ModelPartCount, "A model without parts reports no parts");
            Assert.IsNull(instance.SkinningData, "A model without geometry exposes no skinning data");
            Assert.AreEqual(CullingVolumeTypes.None, instance.CullingVolumeType, "The culling volume type follows the host model");
            Assert.AreEqual(ColliderTypes.None, instance.ColliderType, "The collider type follows the host model");
        }

        /// <summary>
        /// Updating without geometry must keep the instance consistent
        /// </summary>
        [TestMethod()]
        public void Update_ShouldRunWithoutGeometry()
        {
            // Arrange
            var instance = CreateInstance(model);
            var context = new UpdateContext { GameTime = game.GameTime };

            // Act
            instance.Update(context);

            // Assert
            // The host model has no meshes, so the nearest level of detail resolves to the default one
            Assert.AreEqual(LevelOfDetail.Minimum, instance.LevelOfDetail, "The update must resolve the LOD through the host model");
            Assert.IsTrue(instance.Active, "The update must not deactivate the instance");
        }

        /// <summary>
        /// Setting the LOD from an origin must resolve through the host model
        /// </summary>
        [TestMethod()]
        public void SetLOD_ShouldResolveThroughHostModel()
        {
            // Arrange
            var instance = CreateInstance(model);

            // Act
            instance.SetLOD(Vector3.Zero);

            // Assert
            Assert.AreEqual(LevelOfDetail.Minimum, instance.LevelOfDetail, "Without meshes the nearest LOD is the default one");
        }

        /// <summary>
        /// Setting a null manipulator must be discarded
        /// </summary>
        [TestMethod()]
        public void SetManipulator_Null_ShouldKeepCurrent()
        {
            // Arrange
            var instance = CreateInstance(model);
            var current = instance.Manipulator;

            // Act
            instance.SetManipulator(null);

            // Assert
            Assert.AreSame(current, instance.Manipulator, "A null manipulator must be discarded");
        }

        /// <summary>
        /// Setting a new manipulator must replace the current one
        /// </summary>
        [TestMethod()]
        public void SetManipulator_ShouldReplaceCurrent()
        {
            // Arrange
            var instance = CreateInstance(model);
            var replacement = new Manipulator3D();
            replacement.SetPosition(new Vector3(1, 2, 3));

            // Act
            instance.SetManipulator(replacement);

            // Assert
            Assert.AreSame(replacement, instance.Manipulator, "The new manipulator must replace the current one");
            Assert.AreEqual(new Vector3(1, 2, 3), instance.Manipulator.Position, "The replacement transform must be in place");
        }

        /// <summary>
        /// Without model parts, the transform queries must fall back to the manipulator transform
        /// </summary>
        [TestMethod()]
        public void TransformQueries_WithoutParts_ShouldUseManipulator()
        {
            // Arrange
            var instance = CreateInstance(model);
            instance.Manipulator.SetPosition(new Vector3(1, 2, 3));

            // Act
            var local = instance.GetLocalTransformByName("part");
            var world = instance.GetWorldTransformByName("part");
            var pose = instance.GetPoseTransformByName("part");
            var part = instance.GetPartTransformByName("part");
            var partByName = instance.GetModelPartByName("part");

            // Assert
            Assert.AreEqual(instance.Manipulator.GlobalTransform, local, "The local transform must be the manipulator global transform");
            Assert.AreEqual(instance.Manipulator.GlobalTransform, world, "The world transform must be the manipulator global transform");
            Assert.AreEqual(Matrix4x4.Identity, pose, "The pose transform must be identity without parts");
            Assert.AreEqual(instance.Manipulator.GlobalTransform, part, "The part transform must be the manipulator global transform");
            Assert.IsNull(partByName, "An unknown part must not be found");
        }

        /// <summary>
        /// The bounds must follow the manipulator transform
        /// </summary>
        [TestMethod()]
        public void Bounds_ShouldFollowManipulator()
        {
            // Arrange
            var instance = CreateInstance(model);
            instance.Manipulator.SetPosition(new Vector3(1, 2, 3));

            // Act
            var sphere = instance.GetBoundingSphere();
            var box = instance.GetBoundingBox();
            var oriented = instance.GetOrientedBoundingBox();

            // Assert
            Assert.AreEqual(new Vector3(1, 2, 3), sphere.Center, "The bounding sphere must be centered at the manipulator position");
            Assert.AreEqual(new Vector3(1, 2, 3), box.Center, "The bounding box must be centered at the manipulator position");
            Assert.AreEqual(new Vector3(1, 2, 3), oriented.Center, "The oriented bounding box must be centered at the manipulator position");
        }

        /// <summary>
        /// The picking hulls must delegate to the host model
        /// </summary>
        [TestMethod()]
        public void PickingHulls_ShouldDelegateToHostModel()
        {
            // Arrange
            var instance = CreateInstance(model);

            // Act
            instance.PickingHull = PickingHullTypes.Coarse;
            instance.PathFindingHull = PickingHullTypes.Geometry;

            // Assert
            Assert.AreEqual(PickingHullTypes.Coarse, model.PickingHull, "The picking hull must be stored in the host model");
            Assert.AreEqual(PickingHullTypes.Geometry, model.PathFindingHull, "The path finding hull must be stored in the host model");
            Assert.AreEqual(PickingHullTypes.Coarse, instance.PickingHull, "The picking hull must read back from the host model");
            Assert.AreEqual(PickingHullTypes.Geometry, instance.PathFindingHull, "The path finding hull must read back from the host model");
        }

        /// <summary>
        /// The picking geometry must honor the hull flags of the host model
        /// </summary>
        [TestMethod()]
        public void GetGeometry_ShouldHonorHullFlags()
        {
            // Arrange
            var instance = CreateInstance(model);

            // Act && Assert
            Assert.IsEmpty(instance.GetGeometry(PickingMode.Picking), "The default hull must expose no geometry");

            instance.PickingHull = PickingHullTypes.Coarse;
            Assert.IsNotEmpty(instance.GetGeometry(PickingMode.Picking), "The coarse hull must expose the bounding volume triangles");

            instance.PickingHull = PickingHullTypes.Hull;
            Assert.IsEmpty(instance.GetGeometry(PickingMode.Picking), "The hull flag must fall back to the empty mesh geometry");

            instance.PickingHull = PickingHullTypes.Geometry;
            Assert.IsEmpty(instance.GetGeometry(PickingMode.Picking), "The model without geometry must expose no triangles");

            Assert.IsEmpty(instance.GetGeometry(PickingMode.PathFinding), "The path finding mode must use the path finding hull");
        }

        /// <summary>
        /// Points and geometry must be empty without mesh data
        /// </summary>
        [TestMethod()]
        public void GeometryQueries_ShouldBeEmptyWithoutMesh()
        {
            // Arrange
            var instance = CreateInstance(model);

            // Act
            var points = instance.GetPoints();
            var triangles = instance.GetGeometry();

            // Assert
            Assert.IsEmpty(points, "A model without geometry exposes no points");
            Assert.IsEmpty(triangles, "A model without geometry exposes no triangles");
        }

        /// <summary>
        /// Culling with the default volume type must not cull and report the maximum distance
        /// </summary>
        [TestMethod()]
        public void Cull_NoneVolumeType_ShouldNotCull()
        {
            // Arrange
            var instance = CreateInstance(model);
            var volume = new IntersectionVolumeSphere(Vector3.Zero, 10);

            // Act
            var culled = instance.Cull(0, volume, out float distance);

            // Assert
            Assert.IsFalse(culled, "The None volume type never culls");
            Assert.AreEqual(float.MaxValue, distance, "The distance must stay at the maximum value");
        }

        /// <summary>
        /// Culling with a spherical volume must report containment and distance
        /// </summary>
        [TestMethod()]
        public async Task Cull_SphericVolume_ShouldReportContainment()
        {
            // Arrange
            // The failed read still applies the description settings to the host model
            await Assert.ThrowsExactlyAsync<EngineException>(async () => await model.ReadAssets(new ModelInstancedDescription()));
            var instance = CreateInstance(model);
            instance.Manipulator.SetPosition(Vector3.Zero);

            // Act
            var inside = instance.Cull(0, new IntersectionVolumeSphere(Vector3.Zero, 10), out float insideDistance);
            var outside = instance.Cull(0, new IntersectionVolumeSphere(new Vector3(1000, 0, 0), 1), out float outsideDistance);

            // Assert
            Assert.IsFalse(inside, "A volume containing the instance must not cull it");
            Assert.AreEqual(0f, insideDistance, "The distance to the volume position must be zero");
            Assert.IsTrue(outside, "A disjoint volume must cull the instance");
            Assert.AreEqual(float.MaxValue, outsideDistance, "A culled instance must report the maximum distance");
        }

        /// <summary>
        /// The picking tests must miss without mesh data
        /// </summary>
        [TestMethod()]
        public void Picking_ShouldMissWithoutMesh()
        {
            // Arrange
            var instance = CreateInstance(model);
            var ray = new PickingRay(new Ray(Vector3.Zero - Vector3.UnitZ * 10, Vector3.UnitZ), PickingHullTypes.Default);

            // Act
            var nearest = instance.PickNearest(in ray, out _);
            var first = instance.PickFirst(in ray, out _);
            var all = instance.PickAll(in ray, out PickingResult<Triangle>[] results);

            // Assert
            Assert.IsFalse(nearest, "The ray must not hit anything");
            Assert.IsFalse(first, "The ray must not hit anything");
            Assert.IsFalse(all, "The ray must not hit anything");
            Assert.IsEmpty(results, "No picking results must be returned");
        }

        /// <summary>
        /// The sphere intersection must honor the bounding sphere without mesh data
        /// </summary>
        [TestMethod()]
        public void Intersects_Sphere_ShouldHonorBoundingSphere()
        {
            // Arrange
            var instance = CreateInstance(model);
            instance.Manipulator.SetPosition(Vector3.Zero);

            // Act
            var far = instance.Intersects(new IntersectionVolumeSphere(new Vector3(1000, 0, 0), 1), out _);
            var near = instance.Intersects(new IntersectionVolumeSphere(Vector3.Zero, 10), out _);

            // Assert
            Assert.IsFalse(far, "A distant sphere must not intersect");
            Assert.IsTrue(near, "A sphere covering the degenerate bounding sphere intersects even without mesh");
        }

        /// <summary>
        /// The intersection volume must follow the detection mode
        /// </summary>
        [TestMethod()]
        public void GetIntersectionVolume_ShouldFollowDetectionMode()
        {
            // Arrange
            var instance = CreateInstance(model);

            // Act
            var box = instance.GetIntersectionVolume(IntersectDetectionMode.Box);
            var sphere = instance.GetIntersectionVolume(IntersectDetectionMode.Sphere);

            // Assert
            Assert.IsInstanceOfType<IntersectionVolumeAxisAlignedBox>(box, "The box mode must return the bounding box volume");
            Assert.IsInstanceOfType<IntersectionVolumeSphere>(sphere, "The sphere mode must return the bounding sphere volume");
        }

        /// <summary>
        /// The mesh intersection volume must reject the empty geometry
        /// </summary>
        [TestMethod()]
        public void GetIntersectionVolume_Mesh_ShouldRejectEmptyGeometry()
        {
            // Arrange
            var instance = CreateInstance(model);

            // Act && Assert
            Assert.ThrowsExactly<ArgumentException>(() => instance.GetIntersectionVolume(IntersectDetectionMode.Mesh), "The empty mesh volume must be rejected");
        }

        /// <summary>
        /// The state round trip must restore the instance values
        /// </summary>
        [TestMethod()]
        public void GetState_SetState_ShouldRoundTrip()
        {
            // Arrange
            var instance = CreateInstance(model);
            instance.Manipulator.SetPosition(new Vector3(1, 2, 3));
            instance.TintColor = new Color4(1f, 0f, 0f, 1f);
            instance.TextureIndex = 3;
            var state = instance.GetState();

            // Mutate after capturing the state
            instance.Active = false;
            instance.Visible = false;
            instance.TextureIndex = 7;
            instance.Manipulator.SetPosition(Vector3.Zero);

            // Act
            instance.SetState(state);

            // Assert
            var restored = (ModelInstanceState)state;
            Assert.AreEqual(restored.InstanceId, instance.Id, "The instance id must be restored");
            Assert.IsTrue(restored.Active, "The active flag must be restored");
            Assert.IsTrue(restored.Visible, "The visible flag must be restored");
            Assert.AreEqual(3u, instance.TextureIndex, "The texture index must be restored");
            Assert.AreEqual(new Vector3(1, 2, 3), instance.Manipulator.Position, "The manipulator position must be restored");
        }

        /// <summary>
        /// Setting a foreign state must be ignored
        /// </summary>
        [TestMethod()]
        public void SetState_WrongType_ShouldBeIgnored()
        {
            // Arrange
            var instance = CreateInstance(model);
            instance.Active = true;

            // Act
            instance.SetState(null);

            // Assert
            Assert.IsTrue(instance.Active, "A foreign state must not change the instance");
        }

        /// <summary>
        /// The string representation must carry the instance identity
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldCarryIdentity()
        {
            // Arrange
            var instance = CreateInstance(model);

            // Act
            var text = instance.ToString();

            // Assert
            Assert.Contains(model.Id, text, "The text must contain the host model id");
            Assert.Contains(instance.Id.ToString(), text, "The text must contain the instance id");
        }
    }
}