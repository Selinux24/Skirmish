using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class SteerManipulatorControllerTests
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
            return new SegmentPath([Vector3.Zero, new Vector3(0f, 10f, 0f), new Vector3(0f, 20f, 0f)]);
        }

        static Mock<IManipulator3D> Manipulator(Vector3 position)
        {
            var mock = new Mock<IManipulator3D>();
            mock.Setup(m => m.Position).Returns(position);
            return mock;
        }

        sealed class MoveCapture
        {
            public Vector3 SetPosition { get; set; }
            public Vector3 RotateTarget { get; set; }
        }

        static MoveCapture Capture(Mock<IManipulator3D> manipulator)
        {
            var capture = new MoveCapture();
            manipulator.Setup(m => m.SetPosition(It.IsAny<Vector3>())).Callback<Vector3>(v => capture.SetPosition = v);
            manipulator.Setup(m => m.RotateTo(It.IsAny<Vector3>(), It.IsAny<Vector3>(), It.IsAny<Axis>(), It.IsAny<float>()))
                .Callback<Vector3, Vector3, Axis, float>((t, up, axis, amount) => capture.RotateTarget = t);
            return capture;
        }

        [TestMethod]
        public void Map_RenangesValue()
        {
            Assert.AreEqual(15f, SteerManipulatorController.Map(0.5f, 0f, 1f, 10f, 20f), Tolerance);
            Assert.AreEqual(0f, SteerManipulatorController.Map(0f, 0f, 10f, 0f, 100f), Tolerance);
            Assert.AreEqual(100f, SteerManipulatorController.Map(10f, 0f, 10f, 0f, 100f), Tolerance);
            Assert.AreEqual(5f, SteerManipulatorController.Map(0f, 0f, 10f, 5f, 15f), Tolerance);
            Assert.AreEqual(-5f, SteerManipulatorController.Map(0f, 0f, 10f, -5f, 5f), Tolerance);
        }

        [TestMethod]
        public void Constructor_Defaults_HasNoPath()
        {
            var controller = new SteerManipulatorController();

            Assert.IsFalse(controller.HasPath);
            Assert.AreEqual(10f, controller.ArrivingRadius, Tolerance);
            Assert.AreEqual(0.01f, controller.ArrivingThreshold, Tolerance);
            Assert.AreEqual(1f, controller.MaximumSpeed, Tolerance);
            Assert.AreEqual(1f, controller.MaximumForce, Tolerance);
            Assert.AreEqual(0f, controller.Speed, Tolerance);
        }

        [TestMethod]
        public void UpdateManipulator_NoPath_DoesNothing()
        {
            var controller = new SteerManipulatorController();
            var manipulator = new Mock<IManipulator3D>();

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            Assert.IsFalse(controller.HasPath);
            manipulator.VerifyNoOtherCalls();
        }

        [TestMethod]
        public void UpdateManipulator_FarFromTarget_SteersAtMaximumSpeed()
        {
            var controller = new SteerManipulatorController();
            controller.Follow(CreatePath());
            var manipulator = Manipulator(Vector3.Zero);
            var capture = Capture(manipulator);

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            AssertVec(new Vector3(0f, 1f, 0f), capture.SetPosition);
            AssertVec(new Vector3(0f, 2f, 0f), capture.RotateTarget);
            Assert.AreEqual(1f, controller.Speed, Tolerance);
            Assert.IsTrue(controller.HasPath);
        }

        [TestMethod]
        public void UpdateManipulator_InsideArrivingRadius_ScalesDesiredSpeed()
        {
            var controller = new SteerManipulatorController { ArrivingRadius = 25f };
            controller.Follow(CreatePath());
            var manipulator = Manipulator(Vector3.Zero);
            var capture = Capture(manipulator);

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            // Map(20, 0, 25, 0, 1) == 0.8
            AssertVec(new Vector3(0f, 0.8f, 0f), capture.SetPosition);
            Assert.AreEqual(0.8f, controller.Speed, Tolerance);
        }

        [TestMethod]
        public void UpdateManipulator_LimitsSteeringToMaximumForce()
        {
            var controller = new SteerManipulatorController
            {
                ArrivingRadius = 25f,
                MaximumSpeed = 5f,
                MaximumForce = 0.1f,
            };
            controller.Follow(CreatePath());
            var manipulator = Manipulator(Vector3.Zero);
            var capture = Capture(manipulator);

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            AssertVec(new Vector3(0f, 0.1f, 0f), capture.SetPosition);
            Assert.AreEqual(0.1f, controller.Speed, Tolerance);
        }

        [TestMethod]
        public void UpdateManipulator_UsesElapsedTimeForSpeedBudget()
        {
            var controller = new SteerManipulatorController();
            controller.Follow(CreatePath());
            var manipulator = Manipulator(Vector3.Zero);
            var capture = Capture(manipulator);

            controller.UpdateManipulator(Time(0.5f), manipulator.Object);

            AssertVec(new Vector3(0f, 0.5f, 0f), capture.SetPosition);
        }

        [TestMethod]
        public void UpdateManipulator_ManipulatorAlreadyAtNextPoint_DoesNotMove()
        {
            var controller = new SteerManipulatorController();
            controller.Follow(CreatePath());
            var manipulator = Manipulator(new Vector3(0f, 10f, 0f));
            var capture = Capture(manipulator);

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            AssertVec(Vector3.Zero, capture.SetPosition);
            Assert.AreEqual(0f, controller.Speed, Tolerance);
            Assert.IsTrue(controller.HasPath);
        }

        [TestMethod]
        public void UpdateManipulator_ReachesTarget_ClearsPath()
        {
            var controller = new SteerManipulatorController();
            controller.Follow(CreatePath());
            int endCalls = 0;
            controller.PathEnd += (s, e) => endCalls++;
            var manipulator = Manipulator(new Vector3(0f, 20f, 0f));
            var capture = Capture(manipulator);

            controller.UpdateManipulator(Time(1f), manipulator.Object);

            Assert.AreEqual(1, endCalls);
            Assert.IsFalse(controller.HasPath);
            AssertVec(Vector3.Zero, capture.SetPosition);
        }

        [TestMethod]
        public void GetState_ReturnsCurrentControllerValues()
        {
            var controller = new SteerManipulatorController
            {
                ArrivingRadius = 20f,
                ArrivingThreshold = 0.5f,
                MaximumSpeed = 3f,
                MaximumForce = 4f,
            };
            var path = CreatePath();
            controller.Follow(path);

            var state = (SteerManipulatorControllerState)controller.GetState();

            Assert.AreSame(path, state.Path);
            Assert.AreEqual(20f, state.ArrivingRadius, Tolerance);
            Assert.AreEqual(0.5f, state.ArrivingThreshold, Tolerance);
            Assert.AreEqual(3f, state.MaximumSpeed, Tolerance);
            Assert.AreEqual(4f, state.MaximumForce, Tolerance);
        }

        [TestMethod]
        public void SetState_RestoresControllerValues()
        {
            var controller = new SteerManipulatorController();
            var state = new SteerManipulatorControllerState
            {
                Path = CreatePath(),
                PathTime = 4f,
                Velocity = new Vector3(0f, 2f, 0f),
                MaximumSpeed = 5f,
                MaximumForce = 6f,
                ArrivingRadius = 30f,
                ArrivingThreshold = 0.25f,
            };

            controller.SetState(state);

            Assert.IsTrue(controller.HasPath);
            Assert.AreEqual(30f, controller.ArrivingRadius, Tolerance);
            Assert.AreEqual(0.25f, controller.ArrivingThreshold, Tolerance);
            Assert.AreEqual(5f, controller.MaximumSpeed, Tolerance);
            Assert.AreEqual(6f, controller.MaximumForce, Tolerance);
            Assert.AreEqual(2f, controller.Speed, Tolerance);
            AssertVec(new Vector3(0f, 20f, 0f), controller.Last);
        }

        [TestMethod]
        public void SetState_ForeignState_DoesNothing()
        {
            var controller = new SteerManipulatorController { ArrivingRadius = 99f };

            controller.SetState(new GameEnvironmentState());

            Assert.IsFalse(controller.HasPath);
            Assert.AreEqual(99f, controller.ArrivingRadius, Tolerance);
        }
    }
}