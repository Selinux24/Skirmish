using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace EngineTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneLightsTests
    {
        const float Tolerance = 1e-3f;

        public TestContext TestContext { get; set; }

        static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance);
            Assert.AreEqual(expected.Y, actual.Y, Tolerance);
            Assert.AreEqual(expected.Z, actual.Z, Tolerance);
        }

        static SceneLightDirectional CreateDirectional(string name, bool castShadow, bool enabled, Vector3 direction, float brightness)
            => new(name, castShadow, Color3.White, Color3.Black, enabled, direction, brightness);

        static SceneLightPoint CreatePoint(string name, bool castShadow, bool enabled, Vector3 position, float radius)
            => new(name, castShadow, Color3.White, Color3.Black, enabled, SceneLightPointDescription.Create(position, radius, 1f));

        static SceneLightSpot CreateSpot(string name, bool castShadow, bool enabled, Vector3 position, float radius)
            => new(name, castShadow, Color3.White, Color3.Black, enabled, SceneLightSpotDescription.Create(position, Vector3.ForwardLH, 45f, radius, 1f));

        static ICullingVolume CreateVolume(ContainmentType containment)
        {
            var volume = new Mock<ICullingVolume>();
            volume.Setup(v => v.Contains(It.IsAny<BoundingSphere>())).Returns(containment);
            return volume.Object;
        }

        sealed class DummyState : IGameState
        {
        }

        #region Create default

        [TestMethod]
        public void CreateDefault_AddsHemisphericAndThreeDirectionalLights()
        {
            var scene = new Scene(null!);
            var lights = SceneLights.CreateDefault(scene);

            Assert.IsNotNull(lights.HemisphericLigth);
            Assert.AreEqual("Default", lights.HemisphericLigth.Name);
            Assert.AreEqual(3, lights.DirectionalLightCount);
            Assert.AreEqual(0, lights.PointLightCount);
            Assert.AreEqual(0, lights.SpotLightCount);
            Assert.AreEqual(3, lights.Count());
            Assert.AreEqual("Key light", lights.KeyLight.Name);
            Assert.AreEqual("Fill light", lights.FillLight.Name);
            Assert.AreEqual("Back light", lights.BackLight.Name);
        }

        [TestMethod]
        public void SceneConstructor_CreatesDefaultLights()
        {
            var scene = new Scene(null!);

            Assert.IsNotNull(scene.Lights);
            Assert.AreEqual("Default", scene.Lights.HemisphericLigth?.Name);
            Assert.AreEqual(3, scene.Lights.DirectionalLightCount);
        }

        #endregion

        #region Add

        [TestMethod]
        public void Add_DirectionalLight_IncreasesDirectionalCount()
        {
            var lights = new SceneLights(null!);
            var key = CreateDirectional("key", false, true, Vector3.Right, 1f);

            lights.Add(key);

            Assert.AreEqual(1, lights.DirectionalLightCount);
            Assert.AreSame(key, lights.KeyLight);
        }

        [TestMethod]
        public void Add_PointLight_IncreasesPointCount()
        {
            var lights = new SceneLights(null!);
            var point = CreatePoint("point", false, true, Vector3.Zero, 5f);

            lights.Add(point);

            Assert.AreEqual(1, lights.PointLightCount);
            Assert.AreEqual(0, lights.DirectionalLightCount);
        }

        [TestMethod]
        public void Add_SpotLight_IncreasesSpotCount()
        {
            var lights = new SceneLights(null!);
            var spot = CreateSpot("spot", false, true, Vector3.Zero, 5f);

            lights.Add(spot);

            Assert.AreEqual(1, lights.SpotLightCount);
            Assert.AreEqual(0, lights.DirectionalLightCount);
        }

        [TestMethod]
        public void Add_ISceneLight_HemisphericLight_SetsAmbient()
        {
            var lights = new SceneLights(null!);
            var hemi = new SceneLightHemispheric("hemi");

            lights.Add(hemi);

            Assert.AreSame(hemi, lights.HemisphericLigth);
            Assert.AreEqual(0, lights.Count());
        }

        [TestMethod]
        public void Add_ISceneLight_DispatchesByType()
        {
            var lights = new SceneLights(null!);
            ISceneLight[] mixed =
            [
                CreateDirectional("dir", false, true, Vector3.Right, 1f),
                CreatePoint("point", false, true, Vector3.Zero, 5f),
                CreateSpot("spot", false, true, Vector3.Zero, 5f),
                new SceneLightHemispheric("hemi"),
            ];

            foreach (var light in mixed)
            {
                lights.Add(light);
            }

            Assert.AreEqual(1, lights.DirectionalLightCount);
            Assert.AreEqual(1, lights.PointLightCount);
            Assert.AreEqual(1, lights.SpotLightCount);
            Assert.AreEqual("hemi", lights.HemisphericLigth.Name);
            Assert.AreEqual(3, lights.Count());
        }

        [TestMethod]
        public void AddRange_MixedTypes_AddsAll()
        {
            var lights = new SceneLights(null!);

            lights.AddRange(
            [
                CreateDirectional("dir1", false, true, Vector3.Right, 1f),
                CreateDirectional("dir2", false, true, Vector3.Left, 1f),
                CreatePoint("point", false, true, Vector3.Zero, 5f),
            ]);

            Assert.AreEqual(2, lights.DirectionalLightCount);
            Assert.AreEqual(1, lights.PointLightCount);
            Assert.AreEqual(3, lights.Count());
        }

        [TestMethod]
        public void AddRange_Null_DoesNothing()
        {
            var lights = new SceneLights(null!);

            lights.AddRange(null);

            Assert.AreEqual(0, lights.Count());
            Assert.IsNull(lights.HemisphericLigth);
        }

        [TestMethod]
        public void AddRange_Empty_DoesNothing()
        {
            var lights = new SceneLights(null!);

            lights.AddRange([]);

            Assert.AreEqual(0, lights.Count());
            Assert.IsNull(lights.HemisphericLigth);
        }

        #endregion

        #region Remove and clear

        [TestMethod]
        public void Remove_DirectionalLight_DecreasesCount()
        {
            var lights = new SceneLights(null!);
            var key = CreateDirectional("key", false, true, Vector3.Right, 1f);
            lights.Add(key);

            lights.Remove(key);

            Assert.AreEqual(0, lights.DirectionalLightCount);
        }

        [TestMethod]
        public void Remove_PointLight_DecreasesCount()
        {
            var lights = new SceneLights(null!);
            var point = CreatePoint("point", false, true, Vector3.Zero, 5f);
            lights.Add(point);

            lights.Remove(point);

            Assert.AreEqual(0, lights.PointLightCount);
        }

        [TestMethod]
        public void Remove_SpotLight_DecreasesCount()
        {
            var lights = new SceneLights(null!);
            var spot = CreateSpot("spot", false, true, Vector3.Zero, 5f);
            lights.Add(spot);

            lights.Remove(spot);

            Assert.AreEqual(0, lights.SpotLightCount);
        }

        [TestMethod]
        public void Remove_HemisphericLight_ClearsAmbient()
        {
            var lights = new SceneLights(null!);
            var hemi = new SceneLightHemispheric("hemi");
            lights.Add(hemi);

            lights.Remove(hemi);

            Assert.IsNull(lights.HemisphericLigth);
        }

        [TestMethod]
        public void Remove_HemisphericLight_NotCurrent_DoesNotClearAmbient()
        {
            var lights = new SceneLights(null!);
            var hemi = new SceneLightHemispheric("hemi");
            var other = new SceneLightHemispheric("other");
            lights.Add(hemi);

            lights.Remove(other);

            Assert.AreSame(hemi, lights.HemisphericLigth);
        }

        [TestMethod]
        public void Clear_RemovesAllLights()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateDirectional("dir", false, true, Vector3.Right, 1f));
            lights.Add(CreatePoint("point", false, true, Vector3.Zero, 5f));
            lights.Add(CreateSpot("spot", false, true, Vector3.Zero, 5f));
            lights.Add(new SceneLightHemispheric("hemi"));

            lights.Clear();

            Assert.AreEqual(0, lights.Count());
            Assert.IsNull(lights.HemisphericLigth);
        }

        [TestMethod]
        public void SetAmbient_SetsHemisphericLight()
        {
            var lights = new SceneLights(null!);
            var hemi = new SceneLightHemispheric("hemi");

            lights.SetAmbient(hemi);

            Assert.AreSame(hemi, lights.HemisphericLigth);
        }

        #endregion

        #region Lookup

        [TestMethod]
        public void Indexer_HemisphericLight_MatchesCaseInsensitive()
        {
            var lights = new SceneLights(null!);
            var hemi = new SceneLightHemispheric("Hemi");
            lights.Add(hemi);

            Assert.AreSame(hemi, lights["hemi"]);
        }

        [TestMethod]
        public void Indexer_DirectionalLight_Found()
        {
            var lights = new SceneLights(null!);
            var key = CreateDirectional("key", false, true, Vector3.Right, 1f);
            lights.Add(key);

            Assert.AreSame(key, lights["key"]);
        }

        [TestMethod]
        public void Indexer_PointLight_Found()
        {
            var lights = new SceneLights(null!);
            var point = CreatePoint("point", false, true, Vector3.Zero, 5f);
            lights.Add(point);

            Assert.AreSame(point, lights["point"]);
        }

        [TestMethod]
        public void Indexer_SpotLight_Found()
        {
            var lights = new SceneLights(null!);
            var spot = CreateSpot("spot", false, true, Vector3.Zero, 5f);
            lights.Add(spot);

            Assert.AreSame(spot, lights["spot"]);
        }

        [TestMethod]
        public void Indexer_UnknownName_ReturnsNull()
        {
            var lights = new SceneLights(null!);

            Assert.IsNull(lights["missing"]);
        }

        [TestMethod]
        public void KeyFillBackLights_NullWhenCollectionEmpty()
        {
            var lights = new SceneLights(null!);

            Assert.IsNull(lights.KeyLight);
            Assert.IsNull(lights.FillLight);
            Assert.IsNull(lights.BackLight);
        }

        [TestMethod]
        public void FillAndBackLights_NullWhenFewerDirectionalLights()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateDirectional("key", false, true, Vector3.Right, 1f));

            Assert.IsNotNull(lights.KeyLight);
            Assert.IsNull(lights.FillLight);
            Assert.IsNull(lights.BackLight);

            lights.Add(CreateDirectional("fill", false, true, Vector3.Right, 1f));

            Assert.IsNotNull(lights.FillLight);
            Assert.IsNull(lights.BackLight);

            lights.Add(CreateDirectional("back", false, true, Vector3.Right, 1f));

            Assert.IsNotNull(lights.BackLight);
        }

        [TestMethod]
        public void GetCollections_ReturnDetachedCopies()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateDirectional("dir", false, true, Vector3.Right, 1f));
            lights.Add(CreatePoint("point", false, true, Vector3.Zero, 5f));
            lights.Add(CreateSpot("spot", false, true, Vector3.Zero, 5f));

            var directional = lights.GetDirectionalLights();
            var point = lights.GetPointLights();
            var spot = lights.GetSpotLights();

            directional[0] = null;
            point[0] = null;
            spot[0] = null;

            Assert.AreEqual(1, lights.DirectionalLightCount);
            Assert.AreEqual(1, lights.PointLightCount);
            Assert.AreEqual(1, lights.SpotLightCount);
        }

        #endregion

        #region Cull

        [TestMethod]
        public void Cull_DirectionalLights_FilterDisabled()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateDirectional("on", false, true, Vector3.Right, 1f));
            lights.Add(CreateDirectional("off", false, false, Vector3.Right, 1f));

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 1000f);

            var visible = lights.GetVisibleDirectionalLights();

            Assert.HasCount(1, visible);
            Assert.AreEqual("on", visible[0].Name);
        }

        [TestMethod]
        public void Cull_PointLight_InsideVolumeAndRange_IsVisible()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreatePoint("point", false, true, Vector3.Zero, 10f));

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 100f);

            var visible = lights.GetVisiblePointLights();

            Assert.HasCount(1, visible);
            Assert.AreEqual("point", visible[0].Name);
        }

        [TestMethod]
        public void Cull_PointLight_DisjointVolume_Excluded()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreatePoint("point", false, true, Vector3.Zero, 10f));

            lights.Cull(CreateVolume(ContainmentType.Disjoint), Vector3.Zero, 100f);

            Assert.IsEmpty(lights.GetVisiblePointLights());
        }

        [TestMethod]
        public void Cull_PointLight_TooFar_ExcludedThenIncluded()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreatePoint("point", false, true, new Vector3(0f, 0f, 100f), 5f));

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 50f);

            Assert.IsEmpty(lights.GetVisiblePointLights());

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 200f);

            Assert.HasCount(1, lights.GetVisiblePointLights());
        }

        [TestMethod]
        public void Cull_PointLight_Disabled_Excluded()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreatePoint("point", false, false, Vector3.Zero, 10f));

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 100f);

            Assert.IsEmpty(lights.GetVisiblePointLights());
        }

        [TestMethod]
        public void Cull_SpotLights_InsideAndOutOfRange()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateSpot("near", false, true, Vector3.Zero, 10f));
            lights.Add(CreateSpot("far", false, true, new Vector3(0f, 0f, 100f), 5f));
            lights.Add(CreateSpot("off", false, false, Vector3.Zero, 10f));

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 50f);

            var visible = lights.GetVisibleSpotLights();

            Assert.HasCount(1, visible);
            Assert.AreEqual("near", visible[0].Name);
        }

        [TestMethod]
        public void Cull_SortsPointLightsByRadiusOverDistanceSquaredDescending()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreatePoint("far", false, true, new Vector3(0f, 0f, 10f), 5f));
            lights.Add(CreatePoint("near", false, true, new Vector3(0f, 0f, 3f), 5f));

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 1000f);

            var visible = lights.GetVisiblePointLights();

            Assert.HasCount(2, visible);
            Assert.AreEqual("near", visible[0].Name);
            Assert.AreEqual("far", visible[1].Name);
        }

        [TestMethod]
        public void Cull_SortsZeroDistanceLightsByRadius()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreatePoint("small", false, true, Vector3.Zero, 2f));
            lights.Add(CreatePoint("large", false, true, Vector3.Zero, 10f));

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 1000f);

            var visible = lights.GetVisiblePointLights();

            Assert.HasCount(2, visible);
            Assert.AreEqual("large", visible[0].Name);
            Assert.AreEqual("small", visible[1].Name);
        }

        #endregion

        #region Visible lights

        [TestMethod]
        public void GetVisibleHemisphericLight_Enabled_ReturnsLight()
        {
            var lights = new SceneLights(null!);
            var hemi = new SceneLightHemispheric("hemi");
            lights.Add(hemi);

            Assert.AreSame(hemi, lights.GetVisibleHemisphericLight());
        }

        [TestMethod]
        public void GetVisibleHemisphericLight_Disabled_ReturnsNull()
        {
            var lights = new SceneLights(null!);
            var hemi = new SceneLightHemispheric("hemi", Color3.Black, Color3.Black, false);
            lights.Add(hemi);

            Assert.IsNull(lights.GetVisibleHemisphericLight());
        }

        [TestMethod]
        public void GetVisibleLights_AfterCull_ReturnsVisibleCollections()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateDirectional("dir", false, true, Vector3.Right, 1f));
            lights.Add(CreatePoint("point", false, true, Vector3.Zero, 10f));
            lights.Add(CreateSpot("spot", false, true, Vector3.Zero, 10f));

            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 100f);

            Assert.HasCount(1, lights.GetVisibleDirectionalLights());
            Assert.HasCount(1, lights.GetVisiblePointLights());
            Assert.HasCount(1, lights.GetVisibleSpotLights());
        }

        #endregion

        #region Shadow casting

        [TestMethod]
        public void GetDirectionalShadowCastingLights_FiltersByCastShadow()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateDirectional("shadow", true, true, Vector3.Right, 1f));
            lights.Add(CreateDirectional("plain", false, true, Vector3.Right, 1f));
            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 1000f);

            var result = lights.GetDirectionalShadowCastingLights(new GameEnvironment());

            Assert.HasCount(1, result);
            Assert.AreEqual("shadow", result[0].Name);
        }

        [TestMethod]
        public void GetPointShadowCastingLights_FiltersAndOrdersByDistance()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreatePoint("origin", true, true, Vector3.Zero, 10f));
            lights.Add(CreatePoint("near", true, true, new Vector3(0f, 0f, 2f), 10f));
            lights.Add(CreatePoint("plain", false, true, new Vector3(0f, 0f, 4f), 10f));
            lights.Add(CreatePoint("far", true, true, new Vector3(0f, 0f, 300f), 10f));
            lights.Add(CreatePoint("threshold", true, true, new Vector3(0f, 0f, 40f), 5f));
            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 1000f);

            var result = lights.GetPointShadowCastingLights(new GameEnvironment(), Vector3.Zero);

            Assert.HasCount(2, result);
            Assert.AreEqual("origin", result[0].Name);
            Assert.AreEqual("near", result[1].Name);
        }

        [TestMethod]
        public void GetSpotShadowCastingLights_FiltersAndOrdersByDistance()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateSpot("origin", true, true, Vector3.Zero, 10f));
            lights.Add(CreateSpot("near", true, true, new Vector3(0f, 0f, 2f), 10f));
            lights.Add(CreateSpot("plain", false, true, new Vector3(0f, 0f, 4f), 10f));
            lights.Cull(CreateVolume(ContainmentType.Intersects), Vector3.Zero, 1000f);

            var result = lights.GetSpotShadowCastingLights(new GameEnvironment(), Vector3.Zero);

            Assert.HasCount(2, result);
            Assert.AreEqual("origin", result[0].Name);
            Assert.AreEqual("near", result[1].Name);
        }

        #endregion

        #region Update

        [TestMethod]
        public void Update_NotUpdated_ReturnsEarly()
        {
            var scene = new Scene(null!);
            var lights = new SceneLights(scene);
            var key = CreateDirectional("key", false, true, new Vector3(1f, 0f, 0f), 2f);
            lights.Add(key);

            lights.Update();

            Assert.AreEqual(2f, key.Brightness, Tolerance);
            AssertVector(new Vector3(1f, 0f, 0f), key.Direction);
            Assert.AreEqual(Color3.White.Red, lights.SunColor.Red, Tolerance);
        }

        [TestMethod]
        public void Update_Elevation2_UpdatesDirectionsAndBrightness()
        {
            var scene = new Scene(null!);
            var timeOfDay = scene.GameEnvironment.TimeOfDay;
            timeOfDay.Elevation = 2f;

            var lights = new SceneLights(scene);
            var key = CreateDirectional("key", false, true, Vector3.Right, 2f);
            var fill = CreateDirectional("fill", false, true, Vector3.Right, 1f);
            var back = CreateDirectional("back", false, true, Vector3.Right, 1f);
            lights.AddRange([key, fill, back]);
            lights.EnableFog(1f, 10f, new Color4(1f, 1f, 1f, 1f));

            lights.Update();

            float b = MathF.Max(0f, -MathF.Cos(2f) + 0.15f) * 1.5f;

            Assert.AreEqual(2f * b, key.Brightness, Tolerance);
            Assert.AreEqual(b, fill.Brightness, Tolerance);
            Assert.AreEqual(b, back.Brightness, Tolerance);

            Vector3 keyDir = timeOfDay.LightDirection;
            Vector3 backDir = -Vector3.Reflect(keyDir, Vector3.Up);
            float tan = MathF.Tan(2f);
            Vector3 fillDir = tan >= 0f ? Vector3.Cross(keyDir, backDir) : Vector3.Cross(backDir, keyDir);

            AssertVector(keyDir, key.Direction);
            AssertVector(backDir, back.Direction);
            AssertVector(fillDir, fill.Direction);

            Assert.AreEqual(b, lights.FogColor.Red, Tolerance);
            Assert.AreEqual(b, lights.FogColor.Alpha, Tolerance);
        }

        [TestMethod]
        public void Update_SunColorPalette_UpdatesSunColorAndSpecular()
        {
            var scene = new Scene(null!);
            var timeOfDay = scene.GameEnvironment.TimeOfDay;
            timeOfDay.Elevation = 2f;

            var lights = new SceneLights(scene);
            var key = CreateDirectional("key", false, true, Vector3.Right, 1f);
            lights.Add(key);

            lights.Update();

            float b = MathF.Max(0f, -MathF.Cos(2f) + 0.15f) * 1.5f;
            float amount = 1f / 1.02f;
            Color3 expectedSun = Color3.Lerp(Color3.Black, Color.Orange, amount);

            Assert.AreEqual(expectedSun.Red, lights.SunColor.Red, Tolerance);
            Assert.AreEqual(expectedSun.Green, lights.SunColor.Green, Tolerance);
            Assert.AreEqual(expectedSun.Blue, lights.SunColor.Blue, Tolerance);
            Assert.AreEqual(expectedSun.Red * b, key.SpecularColor.Red, Tolerance);
            Assert.AreEqual(expectedSun.Green * b, key.SpecularColor.Green, Tolerance);
            Assert.AreEqual(expectedSun.Blue * b, key.SpecularColor.Blue, Tolerance);
        }

        [TestMethod]
        public void Update_SunColorPaletteDisabled_LeavesSunColor()
        {
            var scene = new Scene(null!);
            var timeOfDay = scene.GameEnvironment.TimeOfDay;
            timeOfDay.Elevation = 2f;

            var lights = new SceneLights(scene);
            var key = CreateDirectional("key", false, true, Vector3.Right, 1f);
            lights.UseSunColorPalette = false;
            lights.Add(key);

            lights.Update();

            Assert.AreEqual(Color3.White.Red, lights.SunColor.Red, Tolerance);
            Assert.AreEqual(Color3.Black.Red, key.SpecularColor.Red, Tolerance);
            Assert.AreEqual(1f * MathF.Max(0f, -MathF.Cos(2f) + 0.15f) * 1.5f, key.Brightness, Tolerance);
        }

        [TestMethod]
        public void Update_WithoutDirectionalLights_UpdatesFogOnly()
        {
            var scene = new Scene(null!);
            var timeOfDay = scene.GameEnvironment.TimeOfDay;
            timeOfDay.Elevation = 2f;

            var lights = new SceneLights(scene);
            lights.EnableFog(1f, 10f, new Color4(1f, 1f, 1f, 1f));

            lights.Update();

            float b = MathF.Max(0f, -MathF.Cos(2f) + 0.15f) * 1.5f;

            Assert.AreEqual(b, lights.FogColor.Red, Tolerance);
            Assert.IsNull(lights.KeyLight);
        }

        #endregion

        #region Sun color palette

        [TestMethod]
        public void Update_SunColor_SinglePaletteEntry_ReturnsFirstColor()
        {
            var scene = new Scene(null!);
            var timeOfDay = scene.GameEnvironment.TimeOfDay;
            timeOfDay.Elevation = 2f;

            var lights = new SceneLights(scene)
            {
                SunColorPalette = [new Tuple<float, Color3>(1f, Color.Red)]
            };

            lights.Update();

            Assert.AreEqual(1f, lights.SunColor.Red, Tolerance);
            Assert.AreEqual(0f, lights.SunColor.Green, Tolerance);
            Assert.AreEqual(0f, lights.SunColor.Blue, Tolerance);
        }

        [TestMethod]
        public void Update_SunColor_PaletteExhausted_ReturnsWhite()
        {
            var scene = new Scene(null!);
            var timeOfDay = scene.GameEnvironment.TimeOfDay;
            timeOfDay.Elevation = 2f;

            var lights = new SceneLights(scene)
            {
                SunColorPalette = [new Tuple<float, Color3>(-5f, Color.Red)]
            };

            lights.Update();

            Assert.AreEqual(Color3.White.Red, lights.SunColor.Red, Tolerance);
            Assert.AreEqual(Color3.White.Green, lights.SunColor.Green, Tolerance);
            Assert.AreEqual(Color3.White.Blue, lights.SunColor.Blue, Tolerance);
        }

        [TestMethod]
        public void Update_SunColor_LerpAtZeroAmount_ReturnsPreviousColor()
        {
            var scene = new Scene(null!);
            var timeOfDay = scene.GameEnvironment.TimeOfDay;
            timeOfDay.Elevation = 2f;

            var lights = new SceneLights(scene)
            {
                SunColorPalette =
                [
                    new Tuple<float, Color3>(0f, Color.Black),
                    new Tuple<float, Color3>(1f, Color.White),
                ]
            };

            lights.Update();

            Assert.AreEqual(Color3.Black.Red, lights.SunColor.Red, Tolerance);
            Assert.AreEqual(Color3.Black.Green, lights.SunColor.Green, Tolerance);
            Assert.AreEqual(Color3.Black.Blue, lights.SunColor.Blue, Tolerance);
        }

        #endregion

        #region Fog

        [TestMethod]
        public void EnableFog_SetsStartRangeAndColor()
        {
            var lights = new SceneLights(null!);

            lights.EnableFog(5f, 15f, new Color4(0.25f, 0.5f, 0.75f, 1f));

            Assert.AreEqual(5f, lights.FogStart, Tolerance);
            Assert.AreEqual(10f, lights.FogRange, Tolerance);
            Assert.AreEqual(0.25f, lights.BaseFogColor.Red, Tolerance);
            Assert.AreEqual(0.75f, lights.BaseFogColor.Blue, Tolerance);
            Assert.AreEqual(0.25f, lights.FogColor.Red, Tolerance);
            Assert.AreEqual(1f, lights.FogColor.Alpha, Tolerance);
        }

        [TestMethod]
        public void DisableFog_ResetsFog()
        {
            var lights = new SceneLights(null!);
            lights.EnableFog(5f, 15f, new Color4(0.25f, 0.5f, 0.75f, 1f));

            lights.DisableFog();

            Assert.AreEqual(0f, lights.FogStart, Tolerance);
            Assert.AreEqual(0f, lights.FogRange, Tolerance);
            Assert.AreEqual(Color4.Black.Red, lights.BaseFogColor.Red, Tolerance);
            Assert.AreEqual(Color4.Black.Alpha, lights.FogColor.Alpha, Tolerance);
        }

        #endregion

        #region State

        [TestMethod]
        public void GetState_ReturnsSceneLightsState()
        {
            var lights = new SceneLights(null!);
            lights.Add(CreateDirectional("dir", false, true, Vector3.Right, 1f));
            lights.Add(CreatePoint("point", false, true, Vector3.Zero, 5f));
            lights.Add(CreateSpot("spot", false, true, Vector3.Zero, 5f));
            lights.Add(new SceneLightHemispheric("hemi"));

            var state = lights.GetState() as SceneLightsState;

            Assert.IsNotNull(state);
            Assert.HasCount(1, state.DirectionalLights);
            Assert.HasCount(1, state.PointLights);
            Assert.HasCount(1, state.SpotLights);
            Assert.IsNotNull(state.HemisphericLigth);
        }

        [TestMethod]
        public void GetState_HemisphericNull_ThrowsNullReferenceException()
        {
            var lights = new SceneLights(null!);

            Assert.Throws<NullReferenceException>(() => lights.GetState());
        }

        [TestMethod]
        public void SetState_AppliesLightStates()
        {
            var lights = new SceneLights(null!);
            var key = CreateDirectional("key", false, true, Vector3.Right, 1f);
            var point = CreatePoint("point", false, true, Vector3.Zero, 5f);
            var spot = CreateSpot("spot", false, true, Vector3.Zero, 5f);
            var hemi = new SceneLightHemispheric("hemi");
            lights.Add(key);
            lights.Add(point);
            lights.Add(spot);
            lights.Add(hemi);

            var state = (SceneLightsState)lights.GetState();
            var dirState = (SceneLightDirectionalState)state.DirectionalLights.First();
            dirState.Enabled = false;
            dirState.Name = "renamed";
            var pointState = (SceneLightPointState)state.PointLights.First();
            pointState.Enabled = false;
            var spotState = (SceneLightSpotState)state.SpotLights.First();
            spotState.Name = "spot-renamed";
            var hemiState = (SceneLightHemisphericState)state.HemisphericLigth;
            hemiState.Enabled = false;

            lights.SetState(state);

            Assert.IsFalse(key.Enabled);
            Assert.AreEqual("renamed", key.Name);
            Assert.IsFalse(point.Enabled);
            Assert.AreEqual("spot-renamed", spot.Name);
            Assert.IsFalse(hemi.Enabled);
        }

        [TestMethod]
        public void SetState_WrongStateType_DoesNothing()
        {
            var lights = new SceneLights(null!);
            var key = CreateDirectional("key", false, true, Vector3.Right, 1f);
            lights.Add(key);
            lights.Add(new SceneLightHemispheric("hemi"));

            lights.SetState(new DummyState());

            Assert.IsTrue(key.Enabled);
        }

        #endregion
    }
}