using Engine;
using Engine.BuiltIn.Components.Cubemap;
using Engine.BuiltIn.Components.Skies;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Skies
{
    /// <summary>
    /// Tests for the sky descriptions
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SkyDescriptionsTests
    {
        /// <summary>
        /// A new skydom must render as an opaque, reversed cube map
        /// </summary>
        [TestMethod()]
        public void SkydomConstructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var description = new SkydomDescription();

            // Assert
            Assert.AreEqual(BlendModes.Opaque, description.BlendMode, "The skydom must be opaque");
            Assert.IsTrue(description.ReverseFaces, "The skydom faces must be reversed");
            Assert.IsFalse(description.DepthEnabled, "The skydom must not write depth");
        }
        /// <summary>
        /// The skydom box builders must keep the cube map settings
        /// </summary>
        [TestMethod()]
        public void SkydomBox_ShouldBuildACubicBox()
        {
            // Arrange && Act
            var description = SkydomDescription.Box("sky.cubemap", 40f);

            // Assert
            Assert.AreEqual("sky.cubemap", description.CubicTexture, "The texture must carry through");
            Assert.AreEqual(CubeMapGeometry.Box, description.Geometry, "The box geometry must be used");
            Assert.AreEqual(40f, description.Radius, "The radius must carry through");
            Assert.IsTrue(description.IsCubic, "The box must be cubic");
            Assert.IsTrue(description.ReverseFaces, "The reversed faces must be kept");
        }
        /// <summary>
        /// The skydom box builder from a cross texture must compute the faces
        /// </summary>
        [TestMethod()]
        public void SkydomBoxWithFaceSize_ShouldComputeTheFaces()
        {
            // Arrange && Act
            var description = SkydomDescription.Box("cross.dds", 64, 40f);

            // Assert
            Assert.HasCount(6, description.Faces, "A cross texture has six faces");
            Assert.AreEqual(128, description.Faces[0].X, "The right face must sit at two face sizes");
            Assert.AreEqual(64, description.Faces[0].Width, "The face must match the face size");
        }
        /// <summary>
        /// The skydom sphere builders must keep the cube map settings
        /// </summary>
        [TestMethod()]
        public void SkydomSphere_ShouldBuildACubicSphere()
        {
            // Arrange && Act
            var description = SkydomDescription.Sphere("sky.dds", 32, 40f);

            // Assert
            Assert.AreEqual(CubeMapGeometry.Sphere, description.Geometry, "The sphere geometry must be used");
            Assert.AreEqual(32, description.Faces[2].Width, "The face must match the face size");
            Assert.IsTrue(description.IsCubic, "The sphere must be cubic");
        }
        /// <summary>
        /// The skydom hemispheric builder must not be cubic
        /// </summary>
        [TestMethod()]
        public void SkydomHemispheric_ShouldBuildAPlainMap()
        {
            // Arrange && Act
            var description = SkydomDescription.Hemispheric(["sky.dds", "clouds.dds"], 40f);

            // Assert
            Assert.AreEqual(CubeMapGeometry.Hemispheric, description.Geometry, "The hemispheric geometry must be used");
            Assert.HasCount(2, description.PlainTextures, "Every texture must be kept");
            Assert.IsFalse(description.IsCubic, "The hemispheric map is not cubic");
        }
        /// <summary>
        /// The single texture sphere builder must keep the cube map settings
        /// </summary>
        [TestMethod()]
        public void SkydomSphereFromTexture_ShouldBuildACubicSphere()
        {
            // Arrange && Act
            var description = SkydomDescription.Sphere("sky.dds", 40f);

            // Assert
            Assert.AreEqual("sky.dds", description.CubicTexture, "The texture must carry through");
            Assert.AreEqual(CubeMapGeometry.Sphere, description.Geometry, "The sphere geometry must be used");
            Assert.AreEqual(40f, description.Radius, "The radius must carry through");
            Assert.IsTrue(description.IsCubic, "The sphere must be cubic");
        }
        /// <summary>
        /// The single texture hemispheric builder must wrap the texture and not be cubic
        /// </summary>
        [TestMethod()]
        public void SkydomHemisphericFromTexture_ShouldBuildAPlainMap()
        {
            // Arrange && Act
            var description = SkydomDescription.Hemispheric("sky.dds", 40f);

            // Assert
            Assert.AreEqual(CubeMapGeometry.Hemispheric, description.Geometry, "The hemispheric geometry must be used");
            Assert.HasCount(1, description.PlainTextures, "The single texture must be wrapped");
            Assert.AreEqual("sky.dds", description.PlainTextures[0], "The texture must carry through");
            Assert.IsFalse(description.IsCubic, "The hemispheric map is not cubic");
        }
        /// <summary>
        /// A new sky plane must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void SkyPlaneConstructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var description = new SkyPlaneDescription();

            // Assert
            Assert.AreEqual("Resources", description.ContentPath, "The content path must default to the resources folder");
            Assert.IsNull(description.Texture1Name, "The first texture must default to null");
            Assert.IsNull(description.Texture2Name, "The second texture must default to null");
            Assert.IsFalse(description.DepthEnabled, "The sky plane must not write depth");
            Assert.AreEqual(BlendModes.Opaque | BlendModes.Additive, description.BlendMode, "The sky plane blends additively over an opaque sky");
            Assert.AreEqual(0.75f, description.MaxBrightness, "The maximum brightness must default to 0.75");
            Assert.AreEqual(0.15f, description.MinBrightness, "The minimum brightness must default to 0.15");
            Assert.AreEqual(Color3.White, description.CloudBaseColor, "The clouds must start white");
            Assert.AreEqual(100u, description.Size, "The cloud quad size must default to 100");
            Assert.AreEqual(2, description.Repeat, "The texture must repeat twice");
            Assert.AreEqual(50f, description.PlaneWidth, "The plane width must default to 50");
            Assert.AreEqual(1f, description.PlaneTop, "The plane top must default to one");
            Assert.AreEqual(-0.5f, description.PlaneBottom, "The plane bottom must default to minus one half");
            Assert.AreEqual(20f, description.FadingDistance, "The fading distance must default to 20");
            Assert.AreEqual(1f, description.Velocity, "The wind velocity must default to one");
            Assert.AreEqual(Vector2.One, description.Direction, "The wind must blow along the diagonal");
            Assert.AreEqual(0.3f, description.PerturbationScale, "The perturbation must default to 0.3");
            Assert.AreEqual(SkyPlaneModes.Static, description.SkyMode, "The sky must start static");
        }
        /// <summary>
        /// A new sky scattering must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void SkyScatteringConstructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var description = new SkyScatteringDescription();

            // Assert
            Assert.AreEqual(SkyScatteringDescription.EarthRadius, description.PlanetRadius, "The planet radius must be the earth one");
            Assert.AreEqual(SkyScatteringDescription.EarthAtmosphereRadius, description.PlanetAtmosphereRadius, "The atmosphere must be two hundred kilometres");
            Assert.AreEqual(SkyScatteringDescription.RayleighScatteringConstant, description.RayleighScattering, "The Rayleigh constant must be used");
            Assert.AreEqual(SkyScatteringDescription.RayleighScaleDepthConstant, description.RayleighScaleDepth, "The Rayleigh scale depth must be used");
            Assert.AreEqual(SkyScatteringDescription.MieScatteringConstant, description.MieScattering, "The Mie constant must be used");
            Assert.AreEqual(SkyScatteringDescription.MiePhaseAssymetryFactor, description.MiePhaseAssymetry, "The Mie phase factor must be used");
            Assert.AreEqual(SkyScatteringDescription.MieScaleDepthConstant, description.MieScaleDepth, "The Mie scale depth must be used");
            Assert.AreEqual(SkyScatteringDescription.SunLightWaveLength.Red, description.WaveLength.Red, "The sun wave length must be used");
            Assert.AreEqual(SkyScatteringDescription.SunLightWaveLength.Blue, description.WaveLength.Blue, "The sun wave length must be used");
            Assert.AreEqual(SkyScatteringDescription.EarthSkyBrightness, description.Brightness, "The sky brightness must be the earth one");
            Assert.AreEqual(2f, description.HDRExposure, "The HDR exposure must default to two");
            Assert.AreEqual(SkyScatteringResolutions.Low, description.Resolution, "The low resolution is the default");
            Assert.IsFalse(description.DepthEnabled, "The sky must not write depth");
            Assert.AreEqual(BlendModes.Opaque, description.BlendMode, "The sky must be opaque");
        }
        /// <summary>
        /// The default factory must default to the low resolution
        /// </summary>
        [TestMethod()]
        public void SkyScatteringDefault_ShouldUseTheLowResolution()
        {
            // Arrange && Act
            var description = SkyScatteringDescription.Default();

            // Assert
            Assert.AreEqual(SkyScatteringResolutions.Low, description.Resolution, "The low resolution must be the default");
            Assert.AreEqual(SkyScatteringDescription.EarthRadius, description.PlanetRadius, "The planet radius must be the earth one");
        }
        /// <summary>
        /// The default factory must honour the requested resolution
        /// </summary>
        [TestMethod()]
        public void SkyScatteringDefaultWithResolution_ShouldUseIt()
        {
            // Arrange && Act
            var description = SkyScatteringDescription.Default(SkyScatteringResolutions.High);

            // Assert
            Assert.AreEqual(SkyScatteringResolutions.High, description.Resolution, "The requested resolution must carry through");
        }
    }
}