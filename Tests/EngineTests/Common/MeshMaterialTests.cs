using Engine;
using Engine.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.Common
{
    /// <summary>
    /// Tests for the texture slots of the mesh material.
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class MeshMaterialTests
    {
        /// <summary>
        /// The specular texture must take part in the material comparison
        /// </summary>
        [TestMethod()]
        public void Equals_ShouldTakeTheSpecularTextureIntoAccount()
        {
            // Arrange
            var withoutSpecular = new MeshMaterial { Material = MaterialPhong.Default };
            var withSpecular = new MeshMaterial
            {
                Material = MaterialPhong.Default,
                SpecularTexture = new EngineShaderResourceView("specular"),
            };

            // Assert
            Assert.IsFalse(withSpecular.Equals(withoutSpecular), "A specular texture is a material difference");
            Assert.IsFalse(withoutSpecular.Equals(withSpecular), "The material comparison must be symmetric");

            var sameSpecular = new MeshMaterial
            {
                Material = MaterialPhong.Default,
                SpecularTexture = withSpecular.SpecularTexture,
            };

            Assert.IsTrue(withSpecular.Equals(sameSpecular), "The same texture slots mean the same material");
        }

        /// <summary>
        /// The specular texture must be reported by the string representation
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldReportTheSpecularTexture()
        {
            // Arrange
            var material = new MeshMaterial
            {
                Material = MaterialPhong.Default,
                DiffuseTexture = new EngineShaderResourceView("diffuse"),
                SpecularTexture = new EngineShaderResourceView("specular"),
            };

            // Act
            string text = material.ToString();

            // Assert
            Assert.Contains("DiffuseTexture: True", text);
            Assert.Contains("SpecularTexture: True", text);
        }
    }
}