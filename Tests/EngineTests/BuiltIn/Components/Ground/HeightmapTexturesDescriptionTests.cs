using Engine.BuiltIn.Components.Ground;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Ground
{
    /// <summary>
    /// Tests for the heightmap textures description
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class HeightmapTexturesDescriptionTests
    {
        /// <summary>
        /// A default description must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Act
            var textures = new HeightmapTexturesDescription();

            // Assert
            Assert.AreEqual("Resources", textures.ContentPath, "The content path must default to Resources");
            Assert.IsNull(textures.NormalMaps, "Normal maps must default to null");
            Assert.IsFalse(textures.UseAlphaMapping, "Alpha mapping must be disabled by default");
            Assert.IsNull(textures.AlphaMap, "The alpha map must default to null");
            Assert.IsNull(textures.ColorTextures, "Color textures must default to null");
            Assert.IsFalse(textures.UseSlopes, "Slope texturing must be disabled by default");
            Assert.AreEqual(Vector2.Zero, textures.SlopeRanges, "Slope ranges must default to zero");
            Assert.IsNull(textures.TexturesHR, "High resolution textures must default to null");
            Assert.IsNull(textures.TexturesLR, "Low resolution textures must default to null");
            Assert.AreEqual(0f, textures.Proportion, 1e-4f, "The proportion must default to zero");
            Assert.AreEqual(1f, textures.Scale, 1e-4f, "The scale must default to one");
            Assert.AreEqual(Vector2.Zero, textures.Displacement, "The displacement must default to zero");
            Assert.AreEqual(10f, textures.Resolution, 1e-4f, "The resolution must default to ten");
        }

        /// <summary>
        /// Every property must be settable
        /// </summary>
        [TestMethod()]
        public void Properties_SetAndGet_ShouldRoundTrip()
        {
            // Arrange
            var textures = new HeightmapTexturesDescription
            {
                // Act
                ContentPath = "Terrain",
                NormalMaps = ["normal.png"],
                UseAlphaMapping = true,
                AlphaMap = "alpha.png",
                ColorTextures = ["red.png", "green.png"],
                UseSlopes = true,
                SlopeRanges = new Vector2(0.25f, 0.75f),
                TexturesHR = ["hr.png"],
                TexturesLR = ["lr.png"],
                Proportion = 0.5f,
                Scale = 4f,
                Displacement = new Vector2(1f, 2f),
                Resolution = 20f
            };

            // Assert
            Assert.AreEqual("Terrain", textures.ContentPath, "The content path must round trip");
            Assert.AreSequenceEqual(["normal.png"], textures.NormalMaps, "The normal maps must round trip");
            Assert.IsTrue(textures.UseAlphaMapping, "Alpha mapping must be enabled");
            Assert.AreEqual("alpha.png", textures.AlphaMap, "The alpha map must round trip");
            Assert.AreSequenceEqual(["red.png", "green.png"], textures.ColorTextures, "The color textures must round trip");
            Assert.IsTrue(textures.UseSlopes, "Slope texturing must be enabled");
            Assert.AreEqual(new Vector2(0.25f, 0.75f), textures.SlopeRanges, "The slope ranges must round trip");
            Assert.AreSequenceEqual(["hr.png"], textures.TexturesHR, "The high resolution textures must round trip");
            Assert.AreSequenceEqual(["lr.png"], textures.TexturesLR, "The low resolution textures must round trip");
            Assert.AreEqual(0.5f, textures.Proportion, 1e-4f, "The proportion must round trip");
            Assert.AreEqual(4f, textures.Scale, 1e-4f, "The scale must round trip");
            Assert.AreEqual(new Vector2(1f, 2f), textures.Displacement, "The displacement must round trip");
            Assert.AreEqual(20f, textures.Resolution, 1e-4f, "The resolution must round trip");
        }
    }
}