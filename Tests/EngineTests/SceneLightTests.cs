using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SceneLightTests
    {
        // Minimal concrete light used to exercise the abstract base class
        sealed class TestLight : SceneLight
        {
            public TestLight()
            {
            }

            public TestLight(string name, bool castShadow, Color3 diffuse, Color3 specular, bool enabled)
                : base(name, castShadow, diffuse, specular, enabled)
            {
            }

            public override void ClearShadowParameters()
            {
            }

            public override void SetShadowParameters(Camera camera, int assignedShadowMap)
            {
            }

            public override ICullingVolume GetLightVolume()
            {
                return null;
            }

            public override ISceneLight Clone()
            {
                return new TestLight(Name, CastShadow, DiffuseColor, SpecularColor, Enabled);
            }
        }

        static GameEnvironment CreateEnvironment(float lodDistanceMedium = 200f, float shadowThreshold = 0.25f)
        {
            var environment = new GameEnvironment
            {
                LODDistanceMedium = lodDistanceMedium,
                ShadowRadiusDistanceThreshold = shadowThreshold,
            };

            return environment;
        }

        [TestMethod]
        public void Constructor_Defaults_LightsAreDisabled()
        {
            var light = new TestLight();

            Assert.IsNull(light.Name);
            Assert.IsFalse(light.Enabled);
            Assert.IsFalse(light.CastShadow);
            Assert.IsFalse(light.CastShadowsMarked);
            Assert.AreEqual(0, light.ShadowMapIndex);
            Assert.AreEqual(0u, light.ShadowMapCount);
            Assert.IsNull(light.FromLightVP);
            Assert.AreEqual(Vector3.Zero, light.Position);
            Assert.IsNull(light.State);
            Assert.AreEqual(Matrix4x4.Identity, light.ParentTransform);
        }

        [TestMethod]
        public void Constructor_WithParameters_AssignsEveryValue()
        {
            var light = new TestLight("sun", true, new Color3(1f, 1f, 1f), new Color3(0.5f, 0.5f, 0.5f), true);

            Assert.AreEqual("sun", light.Name);
            Assert.IsTrue(light.CastShadow);
            Assert.IsTrue(light.Enabled);
            Assert.AreEqual(new Color3(1f, 1f, 1f), light.DiffuseColor);
            Assert.AreEqual(new Color3(0.5f, 0.5f, 0.5f), light.SpecularColor);
        }

        [TestMethod]
        public void Properties_AreMutable()
        {
            var light = new TestLight
            {
                Name = "lamp",
                Enabled = true,
                CastShadow = true,
                CastShadowsMarked = true,
                ShadowMapIndex = 3,
                ShadowMapCount = 4,
                FromLightVP = [Matrix4x4.Identity],
                Position = new Vector3(1f, 2f, 3f),
                State = "payload",
                ParentTransform = Matrix4x4.Translation(1f, 2f, 3f)
            };

            Assert.AreEqual("lamp", light.Name);
            Assert.IsTrue(light.Enabled);
            Assert.IsTrue(light.CastShadowsMarked);
            Assert.AreEqual(3, light.ShadowMapIndex);
            Assert.AreEqual(4u, light.ShadowMapCount);
            Assert.HasCount(1, light.FromLightVP);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), light.Position);
            Assert.AreEqual("payload", light.State);
            Assert.AreEqual(Matrix4x4.Translation(1f, 2f, 3f), light.ParentTransform);
        }

        [TestMethod]
        public void ToString_WithName_ReportsNameAndEnabledFlag()
        {
            var light = new TestLight("sun", false, new Color3(), new Color3(), true);

            Assert.AreEqual("sun; Enabled: True", light.ToString());
        }

        [TestMethod]
        public void ToString_WithoutName_ReportsRuntimeType()
        {
            var light = new TestLight();

            Assert.AreEqual($"{light.GetType()}; Enabled: False", light.ToString());
        }

        [TestMethod]
        public void EvaluateLight_ShadowCastingDisabled_ReturnsFalse()
        {
            var result = SceneLight.EvaluateLight(CreateEnvironment(), Vector3.Zero, false, new Vector3(0f, 0f, 10f), 100f);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void EvaluateLight_LightBeyondMediumLodDistance_ReturnsFalse()
        {
            var result = SceneLight.EvaluateLight(CreateEnvironment(), Vector3.Zero, true, new Vector3(0f, 0f, 300f), 100f);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void EvaluateLight_LightExactlyAtMediumLodDistance_ReturnsFalse()
        {
            var result = SceneLight.EvaluateLight(CreateEnvironment(), Vector3.Zero, true, new Vector3(0f, 0f, 200f), 100f);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void EvaluateLight_SmallRadiusAgainstDistance_ReturnsFalse()
        {
            var result = SceneLight.EvaluateLight(CreateEnvironment(), Vector3.Zero, true, new Vector3(0f, 0f, 100f), 10f);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void EvaluateLight_RadiusAboveThreshold_ReturnsTrue()
        {
            var result = SceneLight.EvaluateLight(CreateEnvironment(), Vector3.Zero, true, new Vector3(0f, 0f, 100f), 100f);

            Assert.IsTrue(result);
        }

        [TestMethod]
        public void EvaluateLight_LightAtEyePosition_UsesUnitDistance()
        {
            Assert.IsTrue(SceneLight.EvaluateLight(CreateEnvironment(), Vector3.Zero, true, Vector3.Zero, 0.5f));
            Assert.IsFalse(SceneLight.EvaluateLight(CreateEnvironment(), Vector3.Zero, true, Vector3.Zero, 0.1f));
        }

        [TestMethod]
        public void EvaluateLight_CustomEnvironmentDistances_AreHonored()
        {
            var environment = CreateEnvironment(lodDistanceMedium: 20f, shadowThreshold: 0.9f);

            // radius / distance == 0.8, below the 0.9 threshold
            Assert.IsFalse(SceneLight.EvaluateLight(environment, Vector3.Zero, true, new Vector3(0f, 0f, 10f), 8f));
            // radius / distance == 0.95, above the threshold
            Assert.IsTrue(SceneLight.EvaluateLight(environment, Vector3.Zero, true, new Vector3(0f, 0f, 10f), 9.5f));
            // Beyond the custom medium LOD distance
            Assert.IsFalse(SceneLight.EvaluateLight(environment, Vector3.Zero, true, new Vector3(0f, 0f, 25f), 100f));
        }

        [TestMethod]
        public void EvaluateLight_LightBehindEye_IsEvaluatedByDistance()
        {
            Assert.IsTrue(SceneLight.EvaluateLight(CreateEnvironment(), Vector3.Zero, true, new Vector3(0f, 0f, -50f), 50f));
        }
    }
}