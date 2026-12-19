using Engine.Animation;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for the mesh and animation content data holders.
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class MeshContentTests
    {
        #region MeshContent

        [TestMethod()]
        public void MeshContent_Defaults_ShouldBeEmpty()
        {
            var content = new MeshContent();

            Assert.AreEqual(Matrix4x4.Identity, content.Transform, "The initial transform must be the identity");
            Assert.IsEmpty(content.SubMeshes, "No sub mesh must be assigned by default");
            Assert.AreEqual("Empty Mesh;", content.ToString(), "An empty mesh must be reported as such");
        }

        [TestMethod()]
        public void MeshContent_ShouldKeepItsSubMeshNames()
        {
            var content = new MeshContent
            {
                Transform = Matrix4x4.Transformation(Vector3.UnitZ, Quaternion.Identity, Vector3.One * 2f),
                SubMeshes = ["body", "head"],
            };

            Assert.AreEqual("body, head", content.ToString(), "Every sub mesh must be listed");
            Assert.AreEqual(2f, content.Transform.ScaleVector.Z, 0.0001f, "The transform must be kept");
        }

        #endregion

        #region SkinningInfo

        [TestMethod()]
        public void SkinningInfo_ShouldKeepItsSkinningData()
        {
            var info = new SkinningInfo
            {
                BindShapeMatrix = Matrix4x4.Translation(Vector3.UnitY),
                Weights = [new Weight { VertexIndex = 3, Joint = "root", WeightValue = 0.5f }],
                BoneNames = ["root", "arm"],
            };

            Assert.AreEqual(Matrix4x4.Translation(Vector3.UnitY), info.BindShapeMatrix, "The bind shape matrix must be kept");
            Assert.HasCount(1, info.Weights, "The weight list must be kept");
            Assert.AreEqual("root", info.Weights[0].Joint, "The joint name must be kept");
            Assert.AreEqual(0.5f, info.Weights[0].WeightValue, 0.0001f, "The weight value must be kept");
            Assert.HasCount(2, info.BoneNames, "The bone names must be kept");
        }

        #endregion

        #region AnimationContent

        [TestMethod()]
        public void AnimationContent_WithoutKeyframes_ShouldReportNoAnimation()
        {
            Assert.AreEqual("hip - No animation", new AnimationContent { JointName = "hip" }.ToString());
            Assert.AreEqual("hip - No animation", new AnimationContent { JointName = "hip", Keyframes = [] }.ToString());
        }

        [TestMethod()]
        public void AnimationContent_ShouldReportItsKeyframeRange()
        {
            var content = new AnimationContent
            {
                JointName = "hip",
                TransformType = "Translate",
                Keyframes = [new Keyframe(), new Keyframe()],
            };

            var text = content.ToString();

            Assert.StartsWith("hip - Start: ", text, "The first keyframe must start the description");
            Assert.EndsWith("; Translate", text, "The last keyframe and the transform type must close the description");
            Assert.Contains("End: ", text, "The keyframe range must be reported");
        }

        #endregion

        #region SkinningContent

        [TestMethod()]
        public void SkinningContent_ShouldReportItsControllers()
        {
            Assert.AreEqual("SkinningContent. ", new SkinningContent { Controllers = [] }.ToString(), "An empty controller list must be reported");
            Assert.AreEqual("SkinningContent. root, arm", new SkinningContent { Controllers = ["root", "arm"] }.ToString());
            Assert.AreEqual("SkinningContent. Empty;", new SkinningContent { Controllers = null }.ToString(), "A null controller list must be reported as empty");
            Assert.IsEmpty(new SkinningContent().Controllers, "No controller must be assigned by default");
            Assert.IsNull(new SkinningContent().Skeleton, "No skeleton must be assigned by default");
        }

        #endregion

        #region ControllerContent

        [TestMethod()]
        public void ControllerContent_Defaults_ShouldBeEmpty()
        {
            var content = new ControllerContent();

            Assert.AreEqual(Matrix4x4.Identity, content.BindShapeMatrix, "The bind shape matrix must be the identity");
            Assert.IsEmpty(content.InverseBindMatrix, "No inverse bind matrix must be assigned by default");
            Assert.IsEmpty(content.Weights, "No weight must be assigned by default");
            Assert.IsNull(content.Skin, "No skin must be assigned by default");
            Assert.IsNull(content.Armature, "No armature must be assigned by default");
        }

        [TestMethod()]
        public void ControllerContent_ShouldDescribeItsSkinningData()
        {
            var content = new ControllerContent
            {
                Skin = "hero",
                Armature = "hero.arm",
                BindShapeMatrix = Matrix4x4.Translation(Vector3.UnitY),
                InverseBindMatrix = { ["root"] = Matrix4x4.Identity },
                Weights = [new Weight { VertexIndex = 1, Joint = "root" }, new Weight { VertexIndex = 2, Joint = "arm" }],
            };

            var text = content.ToString();

            Assert.StartsWith("Skin: hero; ", text, "The skin must open the description");
            Assert.Contains("InverseBindMatrix: 1; ", text, "The inverse bind matrix count must be reported");
            Assert.Contains("Weights: 2; ", text, "The weight count must be reported");
            Assert.EndsWith($"BindShapeMatrix: {content.BindShapeMatrix};", text, "The bind shape matrix must close the description");
        }

        [TestMethod()]
        public void ControllerContent_WithoutSkin_ShouldDescribeTheRest()
        {
            var content = new ControllerContent();

            var text = content.ToString();

            Assert.DoesNotContain("Skin: ", text, "A missing skin must not be reported");
            Assert.Contains("InverseBindMatrix: 0; ", text, "The empty inverse bind matrix count must be reported");
            Assert.StartsWith("InverseBindMatrix: ", text, "The first available part must open the description");
        }

        #endregion
    }
}