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
    /// Tests for the model component
    /// </summary>
    /// <remarks>
    /// The model drawing paths need mesh content, so only the state reachable without loading a model
    /// is covered here: construction, the picking fallbacks, the guards and the material contract.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModelTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Model unit testing game");

            scene = new Scene(game);
        }

        Model CreateModel(string name = "model")
        {
            return new Model(scene, name, name);
        }

        /// <summary>
        /// A new model must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var model = CreateModel();

            // Assert
            Assert.AreEqual("model", model.Id, "The id must be the one given to the constructor");
            Assert.AreEqual("model", model.Name, "The name must be the one given to the constructor");
            Assert.AreSame(scene, model.Scene, "The scene must be the one given to the constructor");
            Assert.IsFalse(model.Active, "A new model must be inactive");
            Assert.IsFalse(model.Visible, "A model is only visible once its assets are read");
            Assert.AreEqual(SceneObjectUsages.None, model.Usage, "The default usage must be none");
            Assert.AreEqual(0, model.ProcessingLayer, "The default layer must be zero");
            Assert.AreEqual(0, model.ModelPartCount, "A model without parts reports no parts");
            Assert.IsEmpty(model.Lights, "The lights stay unset until the content is read");
            Assert.IsNull(model.AnimationController, "The animation controller is built when the content is read");
            Assert.IsNull(model.SkinningData, "A model without geometry exposes no skinning data");
            Assert.AreEqual(LevelOfDetail.None, model.LevelOfDetail, "The default level of detail is none");
            Assert.AreEqual(0u, model.TextureIndex, "The default texture index is zero");
            Assert.AreEqual(Color4.White, model.TintColor, "The default tint color must be white");
            Assert.AreEqual(CullingVolumeTypes.None, model.CullingVolumeType, "The culling volume type is set by the description");
            Assert.AreEqual(ColliderTypes.None, model.ColliderType, "The collider type is set by the description");
            Assert.IsFalse(model.UseAnisotropicFiltering, "Anisotropic filtering is set by the description");
        }

        /// <summary>
        /// The constructor must reject an invalid scene or id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRejectInvalidArguments()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new Model(null, "model", "model"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new Model(scene, null, "model"), "An id must be specified");
        }

        /// <summary>
        /// Reading assets without geometry must fail before the model is ready
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithoutGeometry_ShouldFail()
        {
            // Arrange
            var model = CreateModel();

            // Act && Assert
            var exception = await Assert.ThrowsExactlyAsync<EngineException>(async () => await model.ReadAssets(new ModelDescription()));
            Assert.Contains("No geometry found", exception.Message, "The exception must report the missing geometry");

            // The base read already applied the description settings before the geometry failure
            Assert.IsNotNull(model.Description, "The description must be stored");
            Assert.IsTrue(model.Active, "The starts active flag must be applied");
            Assert.AreEqual(CullingVolumeTypes.SphericVolume, model.CullingVolumeType, "The culling volume type must come from the description");
            Assert.AreEqual(PickingHullTypes.Default, model.PickingHull, "The picking hull must come from the description");
            Assert.AreEqual(PickingHullTypes.None, model.PathFindingHull, "The path finding hull must come from the description");
            Assert.IsNull(model.AnimationController, "A failed read must not build the animation controller");
        }

        /// <summary>
        /// Reading a null description must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_NullDescription_ShouldThrow()
        {
            // Arrange
            var model = CreateModel();

            // Act && Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await model.ReadAssets(null));
        }

        /// <summary>
        /// The level of detail must resolve through the empty mesh collection
        /// </summary>
        [TestMethod()]
        public void SetLOD_ShouldResolveToDefault()
        {
            // Arrange
            var model = CreateModel();

            // Act
            model.SetLOD(Vector3.Zero);

            // Assert
            Assert.AreEqual(LevelOfDetail.Minimum, model.LevelOfDetail, "Without meshes the nearest LOD is the default one");
        }

        /// <summary>
        /// Drawing without drawing data must be skipped
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWithoutDrawingData()
        {
            // Arrange
            var model = CreateModel();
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

            // Act && Assert
            Assert.IsFalse(model.Draw(context), "An invisible model draws nothing");
            Assert.IsFalse(model.DrawShadows(shadowsContext), "An invisible model casts no shadows");

            model.Visible = true;
            Assert.IsFalse(model.Draw(context), "A model without drawing data draws nothing");
            Assert.IsFalse(model.DrawShadows(shadowsContext), "A model without drawing data casts no shadows");
        }

        /// <summary>
        /// The material contract must stay empty until the content is read
        /// </summary>
        [TestMethod()]
        public void Materials_ShouldBeEmptyWithoutContent()
        {
            // Arrange
            var model = CreateModel();

            // Act
            var names = model.GetMaterialNames();
            var materials = model.GetMaterials();
            var material = model.GetMaterial("rock");
            var replaced = model.ReplaceMaterial("rock", null);

            // Assert
            Assert.IsEmpty(names, "A model without content exposes no material names");
            Assert.IsEmpty(materials, "A model without content exposes no materials");
            Assert.IsNull(material, "An unknown material must not be found");
            Assert.IsFalse(replaced, "Replacing a material without content reports no change");
        }

        /// <summary>
        /// The LOD queries must stay empty without meshes
        /// </summary>
        [TestMethod()]
        public void LodQueries_ShouldStayEmpty()
        {
            // Arrange
            var model = CreateModel();

            // Act && Assert
            Assert.IsNull(model.GetDrawingData(LevelOfDetail.High), "No drawing data must be returned");
            Assert.IsNull(model.GetFirstDrawingData(LevelOfDetail.Minimum), "No first drawing data must be returned");
            Assert.IsEmpty(model.GetDrawingDataCollection(), "No drawing data collection must be returned");
            Assert.AreEqual(LevelOfDetail.Minimum, model.GetLODNearest(LevelOfDetail.High), "The nearest LOD is the default one");
        }

        /// <summary>
        /// Culling with the default volume type must not cull
        /// </summary>
        [TestMethod()]
        public void Cull_NoneVolumeType_ShouldNotCull()
        {
            // Arrange
            var model = CreateModel();
            var volume = new IntersectionVolumeSphere(Vector3.Zero, 10);

            // Act
            var culled = model.Cull(0, volume, out float distance);

            // Assert
            Assert.IsFalse(culled, "The None volume type never culls");
            Assert.AreEqual(float.MaxValue, distance, "The distance must stay at the maximum value");
        }

        /// <summary>
        /// Setting a null manipulator must be discarded and a new one must replace the current
        /// </summary>
        [TestMethod()]
        public void SetManipulator_ShouldHonorReplacement()
        {
            // Arrange
            var model = CreateModel();
            var current = model.Manipulator;
            var replacement = new Manipulator3D();
            replacement.SetPosition(new Vector3(1, 2, 3));

            // Act
            model.SetManipulator(null);
            var kept = model.Manipulator;
            model.SetManipulator(replacement);

            // Assert
            Assert.AreSame(current, kept, "A null manipulator must be discarded");
            Assert.AreSame(replacement, model.Manipulator, "The new manipulator must replace the current one");
        }

        /// <summary>
        /// Without model parts, the transform queries must fall back to the manipulator transform
        /// </summary>
        [TestMethod()]
        public void TransformQueries_WithoutParts_ShouldUseManipulator()
        {
            // Arrange
            var model = CreateModel();
            model.Manipulator.SetPosition(new Vector3(1, 2, 3));

            // Act
            var local = model.GetLocalTransformByName("part");
            var world = model.GetWorldTransformByName("part");
            var pose = model.GetPoseTransformByName("part");
            var part = model.GetPartTransformByName("part");
            var partByName = model.GetModelPartByName("part");

            // Assert
            Assert.AreEqual(model.Manipulator.GlobalTransform, local, "The local transform must be the manipulator global transform");
            Assert.AreEqual(model.Manipulator.GlobalTransform, world, "The world transform must be the manipulator global transform");
            Assert.AreEqual(Matrix4x4.Identity, pose, "The pose transform must be identity without parts");
            Assert.AreEqual(model.Manipulator.GlobalTransform, part, "The part transform must be the manipulator global transform");
            Assert.IsNull(partByName, "An unknown part must not be found");
        }

        /// <summary>
        /// The picking hull flags must drive the picking geometry
        /// </summary>
        [TestMethod()]
        public void GetGeometry_ShouldHonorHullFlags()
        {
            // Arrange
            var model = CreateModel();

            // Act && Assert
            Assert.IsEmpty(model.GetGeometry(PickingMode.Picking), "The default hull must expose no geometry");

            model.PickingHull = PickingHullTypes.Coarse;
            Assert.IsNotEmpty(model.GetGeometry(PickingMode.Picking), "The coarse hull must expose the bounding volume triangles");

            model.PickingHull = PickingHullTypes.Hull;
            Assert.IsEmpty(model.GetGeometry(PickingMode.Picking), "The hull flag must fall back to the empty mesh geometry");

            model.PickingHull = PickingHullTypes.Geometry;
            Assert.IsEmpty(model.GetGeometry(PickingMode.Picking), "The model without geometry must expose no triangles");

            Assert.IsEmpty(model.GetGeometry(PickingMode.PathFinding), "The path finding mode must use the path finding hull");
        }

        /// <summary>
        /// Points and geometry must be empty without mesh data
        /// </summary>
        [TestMethod()]
        public void GeometryQueries_ShouldBeEmptyWithoutMesh()
        {
            // Arrange
            var model = CreateModel();

            // Act
            var points = model.GetPoints();
            var triangles = model.GetGeometry();

            // Assert
            Assert.IsEmpty(points, "A model without geometry exposes no points");
            Assert.IsEmpty(triangles, "A model without geometry exposes no triangles");
        }

        /// <summary>
        /// The picking tests must miss without mesh data
        /// </summary>
        [TestMethod()]
        public void Picking_ShouldMissWithoutMesh()
        {
            // Arrange
            var model = CreateModel();
            var ray = new PickingRay(new Ray(Vector3.Zero - Vector3.UnitZ * 10, Vector3.UnitZ), PickingHullTypes.Default);

            // Act
            var nearest = model.PickNearest(in ray, out _);
            var first = model.PickFirst(in ray, out _);
            var all = model.PickAll(in ray, out PickingResult<Triangle>[] results);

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
            var model = CreateModel();
            model.Manipulator.SetPosition(Vector3.Zero);

            // Act
            var far = model.Intersects(new IntersectionVolumeSphere(new Vector3(1000, 0, 0), 1), out _);
            var near = model.Intersects(new IntersectionVolumeSphere(Vector3.Zero, 10), out _);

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
            var model = CreateModel();

            // Act
            var box = model.GetIntersectionVolume(IntersectDetectionMode.Box);
            var sphere = model.GetIntersectionVolume(IntersectDetectionMode.Sphere);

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
            var model = CreateModel();

            // Act && Assert
            Assert.ThrowsExactly<ArgumentException>(() => model.GetIntersectionVolume(IntersectDetectionMode.Mesh), "The empty mesh volume must be rejected");
        }

        /// <summary>
        /// Setting a foreign state must be ignored
        /// </summary>
        [TestMethod()]
        public void SetState_WrongType_ShouldBeIgnored()
        {
            // Arrange
            var model = CreateModel();
            model.Active = true;

            // Act
            model.SetState(null);

            // Assert
            Assert.IsTrue(model.Active, "A foreign state must not change the model");
        }

        /// <summary>
        /// The string representation must carry the model identity
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldCarryIdentity()
        {
            // Arrange
            var model = CreateModel();

            // Act
            var text = model.ToString();

            // Assert
            Assert.Contains(model.Id, text, "The text must contain the model id");
        }
    }
}