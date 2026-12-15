using Engine.BuiltIn.Components.Models;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests
{
    /// <summary>
    /// Tests for the model part transform and pivot mechanism
    /// </summary>
    /// <remarks>
    /// A part pivots around its pose position: the part transform conjugates the
    /// manipulator rotation around the part's initial world transform, keeping the
    /// pose point fixed when the part rotates.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class ModelPartTests
    {
        [TestMethod]
        public void SetWorldTransform_SetsPoseAndWorldTransform()
        {
            var pose = new Vector3(4, 5, 6);
            var part = new ModelPart("Barrel");

            part.SetWorldTransform(Matrix4x4.Translation(pose));

            Assert.AreEqual(Matrix4x4.Translation(pose), part.InitialWorldTransform);
            Assert.AreEqual(Matrix4x4.Translation(pose), part.InitialLocalTransform);
            Assert.AreEqual(Matrix4x4.Translation(pose), part.GetWorldTransform());
            Assert.AreEqual(Matrix4x4.Identity, part.GetLocalTransform());
        }
        [TestMethod]
        public void GetPartTransform_WithWorldPose_PivotsAtPosePoint()
        {
            var pose = new Vector3(1, 2, 3);
            var rotation = Quaternion.RotationAxis(Vector3.Left, MathUtils.PiOver4);
            var part = new ModelPart("Barrel");
            part.SetWorldTransform(Matrix4x4.Translation(pose));
            part.Manipulator.SetRotation(rotation);

            var expected = Matrix4x4.Translation(-pose) * Matrix4x4.RotationQuaternion(rotation) * Matrix4x4.Translation(pose);
            Assert.AreEqual(expected, part.GetPartTransform());
            Assert.IsTrue(Vector3.NearEqual(pose, Vector3.TransformCoordinate(pose, part.GetPartTransform())), "The pose point should stay fixed when the part rotates");
        }
        [TestMethod]
        public void GetPartTransform_WithParent_ComposesParentPartTransform()
        {
            var parentPose = new Vector3(1, 0, 0);
            var childPose = new Vector3(2, 0, 0);
            var parent = new ModelPart("Hull");
            var child = new ModelPart("Barrel");
            child.SetParent(parent);
            parent.SetWorldTransform(Matrix4x4.Translation(parentPose));
            child.SetWorldTransform(Matrix4x4.Translation(childPose));
            parent.Manipulator.SetRotation(Quaternion.RotationAxis(Vector3.Up, MathUtils.PiOver2));
            child.Manipulator.SetRotation(Quaternion.RotationAxis(Vector3.Left, MathUtils.PiOver4));

            var parentPart = Matrix4x4.Translation(-parentPose)
                * Matrix4x4.RotationQuaternion(Quaternion.RotationAxis(Vector3.Up, MathUtils.PiOver2))
                * Matrix4x4.Translation(parentPose);
            var expected = Matrix4x4.Translation(-childPose)
                * Matrix4x4.RotationQuaternion(Quaternion.RotationAxis(Vector3.Left, MathUtils.PiOver4))
                * Matrix4x4.Translation(childPose)
                * parentPart;

            Assert.AreEqual(expected, child.GetPartTransform());
        }
        [TestMethod]
        public void SetParent_LinksPartAndComposesLocalTransform()
        {
            var parent = new ModelPart("Hull");
            var child = new ModelPart("Barrel");

            child.SetParent(parent);

            Assert.AreSame(parent, child.Parent);

            parent.SetWorldTransform(Matrix4x4.Translation(new Vector3(3, 0, 0)));
            child.SetWorldTransform(Matrix4x4.Translation(new Vector3(5, 0, 0)));

            Assert.AreEqual(Matrix4x4.Translation(new Vector3(2, 0, 0)), child.InitialLocalTransform);
        }
    }
}