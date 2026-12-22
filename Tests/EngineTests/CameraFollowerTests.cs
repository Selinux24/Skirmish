using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class CameraFollowerTests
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

        static IManipulator3D Manipulator(Matrix4x4 transform)
        {
            var mock = new Mock<IManipulator3D>();
            mock.Setup(m => m.LocalTransform).Returns(transform);
            return mock.Object;
        }

        [TestMethod]
        public void Constructor_ManipulatorOnly_DefaultsToUnitVelocity()
        {
            var follower = new CameraFollower(Manipulator(Matrix4x4.Identity));

            Assert.AreEqual(1f, follower.Velocity, Tolerance);
            AssertVec(Vector3.Zero, follower.Position);
            AssertVec(Vector3.Zero, follower.Interest);
        }

        [TestMethod]
        public void Constructor_WithParameters_StoresVelocity()
        {
            var follower = new CameraFollower(
                Manipulator(Matrix4x4.Identity),
                new Vector3(0f, 0f, 5f),
                Vector3.ForwardLH,
                0.25f);

            Assert.AreEqual(0.25f, follower.Velocity, Tolerance);
        }

        [TestMethod]
        public void Update_FullVelocity_JumpsToTransformedOffset()
        {
            var transform = Matrix4x4.Translation(10f, 0f, 0f);
            var follower = new CameraFollower(Manipulator(transform));

            follower.Update(Time(1f));

            AssertVec(new Vector3(10f, 0f, 0f), follower.Position);
            AssertVec(follower.Position - Vector3.TransformNormal(Vector3.ForwardLH, transform), follower.Interest);
        }

        [TestMethod]
        public void Update_ZeroVelocity_KeepsCurrentPosition()
        {
            var follower = new CameraFollower(Manipulator(Matrix4x4.Translation(10f, 0f, 0f)), Vector3.Zero, Vector3.ForwardLH, 0f);

            follower.Update(Time(1f));

            AssertVec(Vector3.Zero, follower.Position);
            AssertVec(-Vector3.TransformNormal(Vector3.ForwardLH, Matrix4x4.Identity), follower.Interest);
        }

        [TestMethod]
        public void Update_HalfVelocity_InterpolatesHalfWay()
        {
            var follower = new CameraFollower(Manipulator(Matrix4x4.Translation(10f, 0f, 0f)), Vector3.Zero, Vector3.ForwardLH, 0.5f);

            follower.Update(Time(1f));

            AssertVec(new Vector3(5f, 0f, 0f), follower.Position);
        }

        [TestMethod]
        public void Update_PositionOffset_IsTransformedByManipulator()
        {
            var transform = Matrix4x4.Translation(10f, 0f, 0f);
            var follower = new CameraFollower(Manipulator(transform), new Vector3(0f, 0f, 5f), Vector3.ForwardLH, 1f);

            follower.Update(Time(1f));

            AssertVec(new Vector3(10f, 0f, 5f), follower.Position);
        }

        [TestMethod]
        public void Update_CalledTwice_ConvergesTowardsDesiredPosition()
        {
            var follower = new CameraFollower(Manipulator(Matrix4x4.Translation(10f, 0f, 0f)), Vector3.Zero, Vector3.ForwardLH, 0.5f);

            follower.Update(Time(1f));
            follower.Update(Time(1f));

            AssertVec(new Vector3(7.5f, 0f, 0f), follower.Position);
        }

        [TestMethod]
        public void Velocity_IsMutable()
        {
            var follower = new CameraFollower(Manipulator(Matrix4x4.Translation(4f, 0f, 0f)))
            {
                Velocity = 2f
            };

            // 2 * 0.5 seconds reaches the desired position in a single step
            follower.Update(Time(0.5f));

            AssertVec(new Vector3(4f, 0f, 0f), follower.Position);
        }
    }
}