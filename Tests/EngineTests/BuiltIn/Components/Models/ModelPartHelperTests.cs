using Engine;
using Engine.BuiltIn.Components.Models;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace EngineTests.BuiltIn.Components.Models
{
    /// <summary>
    /// Tests for the model part helper
    /// </summary>
    /// <remarks>
    /// The helper builds the part hierarchy from the mesh dependences, so these tests
    /// cover the validation of the dependences, the hierarchy creation, the part lookup
    /// and the transform accessors.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModelPartHelperTests
    {
        static Game game;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            game ??= new Game("Model part helper unit testing game");
        }

        static ModelPartHelper CreateHelper(string[] names, int[] dependences, EventHandler manipulatorChangedEvent = null)
        {
            var helper = new ModelPartHelper();
            helper.AddModelParts(names, dependences, manipulatorChangedEvent);
            return helper;
        }

        /// <summary>
        /// A fresh helper must be empty
        /// </summary>
        [TestMethod()]
        public void Count_ShouldBeZeroWhenEmpty()
        {
            // Arrange & Act
            var helper = new ModelPartHelper();

            // Assert
            Assert.AreEqual(0, helper.Count, "A fresh helper must have no parts");
            Assert.IsNull(helper.Root, "A fresh helper must have no root");
        }

        /// <summary>
        /// Adding parts without a parent must throw
        /// </summary>
        [TestMethod()]
        public void AddModelParts_ShouldThrowWhenThereIsNoParent()
        {
            // Arrange
            var helper = new ModelPartHelper();

            // Act & Assert
            Assert.Throws<EngineException>(
                () => helper.AddModelParts(["Root", "Child"], [0, 0], null),
                "A model without a parent must throw");
            Assert.AreEqual(0, helper.Count, "The failed add must not create parts");
        }

        /// <summary>
        /// Adding parts with more than one parent must throw
        /// </summary>
        [TestMethod()]
        public void AddModelParts_ShouldThrowWhenThereAreMultipleParents()
        {
            // Arrange
            var helper = new ModelPartHelper();

            // Act & Assert
            Assert.Throws<EngineException>(
                () => helper.AddModelParts(["Root", "Child"], [-1, -1], null),
                "A model with two parents must throw");
        }

        /// <summary>
        /// Adding parts with an out of range dependence must throw
        /// </summary>
        [TestMethod()]
        public void AddModelParts_ShouldThrowWithBadDependenceIndex()
        {
            // Arrange
            var helper = new ModelPartHelper();

            // Act & Assert
            Assert.Throws<EngineException>(
                () => helper.AddModelParts(["Root", "Child"], [-1, 5], null),
                "An out of range dependence must throw");
        }

        /// <summary>
        /// Adding parts must build the hierarchy and find the root
        /// </summary>
        [TestMethod()]
        public void AddModelParts_ShouldBuildTheHierarchy()
        {
            // Arrange
            var helper = new ModelPartHelper();

            // Act
            var parts = helper.AddModelParts(["Root", "Child", "Leaf"], [-1, 0, 1], null).ToList();

            // Assert
            Assert.AreEqual(3, helper.Count, "All parts must be created");
            Assert.AreEqual("Root", helper.Root.Name, "The part with no parent must be the root");
            Assert.AreSame(parts[0], helper.GetModelPartByName("Root"), "The parts must be reachable by name");
            Assert.AreSame(parts[0], parts[1].Parent, "The child must point to the root");
            Assert.AreSame(parts[1], parts[2].Parent, "The leaf must point to the child");
            Assert.IsNull(helper.GetModelPartByName("Missing"), "An unknown name must return null");
        }

        /// <summary>
        /// The manipulator changed event must subscribe to the child parts
        /// </summary>
        [TestMethod()]
        public void AddModelParts_ShouldSubscribeTheManipulatorEvent()
        {
            // Arrange
            var helper = new ModelPartHelper();
            int changes = 0;
            helper.AddModelParts(["Root", "Child"], [-1, 0], (_, _) => changes++);

            // Act
            helper.GetModelPartByName("Child").Manipulator.SetPosition(1f, 0f, 0f);
            helper.GetModelPartByName("Root").Manipulator.SetPosition(0f, 1f, 0f);

            // Assert
            Assert.AreEqual(1, changes, "Only the child manipulator must be subscribed");
        }

        /// <summary>
        /// Setting world transforms must ignore a null drawing data
        /// </summary>
        [TestMethod()]
        public void SetWorldTransforms_ShouldIgnoreNullData()
        {
            // Arrange
            var helper = CreateHelper(["Root"], [-1]);

            // Act
            helper.SetWorldTransforms(null);

            // Assert
            Assert.AreEqual(Matrix4x4.Identity, helper.GetWorldTransformByName("Root"), "A null data must leave the transforms untouched");
        }

        /// <summary>
        /// Setting world transforms must skip the parts without a mesh
        /// </summary>
        [TestMethod()]
        public void SetWorldTransforms_ShouldSkipMissingMeshes()
        {
            // Arrange
            var helper = CreateHelper(["Root", "Child"], [-1, 0]);

            using var drawData = new DrawingData(game, new DrawingDataDescription());

            // Act
            helper.SetWorldTransforms(drawData);

            // Assert
            Assert.AreEqual(Matrix4x4.Identity, helper.GetWorldTransformByName("Root"), "A part without mesh must keep its pose");
        }

        /// <summary>
        /// The transform accessors must return null for unknown parts
        /// </summary>
        [TestMethod()]
        public void TransformAccessors_ShouldReturnNullForUnknownParts()
        {
            // Arrange
            var helper = new ModelPartHelper();

            // Act & Assert
            Assert.IsNull(helper.GetWorldTransformByName("Missing"), "The world transform must be null");
            Assert.IsNull(helper.GetLocalTransformByName("Missing"), "The local transform must be null");
            Assert.IsNull(helper.GetPoseTransformByName("Missing"), "The pose transform must be null");
            Assert.IsNull(helper.GetPartTransformByName("Missing"), "The part transform must be null");
        }

        /// <summary>
        /// The transform accessors must expose the part transforms by name
        /// </summary>
        [TestMethod()]
        public void TransformAccessors_ShouldReturnThePartTransforms()
        {
            // Arrange
            var pose = Matrix4x4.Translation(new Vector3(2f, 3f, 4f));
            var helper = CreateHelper(["Root"], [-1]);
            helper.GetModelPartByName("Root").SetWorldTransform(pose);

            // Act & Assert
            Assert.AreEqual(pose, helper.GetWorldTransformByName("Root"), "The world transform must expose the pose");
            Assert.AreEqual(Matrix4x4.Identity, helper.GetLocalTransformByName("Root"), "A root local transform is the manipulator transform");
            Assert.AreEqual(pose, helper.GetPoseTransformByName("Root"), "The pose must expose the initial world transform");
            Assert.AreEqual(Matrix4x4.Identity, helper.GetPartTransformByName("Root"), "An unrotated part transform is the identity");
        }

        /// <summary>
        /// Updating must keep the manipulator transforms of the parts
        /// </summary>
        [TestMethod()]
        public void Update_ShouldKeepTheManipulatorTransforms()
        {
            // Arrange
            var helper = CreateHelper(["Root"], [-1]);
            var root = helper.GetModelPartByName("Root");
            root.Manipulator.SetPosition(1f, 2f, 3f);

            // Act
            helper.Update(game.GameTime);

            // Assert
            Assert.AreEqual(Matrix4x4.Translation(new Vector3(1f, 2f, 3f)), helper.GetWorldTransformByName("Root"), "The update must keep the manipulator transform");
        }
    }
}