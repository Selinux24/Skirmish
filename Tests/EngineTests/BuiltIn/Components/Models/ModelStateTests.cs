using Engine;
using Engine.BuiltIn.Components.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;

namespace EngineTests.BuiltIn.Components.Models
{
    /// <summary>
    /// Tests for the model state
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModelStateTests
    {
        /// <summary>
        /// A new model state must expose null and zeroed defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var state = new ModelState();

            // Assert
            Assert.IsNull(state.Id, "The id must default to null");
            Assert.IsNull(state.Name, "The name must default to null");
            Assert.IsFalse(state.Active, "The state must not be active by default");
            Assert.IsFalse(state.Visible, "The state must not be visible by default");
            Assert.AreEqual(0, state.ProcessingLayer, "The layer must default to zero");
            Assert.IsNull(state.OwnerId, "The owner id must default to null");
            Assert.IsNull(state.Manipulator, "The manipulator state must default to null");
            Assert.IsNull(state.AnimationController, "The animation controller state must default to null");
            Assert.AreEqual(0u, state.TextureIndex, "The texture index must default to zero");
        }

        /// <summary>
        /// Every state field must round trip its value
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var manipulator = new Mock<IGameState>().Object;
            var animationController = new Mock<IGameState>().Object;

            // Act
            var state = new ModelState
            {
                Id = "model-1",
                Name = "model",
                Active = true,
                Visible = true,
                ProcessingLayer = 2,
                OwnerId = "owner",
                Manipulator = manipulator,
                AnimationController = animationController,
                TextureIndex = 3,
            };

            // Assert
            Assert.AreEqual("model-1", state.Id, "The id must round trip");
            Assert.AreEqual("model", state.Name, "The name must round trip");
            Assert.IsTrue(state.Active, "The active flag must round trip");
            Assert.IsTrue(state.Visible, "The visible flag must round trip");
            Assert.AreEqual(2, state.ProcessingLayer, "The layer must round trip");
            Assert.AreEqual("owner", state.OwnerId, "The owner id must round trip");
            Assert.AreSame(manipulator, state.Manipulator, "The manipulator state must round trip");
            Assert.AreSame(animationController, state.AnimationController, "The animation controller state must round trip");
            Assert.AreEqual(3u, state.TextureIndex, "The texture index must round trip");
        }
    }

    /// <summary>
    /// Tests for the instanced model state
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModelInstancedStateTests
    {
        /// <summary>
        /// A new instanced model state must expose zeroed defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var state = new ModelInstancedState();

            // Assert
            Assert.AreEqual(0u, state.MaximumCount, "The maximum count must default to zero");
            Assert.IsEmpty(state.Instances, "The instance list must default to empty");
        }

        /// <summary>
        /// Every state field must round trip its value
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            IEnumerable<IGameState> instances = [new Mock<IGameState>().Object, new Mock<IGameState>().Object];

            // Act
            var state = new ModelInstancedState
            {
                MaximumCount = 50,
                Instances = instances,
            };

            // Assert
            Assert.AreEqual(50u, state.MaximumCount, "The maximum count must round trip");
            Assert.AreSame(instances, state.Instances, "The instance list must round trip");
            Assert.HasCount(2, state.Instances, "Both instances must be reported");
        }
    }
}