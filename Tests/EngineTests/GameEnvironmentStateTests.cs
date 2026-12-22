using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class GameEnvironmentStateTests
    {
        const float Tolerance = 1e-3f;

        [TestMethod]
        public void NewState_HasDefaultValues()
        {
            var state = new GameEnvironmentState();

            Assert.AreEqual(new Color4(), state.Background);
            Assert.AreEqual(Vector3.Zero, state.Gravity);
            Assert.AreEqual(0f, state.LodDistanceHigh, Tolerance);
            Assert.AreEqual(0f, state.LodDistanceMedium, Tolerance);
            Assert.AreEqual(0f, state.LodDistanceLow, Tolerance);
            Assert.AreEqual(0f, state.LodDistanceMinimum, Tolerance);
            Assert.AreEqual(0f, state.ShadowRadiusDistanceThreshold, Tolerance);
            Assert.AreEqual(0f, state.ShadowDistanceHigh, Tolerance);
            Assert.AreEqual(0f, state.ShadowDistanceMedium, Tolerance);
            Assert.AreEqual(0f, state.ShadowDistanceLow, Tolerance);
            Assert.IsNull(state.TimeOfDay);
        }

        [TestMethod]
        public void SetProperties_AreReadable()
        {
            var timeOfDay = new TimeOfDay();
            var state = new GameEnvironmentState
            {
                Background = new Color4(0.1f, 0.2f, 0.3f, 1f),
                Gravity = new Vector3(0f, -9.8f, 0f),
                LodDistanceHigh = 10f,
                LodDistanceMedium = 100f,
                LodDistanceLow = 500f,
                LodDistanceMinimum = 1000f,
                ShadowRadiusDistanceThreshold = 0.5f,
                ShadowDistanceHigh = 1f,
                ShadowDistanceMedium = 2f,
                ShadowDistanceLow = 3f,
                TimeOfDay = timeOfDay,
            };

            Assert.AreEqual(100f, state.LodDistanceMedium, Tolerance);
            Assert.AreEqual(500f, state.LodDistanceLow, Tolerance);
            Assert.AreEqual(1000f, state.LodDistanceMinimum, Tolerance);
            Assert.AreEqual(0.5f, state.ShadowRadiusDistanceThreshold, Tolerance);
            Assert.AreEqual(3f, state.ShadowDistanceLow, Tolerance);
            Assert.AreSame(timeOfDay, state.TimeOfDay);
            Assert.AreEqual(-9.8f, state.Gravity.Y, Tolerance);
        }

        [TestMethod]
        public void Properties_AreMutableAfterCreation()
        {
            var state = new GameEnvironmentState
            {
                LodDistanceMedium = 42f,
                Background = new Color4(1f, 1f, 1f, 1f)
            };

            Assert.AreEqual(42f, state.LodDistanceMedium, Tolerance);
            Assert.AreEqual(new Color4(1f, 1f, 1f, 1f), state.Background);
        }

        [TestMethod]
        public void State_ImplementsGameState()
        {
            var state = new GameEnvironmentState();

            Assert.IsInstanceOfType<IGameState>(state);
        }

        [TestMethod]
        public void GameEnvironmentState_FeedsGameEnvironment()
        {
            var environment = new GameEnvironment();
            environment.SetState(new GameEnvironmentState
            {
                LodDistanceMedium = 64f,
                ShadowRadiusDistanceThreshold = 0.75f,
                Gravity = new Vector3(0f, -1f, 0f),
            });

            Assert.AreEqual(64f, environment.LODDistanceMedium, Tolerance);
            Assert.AreEqual(0.75f, environment.ShadowRadiusDistanceThreshold, Tolerance);
            Assert.AreEqual(-1f, environment.Gravity.Y, Tolerance);
        }

        [TestMethod]
        public void GameEnvironment_GetState_RoundTripsValues()
        {
            var environment = new GameEnvironment();
            environment.SetState(new GameEnvironmentState
            {
                LodDistanceHigh = 8f,
                LodDistanceMedium = 64f,
                LodDistanceLow = 256f,
                LodDistanceMinimum = 512f,
                ShadowDistanceHigh = 1f,
                ShadowDistanceMedium = 2f,
                ShadowDistanceLow = 3f,
                ShadowRadiusDistanceThreshold = 0.4f,
            });

            var state = (GameEnvironmentState)environment.GetState();

            Assert.AreEqual(8f, state.LodDistanceHigh, Tolerance);
            Assert.AreEqual(256f, state.LodDistanceLow, Tolerance);
            Assert.AreEqual(512f, state.LodDistanceMinimum, Tolerance);
            Assert.AreEqual(2f, state.ShadowDistanceMedium, Tolerance);
            Assert.AreEqual(0.4f, state.ShadowRadiusDistanceThreshold, Tolerance);
        }
    }
}