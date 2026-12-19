using Engine;
using Engine.BuiltIn.Components.Skies;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests.BuiltIn.Components.Skies
{
    /// <summary>
    /// Tests for the sky scattering component
    /// </summary>
    /// <remarks>
    /// The scattering math, the derived scattering constants and the drawing guards are covered
    /// here. The asset read only builds GPU buffers, which the shared game device provides.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SkyScatteringTests
    {
        const float Tolerance = 1e-4f;

        static Game game;
        Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Sky scattering unit testing game");

            scene = new Scene(game);
        }

        SkyScattering CreateSky(string name = "sky")
        {
            return new SkyScattering(scene, name, name);
        }

        /// <summary>
        /// Applies the default earth description values to a component without reading assets
        /// </summary>
        static void ApplyEarthValues(SkyScattering sky)
        {
            sky.PlanetRadius = SkyScatteringDescription.EarthRadius;
            sky.PlanetAtmosphereRadius = SkyScatteringDescription.EarthAtmosphereRadius;
            sky.RayleighScattering = SkyScatteringDescription.RayleighScatteringConstant;
            sky.RayleighScaleDepth = SkyScatteringDescription.RayleighScaleDepthConstant;
            sky.MieScattering = SkyScatteringDescription.MieScatteringConstant;
            sky.MiePhaseAssymetry = SkyScatteringDescription.MiePhaseAssymetryFactor;
            sky.MieScaleDepth = SkyScatteringDescription.MieScaleDepthConstant;
            sky.WaveLength = SkyScatteringDescription.SunLightWaveLength;
            sky.Brightness = SkyScatteringDescription.EarthSkyBrightness;
            sky.HDRExposure = 2.0f;
            sky.SphereInnerRadius = 1.0f;
            sky.SphereOuterRadius = 1.025f;
        }

        /// <summary>
        /// A new sky scattering must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var sky = CreateSky("sky");

            // Assert
            Assert.AreEqual(0f, sky.PlanetRadius, "The planet radius starts unset");
            Assert.AreEqual(0f, sky.RayleighScattering, "The Rayleigh scattering starts unset");
            Assert.AreEqual(0f, sky.MieScattering, "The Mie scattering starts unset");
            Assert.IsFalse(sky.BuffersReady, "A new sky has no ready buffers");
            Assert.IsFalse(sky.Visible, "A new sky is hidden until read");
            Assert.AreEqual(SkyScatteringResolutions.None, sky.Resolution, "The resolution starts unset");
        }

        /// <summary>
        /// The scattering setters must derive the 4 PI constants and the inverse wave length
        /// </summary>
        [TestMethod()]
        public void Setters_ShouldDeriveScatteringConstants()
        {
            // Arrange
            var sky = CreateSky();

            // Act
            sky.RayleighScattering = 0.0035f;
            sky.MieScattering = 0.0045f;
            sky.WaveLength = new Color3(0.650f, 0.570f, 0.475f);

            // Assert
            Assert.AreEqual(0.0035f * 4.0f * MathUtils.Pi, sky.RayleighScattering4PI, Tolerance, "The Rayleigh 4 PI constant must scale the value");
            Assert.AreEqual(0.0045f * 4.0f * MathUtils.Pi, sky.MieScattering4PI, Tolerance, "The Mie 4 PI constant must scale the value");
            Assert.AreEqual(1.0f / MathF.Pow(0.650f, 4.0f), sky.InvWaveLength4.Red, Tolerance, "The inverse wave length must invert the red power");
            Assert.AreEqual(1.0f / MathF.Pow(0.570f, 4.0f), sky.InvWaveLength4.Green, Tolerance, "The inverse wave length must invert the green power");
            Assert.AreEqual(1.0f / MathF.Pow(0.475f, 4.0f), sky.InvWaveLength4.Blue, Tolerance, "The inverse wave length must invert the blue power");
        }

        /// <summary>
        /// The sphere radii setters must recompute the scattering scale
        /// </summary>
        [TestMethod()]
        public void SphereRadii_ShouldComputeScatteringScale()
        {
            // Arrange
            var sky = CreateSky();

            // Act
            sky.SphereInnerRadius = 1.0f;
            sky.SphereOuterRadius = 1.025f;

            // Assert
            Assert.AreEqual(1.0f, sky.SphereInnerRadius, "The inner radius must be stored");
            Assert.AreEqual(1.025f, sky.SphereOuterRadius, "The outer radius must be stored");
            Assert.AreEqual(40f, sky.ScatteringScale, Tolerance, "The scattering scale must invert the radius difference");
        }

        /// <summary>
        /// Drawing must be skipped while the sky is hidden
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWhenHidden()
        {
            // Arrange
            var sky = CreateSky();
            var context = new DrawContext
            {
                Camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600),
                PassContext = new PassContext(),
                Lights = scene.Lights,
            };

            // Act
            var drawn = sky.Draw(context);

            // Assert
            Assert.IsFalse(drawn, "A hidden sky must not draw");
        }

        /// <summary>
        /// Drawing must be skipped when the context exposes no key light
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWithoutKeyLight()
        {
            // Arrange
            var sky = CreateSky();
            sky.Visible = true;
            var context = new DrawContext
            {
                Camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600),
                PassContext = new PassContext(),
                Lights = new SceneLights(scene),
            };

            // Act
            var drawn = sky.Draw(context);

            // Assert
            Assert.IsFalse(drawn, "A sky without a key light must not draw");
            Assert.IsEmpty(context.Lights.GetDirectionalLights(), "The empty light set must expose no directional lights");
        }

        /// <summary>
        /// Drawing must be skipped until the scattering buffers are ready
        /// </summary>
        [TestMethod()]
        public void Draw_ShouldSkipWithoutBuffers()
        {
            // Arrange
            var sky = CreateSky();
            sky.Visible = true;
            var context = new DrawContext
            {
                Camera = Camera.CreateOrtho(Vector3.Zero, Vector3.UnitZ, 800, 600),
                PassContext = new PassContext(),
                Lights = scene.Lights,
            };

            // Act
            var drawn = sky.Draw(context);

            // Assert
            Assert.IsFalse(drawn, "A sky without ready buffers must not draw");
            Assert.IsFalse(sky.BuffersReady, "The buffers stay unread until the assets are read");
        }

        /// <summary>
        /// The fog color must accumulate the sampled sky toward an opaque color
        /// </summary>
        [TestMethod()]
        public void GetFogColor_ShouldAccumulateSkyColor()
        {
            // Arrange
            var sky = CreateSky();
            ApplyEarthValues(sky);

            // Act
            var fog = sky.GetFogColor(Vector3.ForwardLH);

            // Assert
            Assert.AreEqual(1f, fog.Alpha, Tolerance, "The fog color must be opaque");
            Assert.IsTrue(float.IsFinite(fog.Red) && float.IsFinite(fog.Green) && float.IsFinite(fog.Blue), "The fog color must be finite");
        }

        /// <summary>
        /// Reading the assets must apply the description and prepare the buffers
        /// </summary>
        [TestMethod()]
        public async Task ReadAssets_ShouldApplyDescription()
        {
            // Arrange
            var sky = CreateSky();

            // Act
            await sky.ReadAssets(SkyScatteringDescription.Default());

            // Assert
            Assert.AreEqual(SkyScatteringDescription.EarthRadius, sky.PlanetRadius, Tolerance, "The planet radius must come from the description");
            Assert.AreEqual(SkyScatteringDescription.RayleighScatteringConstant, sky.RayleighScattering, Tolerance, "The Rayleigh scattering must come from the description");
            Assert.AreEqual(SkyScatteringDescription.MieScatteringConstant, sky.MieScattering, Tolerance, "The Mie scattering must come from the description");
            Assert.AreEqual(SkyScatteringResolutions.Low, sky.Resolution, "The resolution must come from the description");
            Assert.AreEqual(40f, sky.ScatteringScale, Tolerance, "The scattering scale must match the earth radii");
            Assert.IsTrue(sky.Visible, "A read sky starts visible");
        }

        /// <summary>
        /// Updating must refresh the base fog color from the key light
        /// </summary>
        [TestMethod()]
        public async Task Update_ShouldSetBaseFogColor()
        {
            // Arrange
            var sky = CreateSky();
            await sky.ReadAssets(SkyScatteringDescription.Default());
            scene.Lights.BaseFogColor = Color4.Transparent;

            // Act
            sky.Update(new UpdateContext { GameTime = game.GameTime });

            // Assert
            Assert.AreEqual(1f, scene.Lights.BaseFogColor.Alpha, Tolerance, "The update must store an opaque base fog color");
        }

        /// <summary>
        /// Disposing must be safe and repeatable
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeSafe()
        {
            // Arrange
            var sky = CreateSky();

            // Act
            sky.Dispose();
            sky.Dispose();

            // Assert
            Assert.IsFalse(sky.BuffersReady, "Disposing must not leave ready buffers");
        }
    }
}