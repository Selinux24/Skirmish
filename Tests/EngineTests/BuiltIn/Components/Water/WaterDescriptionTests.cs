using Engine;
using Engine.BuiltIn.Components.Water;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Water
{
    /// <summary>
    /// Tests for the water description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WaterDescriptionTests
    {
        /// <summary>
        /// The water description must expose its documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var description = new WaterDescription();

            // Assert
            Assert.AreEqual(new Color3(0.1f, 0.19f, 0.22f), description.BaseColor, "The base color must match the documented default");
            Assert.AreEqual(new Color4(0.8f, 0.9f, 0.6f, 0.75f), description.WaterColor, "The water color must match the documented default");
            Assert.AreEqual(0.6f, description.WaveHeight, "The wave height must match the documented default");
            Assert.AreEqual(4f, description.WaveChoppy, "The wave choppy must match the documented default");
            Assert.AreEqual(0.8f, description.WaveSpeed, "The wave speed must match the documented default");
            Assert.AreEqual(0.16f, description.WaveFrequency, "The wave frequency must match the documented default");
            Assert.AreEqual(100f, description.PlaneSize, "The plane size must match the documented default");
            Assert.AreEqual(0f, description.PlaneHeight, "The plane height must match the documented default");
            Assert.IsFalse(description.UnderwaterEnabled, "The underwater effects must default to disabled");
            Assert.AreEqual(8u, description.HeightmapIterations, "The heightmap iterations must match the documented default");
            Assert.AreEqual(4u, description.GeometryIterations, "The geometry iterations must match the documented default");
            Assert.AreEqual(6u, description.ColorIterations, "The color iterations must match the documented default");
            Assert.IsFalse(description.DeferredEnabled, "Deferred rendering must be disabled");
            Assert.AreEqual(CullingVolumeTypes.None, description.CullingVolumeType, "No culling volume must be used");
            Assert.IsTrue(description.StartsVisible, "The water must start visible");
            Assert.AreEqual(BlendModes.Opaque, description.BlendMode, "The blend mode must default to opaque");
            Assert.IsTrue(description.PostResolve, "The water must be drawn after the scene resolve for refraction");
        }

        /// <summary>
        /// The default factory must copy the plane values and keep the calm wave defaults
        /// </summary>
        [TestMethod()]
        public void CreateDefault_ShouldCarryPlaneValues()
        {
            // Act
            var description = WaterDescription.CreateDefault(50f, 5f);

            // Assert
            Assert.AreEqual(50f, description.PlaneSize, "The plane size must carry through");
            Assert.AreEqual(5f, description.PlaneHeight, "The plane height must carry through");
            Assert.AreEqual(0.6f, description.WaveHeight, "The wave height must keep the default");
            Assert.AreEqual(4f, description.WaveChoppy, "The wave choppy must keep the default");
        }

        /// <summary>
        /// The calm factory must use the documented calm wave values
        /// </summary>
        [TestMethod()]
        public void CreateCalm_ShouldUseCalmWaves()
        {
            // Act
            var description = WaterDescription.CreateCalm(10f, 1f);

            // Assert
            Assert.AreEqual(10f, description.PlaneSize, "The plane size must carry through");
            Assert.AreEqual(1f, description.PlaneHeight, "The plane height must carry through");
            Assert.AreEqual(0.2f, description.WaveHeight, "The calm wave height must be applied");
            Assert.AreEqual(1f, description.WaveChoppy, "The calm wave choppy must be applied");
            Assert.AreEqual(1.5f, description.WaveSpeed, "The calm wave speed must be applied");
            Assert.AreEqual(0.08f, description.WaveFrequency, "The calm wave frequency must be applied");
        }

        /// <summary>
        /// The ocean factory must use the documented ocean wave values
        /// </summary>
        [TestMethod()]
        public void CreateOcean_ShouldUseOceanWaves()
        {
            // Act
            var description = WaterDescription.CreateOcean(10f, 1f);

            // Assert
            Assert.AreEqual(10f, description.PlaneSize, "The plane size must carry through");
            Assert.AreEqual(1f, description.PlaneHeight, "The plane height must carry through");
            Assert.AreEqual(1f, description.WaveHeight, "The ocean wave height must be applied");
            Assert.AreEqual(5f, description.WaveChoppy, "The ocean wave choppy must be applied");
            Assert.AreEqual(2f, description.WaveSpeed, "The ocean wave speed must be applied");
            Assert.AreEqual(0.08f, description.WaveFrequency, "The ocean wave frequency must be applied");
        }

        /// <summary>
        /// Every description field must round trip its value
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var baseColor = new Color3(0.25f, 0.5f, 0.75f);
            var waterColor = new Color4(0.1f, 0.2f, 0.3f, 0.4f);

            // Act
            var description = new WaterDescription
            {
                BaseColor = baseColor,
                WaterColor = waterColor,
                WaveHeight = 1.5f,
                WaveChoppy = 2.5f,
                WaveSpeed = 3.5f,
                WaveFrequency = 0.25f,
                PlaneSize = 200f,
                PlaneHeight = 10f,
                UnderwaterEnabled = true,
                HeightmapIterations = 1,
                GeometryIterations = 2,
                ColorIterations = 3,
            };

            // Assert
            Assert.AreEqual(baseColor, description.BaseColor, "The base color must round trip");
            Assert.AreEqual(waterColor, description.WaterColor, "The water color must round trip");
            Assert.AreEqual(1.5f, description.WaveHeight, "The wave height must round trip");
            Assert.AreEqual(2.5f, description.WaveChoppy, "The wave choppy must round trip");
            Assert.AreEqual(3.5f, description.WaveSpeed, "The wave speed must round trip");
            Assert.AreEqual(0.25f, description.WaveFrequency, "The wave frequency must round trip");
            Assert.AreEqual(200f, description.PlaneSize, "The plane size must round trip");
            Assert.AreEqual(10f, description.PlaneHeight, "The plane height must round trip");
            Assert.IsTrue(description.UnderwaterEnabled, "The underwater flag must round trip");
            Assert.AreEqual(1u, description.HeightmapIterations, "The heightmap iterations must round trip");
            Assert.AreEqual(2u, description.GeometryIterations, "The geometry iterations must round trip");
            Assert.AreEqual(3u, description.ColorIterations, "The color iterations must round trip");
        }
    }

    /// <summary>
    /// Tests for the water state
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WaterStateTests
    {
        /// <summary>
        /// A new water state must expose zeroed defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var state = new WaterState();

            // Assert
            Assert.AreEqual(default, state.BaseColor, "The base color must default to zero");
            Assert.AreEqual(default, state.WaterColor, "The water color must default to zero");
            Assert.AreEqual(0f, state.WaveHeight, "The wave height must default to zero");
            Assert.AreEqual(0f, state.WaveChoppy, "The wave choppy must default to zero");
            Assert.AreEqual(0f, state.WaveSpeed, "The wave speed must default to zero");
            Assert.AreEqual(0f, state.WaveFrequency, "The wave frequency must default to zero");
            Assert.AreEqual(0u, state.Steps, "The shader steps must default to zero");
            Assert.AreEqual(0u, state.GeometryIterations, "The geometry iterations must default to zero");
            Assert.AreEqual(0u, state.ColorIterations, "The color iterations must default to zero");
        }

        /// <summary>
        /// Every state field must round trip its value
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var baseColor = new Color3(0.25f, 0.5f, 0.75f);
            var waterColor = new Color4(0.1f, 0.2f, 0.3f, 0.4f);

            // Act
            var state = new WaterState
            {
                BaseColor = baseColor,
                WaterColor = waterColor,
                WaveHeight = 1.5f,
                WaveChoppy = 2.5f,
                WaveSpeed = 3.5f,
                WaveFrequency = 0.25f,
                Steps = 7,
                GeometryIterations = 4,
                ColorIterations = 6,
            };

            // Assert
            Assert.AreEqual(baseColor, state.BaseColor, "The base color must round trip");
            Assert.AreEqual(waterColor, state.WaterColor, "The water color must round trip");
            Assert.AreEqual(1.5f, state.WaveHeight, "The wave height must round trip");
            Assert.AreEqual(2.5f, state.WaveChoppy, "The wave choppy must round trip");
            Assert.AreEqual(3.5f, state.WaveSpeed, "The wave speed must round trip");
            Assert.AreEqual(0.25f, state.WaveFrequency, "The wave frequency must round trip");
            Assert.AreEqual(7u, state.Steps, "The shader steps must round trip");
            Assert.AreEqual(4u, state.GeometryIterations, "The geometry iterations must round trip");
            Assert.AreEqual(6u, state.ColorIterations, "The color iterations must round trip");
        }
    }
}