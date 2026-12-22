using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class BasicManipulatorControllerTests
    {
        const float Tolerance = 1e-3f;

        static void AssertVec(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, $"X mismatch: expected {expected.X}, got {actual.X}");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, $"Y mismatch: expected {expected.Y}, got {actual.Y}");
            Assert.AreEqual(expected.Z, actual.Z, Tolerance, $"Z mismatch: expected {expected.Z}, got {actual.Z}");
        }

        static IGameTime Time(float elapsedSeconds)
        {
            var mock = new Mock<IGameTime>();
            mock.Setup(t => t.ElapsedSeconds).Returns(elapsedSeconds);
            return mock.Object;
        }

        static SegmentPath CreatePath()
        {
            return new SegmentPath([Vector3.Zero, new Vector3(0f, 10f, 0f)]);
        }

        static Mock<IManipulator3D> Manipulator(Vector3 position)
        {
            var mock = new Mock<IManipulator3D>();
            mock.Setup(m => m.Position).Returns(position);
            return mock;
        }

        [TestMethod]
        public void Constructor_Defaults_HasNoPath()
        {
            var controller = new BasicManipulatorController();

            Assert.IsFalse(controller.HasPath);
            Assert.AreEqual(1f, controller.MaximumSpeed, Tolerance);
            Assert.AreEqual(1f, controller.MaximumForce, Tolerance);
            Assert.AreEqual(0.01f, controller.ArrivingThreshold, Tolerance);
            Assert.AreEqual(0f, controller.Speed, Tolerance);
        }

        [TestMethod]
        public void Follow_Path_RaisesPathStart()
        {
            var controller = new BasicManipulatorController();
            int calls = 0;
            controller.PathStart += (s, e) => calls++;

            controller.Follow(CreatePath());

            Assert.AreEqual(1, calls);
            Assert.IsTrue(controller.HasPath);
        }

        [TestMethod]
        public void Clear_RaisesPathEndAndDropsPath()
        {
            var controller = new BasicManipulatorController();
            controller.Follow(CreatePath());
            int calls = 0;
            controller.PathEnd += (s, e) => calls++;

            controller.Clear();

            Assert.AreEqual(1, calls);
            Assert.IsFalse(controller.HasPath);
        }

        [TestMethod]
        public void FirstAndLast_ExposePathEndpoints()
        {
            var controller = new BasicManipulatorController();
            controller.Follow(CreatePath());

            AssertVec(Vector3.Zero, controller.First);
            AssertVec(new Vector3(0f, 10f, 0f), controller.Last);
        }

        [TestMethod]
        public void SamplePath_NoPath_ReturnsEmpty()
        {
            var controller = new BasicManipulatorController();

            Assert.IsEmpty(controller.SamplePath(1f));
        }

        [TestMethod]
        public void SamplePath_WithPath_ReturnsPathSamples()
        {
            var controller = new BasicManipulatorController();
            controller.Follow(new SegmentPath([Vector3.Zero, new Vector3(0f, 20f, 0f)]));

            Assert.HasCount(4, controller.SamplePath(5f));
        }

        [TestMethod]
        public void UpdateManipulator_NoPath_DoesNothing()
        {
            var controller = new BasicManipulatorController();
            var manipulator = new Mock<IManipulator3D>();

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            Assert.IsFalse(controller.HasPath);
            manipulator.VerifyNoOtherCalls();
        }

        [TestMethod]
        public void UpdateManipulator_MovesManipulatorAlongPath()
        {
            var controller = new BasicManipulatorController { MaximumSpeed = 2f };
            controller.Follow(CreatePath());
            var manipulator = Manipulator(Vector3.Zero);
            Vector3 setPosition = Vector3.Zero;
            Vector3 lookAt = Vector3.Zero;
            manipulator.Setup(m => m.SetPosition(It.IsAny<Vector3>())).Callback<Vector3>(v => setPosition = v);
            manipulator.Setup(m => m.LookAt(It.IsAny<Vector3>())).Callback<Vector3>(v => lookAt = v);

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            // pathTime = 2 * 1 second, position at time 2 over a 10 unit segment
            AssertVec(new Vector3(0f, 2f, 0f), setPosition);
            AssertVec(new Vector3(0f, 4f, 0f), lookAt);
            Assert.AreEqual(2f, controller.Speed, Tolerance);
            Assert.IsTrue(controller.HasPath);
        }

        [TestMethod]
        public void UpdateManipulator_ScalesMovementByElapsedTime()
        {
            var controller = new BasicManipulatorController { MaximumSpeed = 2f };
            controller.Follow(CreatePath());
            var manipulator = Manipulator(Vector3.Zero);
            Vector3 setPosition = Vector3.Zero;
            manipulator.Setup(m => m.SetPosition(It.IsAny<Vector3>())).Callback<Vector3>(v => setPosition = v);

            controller.UpdateManipulator(Time(0.5f), manipulator.Object);

            AssertVec(new Vector3(0f, 1f, 0f), setPosition);
        }

        [TestMethod]
        public void UpdateManipulator_AccumulatesPathTimeAcrossCalls()
        {
            var controller = new BasicManipulatorController { MaximumSpeed = 2f };
            controller.Follow(CreatePath());
            var manipulator = Manipulator(Vector3.Zero);
            Vector3 lastSetPosition = Vector3.Zero;
            manipulator.Setup(m => m.SetPosition(It.IsAny<Vector3>())).Callback<Vector3>(v => lastSetPosition = v);

            controller.UpdateManipulator(Time(1f), manipulator.Object);
            controller.UpdateManipulator(Time(1f), manipulator.Object);

            AssertVec(new Vector3(0f, 4f, 0f), lastSetPosition);
        }

        [TestMethod]
        public void UpdateManipulator_ReachesTarget_ClearsPath()
        {
            var controller = new BasicManipulatorController();
            controller.Follow(CreatePath());
            int endCalls = 0;
            controller.PathEnd += (s, e) => endCalls++;
            var manipulator = Manipulator(new Vector3(0f, 10f, 0f));

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            Assert.AreEqual(1, endCalls);
            Assert.IsFalse(controller.HasPath);
            manipulator.Verify(m => m.SetPosition(It.IsAny<Vector3>()), Times.Never());
        }

        [TestMethod]
        public void UpdateManipulator_ArrivingThresholdIsHonored()
        {
            var controller = new BasicManipulatorController { ArrivingThreshold = 5f };
            controller.Follow(CreatePath());
            var manipulator = Manipulator(new Vector3(0f, 6f, 0f));

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            Assert.IsFalse(controller.HasPath);
        }

        [TestMethod]
        public void GetState_ReturnsCurrentControllerValues()
        {
            var controller = new BasicManipulatorController
            {
                MaximumSpeed = 3f,
                MaximumForce = 4f,
                ArrivingThreshold = 0.5f,
            };
            var path = CreatePath();
            controller.Follow(path);

            var state = (BasicManipulatorControllerState)controller.GetState();

            Assert.AreSame(path, state.Path);
            Assert.AreEqual(0f, state.PathTime, Tolerance);
            AssertVec(Vector3.Zero, state.Velocity);
            Assert.AreEqual(3f, state.MaximumSpeed, Tolerance);
            Assert.AreEqual(4f, state.MaximumForce, Tolerance);
            Assert.AreEqual(0.5f, state.ArrivingThreshold, Tolerance);
        }

        [TestMethod]
        public void SetState_RestoresControllerValues()
        {
            var controller = new BasicManipulatorController();
            var state = new BasicManipulatorControllerState
            {
                Path = CreatePath(),
                PathTime = 4f,
                Velocity = new Vector3(0f, 2f, 0f),
                MaximumSpeed = 5f,
                MaximumForce = 6f,
                ArrivingThreshold = 0.25f,
            };

            controller.SetState(state);

            Assert.IsTrue(controller.HasPath);
            Assert.AreEqual(5f, controller.MaximumSpeed, Tolerance);
            Assert.AreEqual(6f, controller.MaximumForce, Tolerance);
            Assert.AreEqual(0.25f, controller.ArrivingThreshold, Tolerance);
            Assert.AreEqual(2f, controller.Speed, Tolerance);
            AssertVec(new Vector3(0f, 10f, 0f), controller.Last);
        }

        [TestMethod]
        public void SetState_ForeignState_DoesNothing()
        {
            var controller = new BasicManipulatorController { MaximumSpeed = 9f };

            controller.SetState(new GameEnvironmentState());

            Assert.IsFalse(controller.HasPath);
            Assert.AreEqual(9f, controller.MaximumSpeed, Tolerance);
        }
    }
}