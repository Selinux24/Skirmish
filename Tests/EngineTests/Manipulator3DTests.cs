using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests
{
    using Engine;
    using Engine.Mathematics;

    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class Manipulator3DTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        private static Mock<IGameTime> MockTime(float seconds)
        {
            var time = new Mock<IGameTime>();
            time.SetupAllProperties();
            time.Setup(x => x.ElapsedSeconds).Returns(seconds);
            return time;
        }

        private sealed class DummyState : IGameState
        {
        }

        [TestMethod]
        public void Constructor_WithParent_SetsParentAndComposesGlobalTransform()
        {
            var parent = new Manipulator3D();
            parent.SetPosition(new Vector3(10, 0, 0));

            var child = new Manipulator3D(parent);

            Assert.AreEqual(parent, child.Parent);

            child.SetPosition(new Vector3(1, 0, 0));
            // Global = local * parent = Translation(1) * Translation(10) = Translation(11)
            Assert.AreEqual(Matrix4x4.Translation(new Vector3(11, 0, 0)), child.GlobalTransform);
        }

        [TestMethod]
        public void GlobalTransform_WithRotatedParent_ComposesLocalTimesParent()
        {
            var parent = new Manipulator3D();
            parent.SetRotation(MathUtils.PiOver2, 0, 0);
            var parentRot = Matrix4x4.RotationQuaternion(Quaternion.RotationYawPitchRoll(MathUtils.PiOver2, 0, 0));

            var child = new Manipulator3D(parent);
            child.SetPosition(new Vector3(1, 0, 0));

            var expected = Matrix4x4.Translation(new Vector3(1, 0, 0)) * parentRot;
            Assert.AreEqual(expected, child.GlobalTransform);
        }

        [TestMethod]
        public void GlobalTransform_ThreeLevelChain_ComposesAll()
        {
            var root = new Manipulator3D();
            root.SetPosition(new Vector3(5, 0, 0));
            var mid = new Manipulator3D(root);
            mid.SetRotation(MathUtils.PiOver2, 0, 0);
            var leaf = new Manipulator3D(mid);
            leaf.SetPosition(new Vector3(1, 0, 0));

            var expected = Matrix4x4.Translation(new Vector3(1, 0, 0))
                * Matrix4x4.RotationQuaternion(Quaternion.RotationYawPitchRoll(MathUtils.PiOver2, 0, 0))
                * Matrix4x4.Translation(new Vector3(5, 0, 0));
            Assert.AreEqual(expected, leaf.GlobalTransform);
        }

        [TestMethod]
        public void RotateTo_WithParent_AimsWorldTargetThroughParentChain()
        {
            var parent = new Manipulator3D();
            parent.SetRotation(MathUtils.PiOver2, 0, 0);
            var child = new Manipulator3D(parent);

            var target = new Vector3(0, 0, 10);
            child.RotateTo(target, Axis.None);

            var worldDir = Vector3.Normalize(target - child.GlobalTransform.TranslationVector);
            Assert.IsTrue(Vector3.NearEqual(child.GlobalTransform.Forward, worldDir), "World forward should point to the target");
        }

        [TestMethod]
        public void LookAt_WithParent_AimsWorldTarget()
        {
            var parent = new Manipulator3D();
            parent.SetRotation(MathUtils.PiOver2, 0, 0);
            var child = new Manipulator3D(parent);

            var target = new Vector3(0, 0, 10);
            child.LookAt(target);

            var worldDir = Vector3.Normalize(target - child.GlobalTransform.TranslationVector);
            Assert.IsTrue(Vector3.NearEqual(child.GlobalTransform.Forward, worldDir), "World forward should point to the target");
        }

        [TestMethod]
        public void Move_WithParent_MovesInLocalSpace()
        {
            var parent = new Manipulator3D();
            parent.SetRotation(MathUtils.PiOver2, 0, 0);
            var child = new Manipulator3D(parent);

            float timeSeconds = 1f / 60f;
            child.Move(MockTime(timeSeconds).Object, Vector3.ForwardLH, 1f);

            var expectedLocal = Vector3.Normalize(Vector3.ForwardLH) * 1f * timeSeconds;
            Assert.AreEqual(expectedLocal, child.Position);
            Assert.AreEqual(Matrix4x4.Translation(expectedLocal) * Matrix4x4.RotationQuaternion(Quaternion.RotationYawPitchRoll(MathUtils.PiOver2, 0, 0)), child.GlobalTransform);
        }

        [TestMethod]
        public void Velocity_TracksPositionDelta()
        {
            var man = new Manipulator3D();
            Assert.AreEqual(Vector3.Zero, man.Velocity);

            man.SetPosition(new Vector3(10, 0, 0));
            Assert.AreEqual(new Vector3(10, 0, 0), man.Velocity);

            man.SetPosition(Vector3.Zero);
            Assert.AreEqual(new Vector3(-10, 0, 0), man.Velocity);
        }

        [TestMethod]
        public void UpdateLifecycle_FiresUpdatedOnlyOnRealTransformUpdates()
        {
            var man = new Manipulator3D();
            int count = 0;
            man.Updated += (s, e) => count++;

            man.SetPosition(Vector3.One);
            Assert.AreEqual(1, count);

            man.Update(MockTime(1f / 60f).Object);
            Assert.AreEqual(1, count);

            man.UpdateInternals(true);
            Assert.AreEqual(2, count);

            man.UpdateInternals(false);
            Assert.AreEqual(2, count);
        }

        [TestMethod]
        public void SettersWithUnchangedValues_DoNotFireUpdate()
        {
            var man = new Manipulator3D();
            int count = 0;
            man.Updated += (s, e) => count++;

            man.SetPosition(Vector3.One);
            Assert.AreEqual(1, count);
            man.SetPosition(Vector3.One);
            Assert.AreEqual(1, count);

            var q = Quaternion.RotationYawPitchRoll(MathUtils.PiOver2, 0, 0);
            man.SetRotation(q);
            Assert.AreEqual(2, count);
            man.SetRotation(q);
            Assert.AreEqual(2, count);

            var s = new Vector3(2f);
            man.SetScaling(s);
            Assert.AreEqual(3, count);
            man.SetScaling(s);
            Assert.AreEqual(3, count);
        }

        [TestMethod]
        public void GetState_SetState_RestoresComponentsAndParent()
        {
            var parentSrc = new Manipulator3D();
            parentSrc.SetPosition(new Vector3(5, 0, 0));
            var src = new Manipulator3D(parentSrc);
            src.SetPosition(Vector3.One);
            src.SetRotation(MathUtils.PiOver2, 0, 0);
            src.SetScaling(2f);

            var state = (Manipulator3DState)src.GetState();
            Assert.IsNotNull(state.Parent);

            var parentDst = new Manipulator3D();
            var dst = new Manipulator3D(parentDst);
            dst.SetState(state);

            Assert.AreEqual(Vector3.One, dst.Position);
            Assert.AreEqual(Quaternion.RotationYawPitchRoll(MathUtils.PiOver2, 0, 0), dst.Rotation);
            Assert.AreEqual(new Vector3(2f), dst.Scaling);
            Assert.AreEqual(parentDst, dst.Parent);
            Assert.AreEqual(new Vector3(5, 0, 0), parentDst.Position);
        }

        [TestMethod]
        public void SetState_WrongType_IsNoOp()
        {
            var man = new Manipulator3D();
            man.SetPosition(new Vector3(3, 0, 0));

            man.SetState(new DummyState());

            Assert.AreEqual(new Vector3(3, 0, 0), man.Position);
        }

        [TestMethod]
        public void SetState_WithParentInStateButNoParentManipulator_ThrowsInvalidOperationException()
        {
            var parentSrc = new Manipulator3D();
            var src = new Manipulator3D(parentSrc);
            var state = src.GetState();

            var dst = new Manipulator3D();
            Assert.ThrowsExactly<InvalidOperationException>(() => dst.SetState(state));
        }

        [TestMethod]
        public void SetState_RefreshesDirectionVectors()
        {
            var man = new Manipulator3D();
            man.SetRotation(MathUtils.PiOver2, 0, 0);
            var forwardBefore = man.Forward;

            var state = new Manipulator3DState
            {
                LocalTransform = Matrix4x4.Identity,
                Rotation = Quaternion.Identity,
                Scaling = Vector3.One,
                Position = Vector3.Zero,
            };
            man.SetState(state);

            Assert.AreEqual(Quaternion.Identity, man.Rotation);
            Assert.IsFalse(Vector3.NearEqual(forwardBefore, man.Forward));
            Assert.AreEqual(Vector3.ForwardLH, man.Forward);
            Assert.AreEqual(Vector3.Up, man.Up);
        }

        [TestMethod]
        public void SetTransform_Matrix_Decomposes()
        {
            var man = new Manipulator3D();
            var pos = new Vector3(1, 2, 3);
            var rot = Quaternion.RotationYawPitchRoll(MathUtils.PiOver2, 0, 0);
            var scaling = new Vector3(2f);
            var matrix = Matrix4x4.Scaling(scaling) * Matrix4x4.RotationQuaternion(rot) * Matrix4x4.Translation(pos);

            man.SetTransform(matrix);

            Assert.AreEqual(pos, man.Position);
            Assert.AreEqual(rot, man.Rotation);
            Assert.AreEqual(scaling, man.Scaling);
            Assert.AreEqual(matrix, man.LocalTransform);
        }

        [TestMethod]
        public void SetTransform_MatrixWithZeroScale_IsNoOp()
        {
            var man = new Manipulator3D();
            man.SetPosition(new Vector3(1, 0, 0));

            man.SetTransform(Matrix4x4.Scaling(Vector3.Zero));

            Assert.AreEqual(new Vector3(1, 0, 0), man.Position);
        }

        [TestMethod]
        public void ToString_ReturnsGlobalTransformDescription()
        {
            var man = new Manipulator3D();
            man.SetPosition(new Vector3(1, 2, 3));

            Assert.AreEqual(man.GlobalTransform.GetDescription(), man.ToString());
        }

        [TestMethod]
        public void RotateTo_WithInterpolation_PartiallyRotatesTowardsTarget()
        {
            var man = new Manipulator3D();
            var target = new Vector3(0, 2, -2);
            var full = Quaternion.LookAtLH(Vector3.Zero, target, Vector3.Up, Axis.None);

            man.RotateTo(target, Axis.None, 0.1f);

            var expected = Quaternion.RotateTowards(Quaternion.Identity, full, 0.1f);
            Assert.IsTrue(Quaternion.NearEqual(man.Rotation, expected));
            Assert.IsFalse(Quaternion.NearEqual(man.Rotation, full));
        }

        [TestMethod]
        public void SetNormal_WithInterpolation_PartiallyRotates()
        {
            var man = new Manipulator3D();
            var normal = Vector3.Normalize(Vector3.One);
            float angle = Vector3.AngleSigned(Vector3.Up, normal);
            var axis = Vector3.Cross(Vector3.Up, normal);
            var full = Quaternion.RotationAxis(axis, angle) * Quaternion.Identity;

            man.SetNormal(normal, 0.5f);

            var expected = Quaternion.Lerp(Quaternion.Identity, full, 0.5f);
            Assert.IsTrue(Quaternion.NearEqual(man.Rotation, expected));
            Assert.IsFalse(Quaternion.NearEqual(man.Rotation, full));
        }
    }
}