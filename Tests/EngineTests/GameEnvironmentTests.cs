using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class GameEnvironmentTests
    {
        const float Tolerance = 1e-3f;

        static Mock<IGameTime> MockTime(float totalSeconds = 0f)
        {
            var time = new Mock<IGameTime>();
            time.SetupAllProperties();
            time.Setup(x => x.TotalSeconds).Returns(totalSeconds);

            return time;
        }

        static Matrix4x4 Translation(float x)
        {
            return Matrix4x4.Translation(new Vector3(x, 0f, 0f));
        }

        [TestMethod]
        public void NewEnvironment_HasDefaultValues()
        {
            var environment = new GameEnvironment();

            Assert.AreEqual(Color4.Black, environment.Background);
            Assert.AreEqual(new Vector3(0f, -9.8f, 0f), environment.Gravity);
            Assert.AreEqual(100f, environment.LODDistanceHigh, Tolerance);
            Assert.AreEqual(200f, environment.LODDistanceMedium, Tolerance);
            Assert.AreEqual(500f, environment.LODDistanceLow, Tolerance);
            Assert.AreEqual(1000f, environment.LODDistanceMinimum, Tolerance);
            Assert.AreEqual(0.25f, environment.ShadowRadiusDistanceThreshold, Tolerance);
            Assert.AreEqual(2f, environment.ShadowDistanceHigh, Tolerance);
            Assert.AreEqual(10f, environment.ShadowDistanceMedium, Tolerance);
            Assert.AreEqual(50f, environment.ShadowDistanceLow, Tolerance);
            Assert.IsNotNull(environment.TimeOfDay);
            Assert.IsFalse(environment.Modified);
            Assert.IsGreaterThan(0, GameEnvironment.DegreeOfParalelism);
            Assert.AreEqual(1f / 60f, GameEnvironment.FrameTime, Tolerance);
            Assert.AreEqual(500f, GameEnvironment.DoubleClickTime, Tolerance);
        }

        [TestMethod]
        public void Background_AndGravity_AreMutable()
        {
            var environment = new GameEnvironment
            {
                Background = new Color4(0.1f, 0.2f, 0.3f, 1f),
                Gravity = new Vector3(0f, -1f, 0f),
            };

            Assert.AreEqual(new Color4(0.1f, 0.2f, 0.3f, 1f), environment.Background);
            Assert.AreEqual(-1f, environment.Gravity.Y, Tolerance);
            Assert.IsFalse(environment.Modified, "The plain properties do not mark the environment as modified");
        }

        [TestMethod]
        public void LodDistances_ChangeMarksModified()
        {
            var environment = new GameEnvironment
            {
                LODDistanceHigh = 50f,
                LODDistanceMedium = 150f,
                LODDistanceLow = 400f,
                LODDistanceMinimum = 900f
            };

            Assert.IsTrue(environment.Modified);
            Assert.AreEqual(50f, environment.LODDistanceHigh, Tolerance);
            Assert.AreEqual(150f, environment.LODDistanceMedium, Tolerance);
            Assert.AreEqual(400f, environment.LODDistanceLow, Tolerance);
            Assert.AreEqual(900f, environment.LODDistanceMinimum, Tolerance);
        }

        [TestMethod]
        public void LodDistances_SameValueKeepsTheFlagClean()
        {
            var environment = new GameEnvironment();
            environment.Update(MockTime().Object);

            environment.LODDistanceHigh = 100f;
            environment.LODDistanceMedium = 200f;
            environment.LODDistanceLow = 500f;
            environment.LODDistanceMinimum = 1000f;

            Assert.IsFalse(environment.Modified, "Assigning the current value must not mark the environment as modified");
        }

        [TestMethod]
        public void ShadowDistances_ChangeMarksModified()
        {
            var environment = new GameEnvironment
            {
                ShadowDistanceHigh = 4f,
                ShadowDistanceMedium = 20f,
                ShadowDistanceLow = 80f,
                ShadowRadiusDistanceThreshold = 0.5f,
            };

            Assert.IsTrue(environment.Modified);
            Assert.AreEqual(4f, environment.ShadowDistanceHigh, Tolerance);
            Assert.AreEqual(20f, environment.ShadowDistanceMedium, Tolerance);
            Assert.AreEqual(80f, environment.ShadowDistanceLow, Tolerance);
            Assert.AreEqual(0.5f, environment.ShadowRadiusDistanceThreshold, Tolerance);
        }

        [TestMethod]
        public void ShadowDistances_SameValueKeepsTheFlagClean()
        {
            var environment = new GameEnvironment();
            environment.Update(MockTime().Object);

            environment.ShadowDistanceHigh = 2f;
            environment.ShadowDistanceMedium = 10f;
            environment.ShadowDistanceLow = 50f;
            environment.ShadowRadiusDistanceThreshold = 0.25f;

            Assert.IsFalse(environment.Modified);
        }

        [TestMethod]
        public void CascadeShadowMapsDistances_ReturnsTheShadowDistances()
        {
            var environment = new GameEnvironment
            {
                ShadowDistanceHigh = 3f,
                ShadowDistanceMedium = 30f,
                ShadowDistanceLow = 300f,
            };

            float[] distances = environment.CascadeShadowMapsDistances;

            Assert.HasCount(3, distances);
            Assert.AreEqual(3f, distances[0], Tolerance);
            Assert.AreEqual(30f, distances[1], Tolerance);
            Assert.AreEqual(300f, distances[2], Tolerance);
        }

        [TestMethod]
        public void Update_ReturnsTrueOnceAndClearsTheFlag()
        {
            var environment = new GameEnvironment
            {
                LODDistanceHigh = 42f
            };

            Assert.IsTrue(environment.Update(MockTime().Object), "The first update must report the pending change");
            Assert.IsFalse(environment.Modified);
            Assert.IsFalse(environment.Update(MockTime().Object), "A clean environment reports no change");
        }

        [TestMethod]
        public void Update_ForwardsTheGameTimeToTheTimeOfDay()
        {
            var environment = new GameEnvironment();

            environment.Update(MockTime(0.5f).Object);

            Assert.IsNotNull(environment.TimeOfDay);
            Assert.IsFalse(environment.TimeOfDay.Updated, "A non-animated time of day keeps its elevation");
        }

        [TestMethod]
        public void GetLOD_UsesTheLocalTransformTranslation()
        {
            var environment = new GameEnvironment();

            Assert.AreEqual(LevelOfDetail.High, environment.GetLOD(Vector3.Zero, null, Translation(50f)));
            Assert.AreEqual(LevelOfDetail.Medium, environment.GetLOD(Vector3.Zero, null, Translation(150f)));
            Assert.AreEqual(LevelOfDetail.Low, environment.GetLOD(Vector3.Zero, null, Translation(300f)));
            Assert.AreEqual(LevelOfDetail.Minimum, environment.GetLOD(Vector3.Zero, null, Translation(700f)));
            Assert.AreEqual(LevelOfDetail.None, environment.GetLOD(Vector3.Zero, null, Translation(1500f)));
        }

        [TestMethod]
        public void GetLOD_WithBoundingSphere_SubtractsTheRadius()
        {
            var environment = new GameEnvironment();
            var sphere = new BoundingSphere(Vector3.Zero, 60f);

            //150 - 60 = 90, which is below the high distance
            Assert.AreEqual(LevelOfDetail.High, environment.GetLOD(Vector3.Zero, sphere, Translation(1000f)));
        }

        [TestMethod]
        public void GetLOD_WithBoundingSphere_FallsBackToTheNextLevel()
        {
            var environment = new GameEnvironment();
            var sphere = new BoundingSphere(new Vector3(300f, 0f, 0f), 10f);

            //300 - 10 = 290, above the medium distance but below the low one
            Assert.AreEqual(LevelOfDetail.Low, environment.GetLOD(Vector3.Zero, sphere, Matrix4x4.Identity));
        }

        [TestMethod]
        public void GetLODDistances_PacksTheThreeDistances()
        {
            var environment = new GameEnvironment
            {
                LODDistanceHigh = 10f,
                LODDistanceMedium = 20f,
                LODDistanceLow = 30f,
            };

            Assert.AreEqual(new Vector3(10f, 20f, 30f), environment.GetLODDistances());
        }

        [TestMethod]
        public void GetState_CopiesEveryValue()
        {
            var environment = new GameEnvironment
            {
                Background = new Color4(1f, 0f, 0f, 1f),
                Gravity = new Vector3(0f, -2f, 0f),
                LODDistanceHigh = 11f,
                LODDistanceMedium = 22f,
                LODDistanceLow = 33f,
                LODDistanceMinimum = 44f,
                ShadowDistanceHigh = 1f,
                ShadowDistanceMedium = 2f,
                ShadowDistanceLow = 3f,
                ShadowRadiusDistanceThreshold = 0.75f
            };

            var state = (GameEnvironmentState)environment.GetState();

            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), state.Background);
            Assert.AreEqual(-2f, state.Gravity.Y, Tolerance);
            Assert.AreEqual(11f, state.LodDistanceHigh, Tolerance);
            Assert.AreEqual(22f, state.LodDistanceMedium, Tolerance);
            Assert.AreEqual(33f, state.LodDistanceLow, Tolerance);
            Assert.AreEqual(44f, state.LodDistanceMinimum, Tolerance);
            Assert.AreEqual(1f, state.ShadowDistanceHigh, Tolerance);
            Assert.AreEqual(2f, state.ShadowDistanceMedium, Tolerance);
            Assert.AreEqual(3f, state.ShadowDistanceLow, Tolerance);
            Assert.AreEqual(0.75f, state.ShadowRadiusDistanceThreshold, Tolerance);
            Assert.AreSame(environment.TimeOfDay, state.TimeOfDay);
        }

        [TestMethod]
        public void SetState_RestoresEveryValue()
        {
            var environment = new GameEnvironment();

            environment.SetState(new GameEnvironmentState
            {
                Background = new Color4(0f, 1f, 0f, 1f),
                Gravity = new Vector3(0f, -3f, 0f),
                LodDistanceHigh = 5f,
                LodDistanceMedium = 6f,
                LodDistanceLow = 7f,
                LodDistanceMinimum = 8f,
                ShadowDistanceHigh = 1.5f,
                ShadowDistanceMedium = 2.5f,
                ShadowDistanceLow = 3.5f,
                ShadowRadiusDistanceThreshold = 0.125f,
                TimeOfDay = new TimeOfDay(),
            });

            Assert.AreEqual(new Color4(0f, 1f, 0f, 1f), environment.Background);
            Assert.AreEqual(-3f, environment.Gravity.Y, Tolerance);
            Assert.AreEqual(5f, environment.LODDistanceHigh, Tolerance);
            Assert.AreEqual(8f, environment.LODDistanceMinimum, Tolerance);
            Assert.AreEqual(3.5f, environment.ShadowDistanceLow, Tolerance);
            Assert.AreEqual(0.125f, environment.ShadowRadiusDistanceThreshold, Tolerance);
            Assert.IsNotNull(environment.TimeOfDay);
            Assert.IsFalse(environment.Modified, "Restoring a state does not mark the environment as modified");
        }

        [TestMethod]
        public void SetState_ForeignState_IsIgnored()
        {
            var environment = new GameEnvironment();

            environment.SetState(new Mock<IGameState>().Object);

            Assert.AreEqual(Color4.Black, environment.Background);
            Assert.AreEqual(100f, environment.LODDistanceHigh, Tolerance);
        }
    }
}