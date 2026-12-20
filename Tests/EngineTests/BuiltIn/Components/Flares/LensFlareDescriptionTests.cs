using Engine;
using Engine.BuiltIn.Components.Flares;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Flares
{
    /// <summary>
    /// Tests for the lens flare description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class LensFlareDescriptionTests
    {
        /// <summary>
        /// The lens flare description must expose its documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var description = new LensFlareDescription();

            // Assert
            Assert.IsNull(description.ContentPath, "The content path must default to null");
            Assert.IsNull(description.GlowTexture, "The glow texture must default to null");
            Assert.IsNull(description.Flares, "The flare collection must default to null");
            Assert.IsFalse(description.DeferredEnabled, "Deferred rendering must be disabled");
            Assert.IsFalse(description.DepthEnabled, "Depth testing must be disabled");
            Assert.AreEqual(BlendModes.Alpha | BlendModes.Additive, description.BlendMode, "The blend mode must be additive alpha");
            Assert.IsTrue(description.StartsVisible, "The flare must start visible");
        }

        /// <summary>
        /// Every description field must round trip its value
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var flares = new LensFlareArtifact[] { new(1f, 2f, new Color3(0.5f, 0.5f, 0.5f), "glow") };

            // Act
            var description = new LensFlareDescription
            {
                ContentPath = "content/flares",
                GlowTexture = "glow.png",
                Flares = flares,
            };

            // Assert
            Assert.AreEqual("content/flares", description.ContentPath, "The content path must round trip");
            Assert.AreEqual("glow.png", description.GlowTexture, "The glow texture must round trip");
            Assert.AreSame(flares, description.Flares, "The flare collection must round trip");
        }
    }

    /// <summary>
    /// Tests for the lens flare artifact
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class LensFlareArtifactTests
    {
        /// <summary>
        /// The artifact constructor must carry every value through
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldCarryValues()
        {
            // Arrange
            var color = new Color3(0.25f, 0.5f, 0.75f);

            // Act
            var artifact = new LensFlareArtifact(3f, 2f, color, "flare.png");

            // Assert
            Assert.AreEqual(3f, artifact.Distance, "The distance must carry through");
            Assert.AreEqual(2f, artifact.Scale, "The scale must carry through");
            Assert.AreEqual(color, artifact.Color, "The color must carry through");
            Assert.AreEqual("flare.png", artifact.Texture, "The texture must carry through");
        }

        /// <summary>
        /// Every artifact field must round trip its value
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Act
            var artifact = new LensFlareArtifact(0f, 0f, default, null)
            {
                Distance = 4f,
                Scale = 5f,
                Color = new Color3(0.1f, 0.2f, 0.3f),
                Texture = "other.png",
            };

            // Assert
            Assert.AreEqual(4f, artifact.Distance, "The distance must round trip");
            Assert.AreEqual(5f, artifact.Scale, "The scale must round trip");
            Assert.AreEqual(new Color3(0.1f, 0.2f, 0.3f), artifact.Color, "The color must round trip");
            Assert.AreEqual("other.png", artifact.Texture, "The texture must round trip");
        }
    }

    /// <summary>
    /// Tests for the runtime flare
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FlareTests
    {
        /// <summary>
        /// A new flare must expose zeroed defaults and no sprite
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var flare = new Flare();

            // Assert
            Assert.IsNull(flare.FlareSprite, "A new flare has no sprite");
            Assert.AreEqual(0f, flare.Distance, "The distance must default to zero");
            Assert.AreEqual(0f, flare.Scale, "The scale must default to zero");
            Assert.AreEqual(default, flare.Color, "The color must default to zero");
        }

        /// <summary>
        /// Every flare field must round trip its value
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Act
            var flare = new Flare
            {
                Distance = 1.5f,
                Scale = 2.5f,
                Color = new Color3(0.1f, 0.2f, 0.3f),
            };

            // Assert
            Assert.AreEqual(1.5f, flare.Distance, "The distance must round trip");
            Assert.AreEqual(2.5f, flare.Scale, "The scale must round trip");
            Assert.AreEqual(new Color3(0.1f, 0.2f, 0.3f), flare.Color, "The color must round trip");
        }

        /// <summary>
        /// Disposing must be safe and repeatable without a sprite
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafeWithoutSprite()
        {
            // Arrange
            var flare = new Flare { Distance = 1f, Scale = 2f };

            // Act
            flare.Dispose();

            // Assert
            Assert.IsNull(flare.FlareSprite, "The sprite must stay null after disposing");

            // Act
            flare.Dispose();

            // Assert
            Assert.IsNull(flare.FlareSprite, "A repeated dispose must be safe");
        }
    }
}