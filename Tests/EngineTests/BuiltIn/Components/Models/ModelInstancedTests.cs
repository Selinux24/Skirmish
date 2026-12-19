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
    /// Tests for the instanced model component
    /// </summary>
    /// <remarks>
    /// The instanced drawing paths need mesh content and initialized buffers, so only the state
    /// reachable without loading a model is covered here: construction, the guards and the disposal.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModelInstancedTests
    {
        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Model instanced unit testing game");

            scene = new Scene(game);
        }

        ModelInstanced CreateModel(string name = "model")
        {
            return new ModelInstanced(scene, name, name);
        }

        /// <summary>
        /// A new instanced model must expose the documented defaults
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
            Assert.IsFalse(model.Active, "A new instanced model must be inactive");
            Assert.IsFalse(model.Visible, "An instanced model is only visible once its assets are read");
            Assert.AreEqual(0u, model.MaximumCount, "The default maximum count is zero");
            Assert.AreEqual(0, model.VisibleCount, "An invisible instanced model reports no visible instances");
            Assert.IsNull(model.SkinningData, "A model without geometry exposes no skinning data");
        }

        /// <summary>
        /// The constructor must reject an invalid scene or id
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldRejectInvalidArguments()
        {
            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new ModelInstanced(null, "model", "model"), "The scene must be specified");
            Assert.ThrowsExactly<ArgumentNullException>(() => new ModelInstanced(scene, null, "model"), "An id must be specified");
        }

        /// <summary>
        /// Reading assets without geometry must fail before the instances are created
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_WithoutGeometry_ShouldFail()
        {
            // Arrange
            var model = CreateModel();

            // Act && Assert
            var exception = await Assert.ThrowsExactlyAsync<EngineException>(async () => await model.ReadAssets(new ModelInstancedDescription()));
            Assert.Contains("No geometry found", exception.Message, "The exception must report the missing geometry");

            // The base read already applied the description settings before the geometry failure
            Assert.IsNotNull(model.Description, "The description must be stored");
            Assert.IsTrue(model.Active, "The starts active flag must be applied");
            Assert.AreEqual(CullingVolumeTypes.SphericVolume, model.CullingVolumeType, "The culling volume type must come from the description");
            Assert.AreEqual(0u, model.MaximumCount, "A failed read must not create instances");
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
        /// Reading a description without instances must be rejected
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_ZeroInstances_ShouldThrow()
        {
            // Arrange
            var model = CreateModel();
            var description = new ModelInstancedDescription { Instances = 0 };

            // Act && Assert
            var exception = await Assert.ThrowsExactlyAsync<ArgumentException>(async () => await model.ReadAssets(description));
            Assert.Contains("Instances parameter must be more than 0", exception.Message, "The exception must report the invalid instance count");
            Assert.AreEqual(0u, model.MaximumCount, "A rejected read must not create instances");
        }

        /// <summary>
        /// Setting positions or transforms without instances must be ignored
        /// </summary>
        [TestMethod()]
        public void SetPositions_WithoutInstances_ShouldBeIgnored()
        {
            // Arrange
            var model = CreateModel();

            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => model.SetPositions(null), "The positions must be specified");
            model.SetPositions([]);
            model.SetPositions([Vector3.One]);
            Assert.AreEqual(0, model.VisibleCount, "No instance must be touched");
        }

        /// <summary>
        /// Setting transforms without instances must be ignored
        /// </summary>
        [TestMethod()]
        public void SetTransforms_WithoutInstances_ShouldBeIgnored()
        {
            // Arrange
            var model = CreateModel();

            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => model.SetTransforms(null), "The transforms must be specified");
            model.SetTransforms([]);
            model.SetTransforms([Matrix4x4.Identity]);
            Assert.AreEqual(0, model.VisibleCount, "No instance must be touched");
        }

        /// <summary>
        /// Culling without visible instances must not cull
        /// </summary>
        [TestMethod()]
        public void Cull_WithoutInstances_ShouldNotCull()
        {
            // Arrange
            var model = CreateModel();
            var volume = new IntersectionVolumeSphere(Vector3.Zero, 10);

            // Act
            var culled = model.Cull(0, volume, out float distance);

            // Assert
            Assert.IsTrue(culled, "An instanced model without visible instances is always kept");
            Assert.AreEqual(float.MaxValue, distance, "The distance must stay at the maximum value");
        }

        /// <summary>
        /// Drawing an invisible instanced model must be skipped
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWhenInvisible()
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
            Assert.IsFalse(model.Draw(context), "An invisible instanced model draws nothing");
            Assert.IsFalse(model.DrawShadows(shadowsContext), "An invisible instanced model casts no shadows");
        }

        /// <summary>
        /// The instance collection queries must reject the missing instance list
        /// </summary>
        [TestMethod()]
        public void InstanceQueries_WithoutInstances_ShouldThrow()
        {
            // Arrange
            var model = CreateModel();

            // Act && Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => model.GetComponents<ICullable>(), "The instance list is missing");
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
            Assert.IsTrue(model.Active, "A foreign state must not change the instanced model");
        }

        /// <summary>
        /// Disposing must be safe and repeatable without assets
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutAssets()
        {
            // Arrange
            var model = CreateModel();

            // Act
            model.Dispose();
            model.Dispose();

            // Assert
            Assert.AreEqual(0, model.VisibleCount, "Disposing must not create instances");
            Assert.IsEmpty(model.GetMaterials(), "Disposing must leave no materials behind");
        }
    }
}