using Engine;
using Engine.BuiltIn.Components.Particles;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Particles
{
    /// <summary>
    /// Tests for the particle emitter description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleEmitterDescriptionTests
    {
        /// <summary>
        /// The emitter description must expose its documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var description = new ParticleEmitterDescription();

            // Assert
            Assert.IsNull(description.Name, "The name must default to null");
            Assert.AreEqual(Vector3.Zero, description.Position, "The position must default to zero");
            Assert.AreEqual(Vector3.Up, description.Velocity, "The velocity must default to up");
            Assert.AreEqual(1f, description.Scale, "The scale must default to one");
            Assert.AreEqual(1f, description.EmissionRate, "The emission rate must default to one");
            Assert.AreEqual(0f, description.Duration, "The duration must default to zero");
            Assert.IsFalse(description.InfiniteDuration, "The duration must not be infinite by default");
            Assert.AreEqual(100f, description.MaximumDistance, "The maximum distance must default to one hundred");
            Assert.AreEqual(0f, description.Distance, "The distance must default to zero");
        }

        /// <summary>
        /// Every emitter field must round trip its value
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var position = new Vector3(1f, 2f, 3f);
            var velocity = new Vector3(4f, 5f, 6f);

            // Act
            var description = new ParticleEmitterDescription
            {
                Name = "smoke",
                Position = position,
                Velocity = velocity,
                Scale = 2.5f,
                EmissionRate = 3.5f,
                Duration = 4.5f,
                InfiniteDuration = true,
                MaximumDistance = 50f,
                Distance = 10f,
            };

            // Assert
            Assert.AreEqual("smoke", description.Name, "The name must round trip");
            Assert.AreEqual(position, description.Position, "The position must round trip");
            Assert.AreEqual(velocity, description.Velocity, "The velocity must round trip");
            Assert.AreEqual(2.5f, description.Scale, "The scale must round trip");
            Assert.AreEqual(3.5f, description.EmissionRate, "The emission rate must round trip");
            Assert.AreEqual(4.5f, description.Duration, "The duration must round trip");
            Assert.IsTrue(description.InfiniteDuration, "The infinite duration flag must round trip");
            Assert.AreEqual(50f, description.MaximumDistance, "The maximum distance must round trip");
            Assert.AreEqual(10f, description.Distance, "The distance must round trip");
        }
    }

    /// <summary>
    /// Tests for the particle manager description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ParticleManagerDescriptionTests
    {
        /// <summary>
        /// The default factory must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Default_ShouldExposeDefaults()
        {
            // Act
            var description = ParticleManagerDescription.Default();

            // Assert
            Assert.IsNotNull(description, "The default factory must create a description");
            Assert.AreEqual(BlendModes.OpaqueAlpha, description.BlendMode, "The blend mode must be opaque alpha");
            Assert.IsFalse(description.DeferredEnabled, "Deferred rendering must be disabled");
            Assert.IsTrue(description.StartsVisible, "The manager must start visible");
            Assert.IsTrue(description.StartsActive, "The manager must start active");
        }

        /// <summary>
        /// Every default call must create a fresh description
        /// </summary>
        [TestMethod()]
        public void Default_ShouldCreateFreshInstance()
        {
            // Act
            var first = ParticleManagerDescription.Default();
            var second = ParticleManagerDescription.Default();

            // Assert
            Assert.AreNotSame(first, second, "Each call must create a fresh description");
        }
    }
}