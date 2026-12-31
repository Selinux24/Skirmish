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

        /// <summary>
        /// The metallic and roughness masks must take part in the material comparison
        /// </summary>
        [TestMethod()]
        public void Equals_ShouldTakeTheMetallicAndRoughnessTexturesIntoAccount()
        {
            // Arrange
            var withoutMasks = new MeshMaterial { Material = MaterialCookTorrance.Default };
            var withMetallic = new MeshMaterial
            {
                Material = MaterialCookTorrance.Default,
                MetallicTexture = new EngineShaderResourceView("metallic"),
            };
            var withRoughness = new MeshMaterial
            {
                Material = MaterialCookTorrance.Default,
                RoughnessTexture = new EngineShaderResourceView("roughness"),
            };

            // Assert
            Assert.IsFalse(withMetallic.Equals(withoutMasks), "A metallic mask is a material difference");
            Assert.IsFalse(withoutMasks.Equals(withMetallic), "The material comparison must be symmetric");
            Assert.IsFalse(withRoughness.Equals(withoutMasks), "A roughness mask is a material difference");
            Assert.IsFalse(withoutMasks.Equals(withRoughness), "The material comparison must be symmetric");

            var withBoth = new MeshMaterial
            {
                Material = MaterialCookTorrance.Default,
                MetallicTexture = withMetallic.MetallicTexture,
                RoughnessTexture = withRoughness.RoughnessTexture,
            };
            var sameMasks = new MeshMaterial
            {
                Material = MaterialCookTorrance.Default,
                MetallicTexture = withMetallic.MetallicTexture,
                RoughnessTexture = withRoughness.RoughnessTexture,
            };

            Assert.IsTrue(withBoth.Equals(sameMasks), "The same texture slots mean the same material");
            Assert.IsFalse(withMetallic.Equals(withBoth), "Half of the masks is not the whole set");
        }

        /// <summary>
        /// The metallic and roughness masks must be reported by the string representation
        /// </summary>
        [TestMethod()]
        public void ToString_ShouldReportTheMetallicAndRoughnessTextures()
        {
            // Arrange
            var material = new MeshMaterial
            {
                Material = MaterialCookTorrance.Default,
                MetallicTexture = new EngineShaderResourceView("metallic"),
                RoughnessTexture = new EngineShaderResourceView("roughness"),
            };

            // Act
            string text = material.ToString();

            // Assert
            Assert.Contains("MetallicTexture: True", text);
            Assert.Contains("RoughnessTexture: True", text);
        }
    }
}