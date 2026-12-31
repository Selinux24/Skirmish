using Engine;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for the material contents: Phong, Blinn-Phong, Cook-Torrance and the built-in materials.
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class MaterialContentTests
    {
        #region Phong

        /// <summary>
        /// The default Phong content must use the material constants
        /// </summary>
        [TestMethod()]
        public void Phong_Default_ShouldUseMaterialConstants()
        {
            // Arrange && Act
            var material = MaterialPhongContent.Default;

            // Assert
            Assert.AreEqual(MaterialConstants.DiffuseColor, material.DiffuseColor);
            Assert.AreEqual(MaterialConstants.AmbientColor, material.AmbientColor);
            Assert.AreEqual(MaterialConstants.SpecularColor, material.SpecularColor);
            Assert.AreEqual(MaterialConstants.Shininess, material.Shininess);
            Assert.IsFalse(material.IsTransparent);
        }

        /// <summary>
        /// A Phong content without textures must render an empty texture list
        /// </summary>
        [TestMethod()]
        public void Phong_ToString_WithoutTextures_ShouldShowEmptyLists()
        {
            // Arrange
            var material = new MaterialPhongContent { Shininess = 8f };

            // Act
            string text = material.ToString();

            // Assert
            Assert.Contains("Phong.", text, "The material kind must be reported");
            Assert.Contains("Emissive: []", text);
            Assert.Contains("Diffuse: []", text);
            Assert.Contains("Shininess: 8", text);
        }

        /// <summary>
        /// A Phong content with textures must render its colors
        /// </summary>
        [TestMethod()]
        public void Phong_ToString_WithTextures_ShouldShowColors()
        {
            // Arrange
            var material = new MaterialPhongContent
            {
                DiffuseTexture = "diffuse.png",
                EmissiveTexture = "emissive.png",
                AmbientTexture = "ambient.png",
                NormalMapTexture = "normal.png",
                SpecularTexture = "specular.png",
                DiffuseColor = new Color4(0.1f, 0.2f, 0.3f, 1f),
                EmissiveColor = new Color3(0.4f, 0.5f, 0.6f),
                AmbientColor = new Color3(0.7f, 0.8f, 0.9f),
                SpecularColor = new Color3(1f, 0.1f, 0.2f),
            };

            // Act
            string text = material.ToString();

            // Assert
            Assert.Contains($"Diffuse: [{material.DiffuseColor}]", text);
            Assert.Contains($"Emissive: [{material.EmissiveColor}]", text);
            Assert.Contains($"Ambient: [{material.AmbientColor}]", text);
            Assert.Contains($"Specular: [{material.SpecularColor}]", text);
        }

        /// <summary>
        /// Creating a mesh material without textures must copy the colors
        /// </summary>
        [TestMethod()]
        public void Phong_CreateMeshMaterial_WithoutTextures_ShouldCopyColors()
        {
            // Arrange
            var content = new MaterialPhongContent
            {
                DiffuseColor = new Color4(0.1f, 0.2f, 0.3f, 0.4f),
                EmissiveColor = new Color3(0.5f, 0.6f, 0.7f),
                AmbientColor = new Color3(0.8f, 0.9f, 1f),
                SpecularColor = new Color3(0.1f, 0.2f, 0.3f),
                Shininess = 12f,
                IsTransparent = true,
            };

            // Act
            var material = content.CreateMeshMaterial(null);

            // Assert
            Assert.IsInstanceOfType<MaterialPhong>(material.Material);
            var phong = (MaterialPhong)material.Material;
            Assert.AreEqual(content.DiffuseColor, phong.DiffuseColor);
            Assert.AreEqual(content.EmissiveColor, phong.EmissiveColor);
            Assert.AreEqual(content.AmbientColor, phong.AmbientColor);
            Assert.AreEqual(content.SpecularColor, phong.SpecularColor);
            Assert.AreEqual(12f, phong.Shininess);
            Assert.IsTrue(phong.IsTransparent);
            Assert.IsNull(material.DiffuseTexture, "No texture collection means no textures");
        }

        #endregion

        #region Blinn-Phong

        /// <summary>
        /// The default Blinn-Phong content must use the material constants
        /// </summary>
        [TestMethod()]
        public void BlinnPhong_Default_ShouldUseMaterialConstants()
        {
            // Arrange && Act
            var material = MaterialBlinnPhongContent.Default;

            // Assert
            Assert.AreEqual(MaterialConstants.DiffuseColor, material.DiffuseColor);
            Assert.AreEqual(MaterialConstants.Shininess, material.Shininess);
            Assert.IsFalse(material.IsTransparent);
        }

        /// <summary>
        /// A Blinn-Phong content must report its kind and shininess
        /// </summary>
        [TestMethod()]
        public void BlinnPhong_ToString_ShouldReportKind()
        {
            // Arrange
            var material = new MaterialBlinnPhongContent { Shininess = 4f };

            // Act && Assert
            Assert.Contains("Blinn-Phong.", material.ToString());
            Assert.Contains("Shininess: 4", material.ToString());
        }

        /// <summary>
        /// Creating a mesh material without textures must copy the colors
        /// </summary>
        [TestMethod()]
        public void BlinnPhong_CreateMeshMaterial_ShouldCopyColors()
        {
            // Arrange
            var content = new MaterialBlinnPhongContent
            {
                DiffuseColor = new Color4(0.1f, 0.2f, 0.3f, 0.4f),
                Shininess = 20f,
            };

            // Act
            var material = content.CreateMeshMaterial(null);

            // Assert
            Assert.IsInstanceOfType<MaterialBlinnPhong>(material.Material);
            var blinnPhong = (MaterialBlinnPhong)material.Material;
            Assert.AreEqual(content.DiffuseColor, blinnPhong.DiffuseColor);
            Assert.AreEqual(20f, blinnPhong.Shininess);
        }

        #endregion

        #region Cook-Torrance

        /// <summary>
        /// The default Cook-Torrance content must use the material constants
        /// </summary>
        [TestMethod()]
        public void CookTorrance_Default_ShouldUseMaterialConstants()
        {
            // Arrange && Act
            var material = MaterialCookTorranceContent.Default;

            // Assert
            Assert.AreEqual(MaterialConstants.Metallic, material.Metallic);
            Assert.AreEqual(MaterialConstants.Roughness, material.Roughness);
            Assert.AreEqual(MaterialConstants.DiffuseColor, material.DiffuseColor);
            Assert.IsFalse(material.IsTransparent);
        }

        /// <summary>
        /// A Cook-Torrance content must report its kind and parameters
        /// </summary>
        [TestMethod()]
        public void CookTorrance_ToString_ShouldReportKind()
        {
            // Arrange
            var material = new MaterialCookTorranceContent { Metallic = 0.5f, Roughness = 0.25f };

            // Act && Assert
            Assert.Contains("Cook-Torrance.", material.ToString());
            Assert.Contains($"Metallic: {material.Metallic}", material.ToString());
            Assert.Contains($"Roughness: {material.Roughness}", material.ToString());
        }

        /// <summary>
        /// Creating a mesh material without textures must copy the colors
        /// </summary>
        [TestMethod()]
        public void CookTorrance_CreateMeshMaterial_ShouldCopyColors()
        {
            // Arrange
            var content = new MaterialCookTorranceContent
            {
                DiffuseColor = new Color4(0.1f, 0.2f, 0.3f, 0.4f),
                Metallic = 0.7f,
                Roughness = 0.3f,
            };

            // Act
            var material = content.CreateMeshMaterial(null);

            // Assert
            Assert.IsInstanceOfType<MaterialCookTorrance>(material.Material);
            var cookTorrance = (MaterialCookTorrance)material.Material;
            Assert.AreEqual(content.DiffuseColor, cookTorrance.DiffuseColor);
            Assert.AreEqual(0.7f, cookTorrance.Metallic);
            Assert.AreEqual(0.3f, cookTorrance.Roughness);
        }

        /// <summary>
        /// A Cook-Torrance content with masks must report the texture names instead of the scalars they scale
        /// </summary>
        [TestMethod()]
        public void CookTorrance_ToString_WithMasks_ShouldShowTextureNames()
        {
            // Arrange
            var material = new MaterialCookTorranceContent
            {
                Metallic = 0.7f,
                Roughness = 0.3f,
                MetallicTexture = "metallic.png",
                RoughnessTexture = "roughness.png",
                DiffuseTexture = "diffuse.png",
                SpecularTexture = "specular.png",
                DiffuseColor = new Color4(0.1f, 0.2f, 0.3f, 1f),
                SpecularColor = new Color3(0.4f, 0.5f, 0.6f),
            };

            // Act
            string text = material.ToString();

            // Assert
            Assert.Contains("Metallic: [metallic.png]", text, "The mask takes the place of the scalar");
            Assert.Contains("Roughness: [roughness.png]", text);
            Assert.DoesNotContain("Metallic: 0.7", text);
            Assert.Contains($"Diffuse: [{material.DiffuseColor}]", text);
            Assert.Contains($"Specular: [{material.SpecularColor}]", text);
        }

        /// <summary>
        /// Creating a mesh material with masks must map each one to its own slot
        /// </summary>
        [TestMethod()]
        public void CookTorrance_CreateMeshMaterial_WithMasks_ShouldMapTheSlots()
        {
            // Arrange
            var content = new MaterialCookTorranceContent
            {
                MetallicTexture = "metallic.png",
                RoughnessTexture = "roughness.png",
            };

            var textures = new MeshImageDataCollection();
            textures.SetValue("metallic.png", new MeshImageData { Texture = new FakeMeshImage("metallic") });
            textures.SetValue("roughness.png", new MeshImageData { Texture = new FakeMeshImage("roughness") });

            // Act
            var material = content.CreateMeshMaterial(textures);

            // Assert
            Assert.AreEqual("metallic", material.MetallicTexture?.Name);
            Assert.AreEqual("roughness", material.RoughnessTexture?.Name);
            Assert.IsNull(material.DiffuseTexture, "A name without an image stays unmapped");
        }

        /// <summary>
        /// Minimal mesh image so the texture lookup can be exercised without a graphics device
        /// </summary>
        private sealed class FakeMeshImage(string name) : IMeshImage
        {
            public EngineShaderResourceView Resource { get; set; } = new EngineShaderResourceView(name);
        }

        #endregion

        #region Built-in materials

        /// <summary>
        /// The Phong conversion must scale the shininess to the Phong range
        /// </summary>
        [TestMethod()]
        public void BuiltInMaterial_ToPhong_ShouldScaleShininess()
        {
            // Arrange
            BuiltInMaterial builtIn = new() { Shininess = 0.5f, DiffuseColor = new Color4(0.1f, 0.2f, 0.3f, 1f) };

            // Act
            MaterialPhongContent phong = builtIn;

            // Assert
            Assert.AreEqual(0.5f * 128f * 4f, phong.Shininess);
            Assert.AreEqual(builtIn.DiffuseColor, phong.DiffuseColor);
            Assert.AreEqual(builtIn.AmbientColor, phong.AmbientColor);
        }

        /// <summary>
        /// The Blinn-Phong conversion must scale the shininess by 128
        /// </summary>
        [TestMethod()]
        public void BuiltInMaterial_ToBlinnPhong_ShouldScaleShininess()
        {
            // Arrange
            BuiltInMaterial builtIn = new() { Shininess = 0.25f };

            // Act
            MaterialBlinnPhongContent blinnPhong = builtIn;

            // Assert
            Assert.AreEqual(0.25f * 128f, blinnPhong.Shininess);
        }

        /// <summary>
        /// The Cook-Torrance conversion must invert the shininess as roughness and stay dielectric
        /// </summary>
        [TestMethod()]
        public void BuiltInMaterial_ToCookTorrance_ShouldInvertShininessAsRoughness()
        {
            // Arrange
            BuiltInMaterial builtIn = new() { Shininess = 0.4f };

            // Act
            MaterialCookTorranceContent cookTorrance = builtIn;

            // Assert
            Assert.AreEqual(1f - 0.4f, cookTorrance.Roughness);
            Assert.AreEqual(0f, cookTorrance.Metallic, "The built-in definitions carry no metallic data");
        }

        /// <summary>
        /// The built-in materials must expose Phong compatible values
        /// </summary>
        [TestMethod()]
        public void BuiltInMaterials_ShouldExposePhongValues()
        {
            // Act
            MaterialPhongContent gold = BuiltInMaterials.Gold;
            MaterialPhongContent ruby = BuiltInMaterials.Ruby;

            // Assert
            Assert.AreEqual(BuiltInMaterials.Gold.Shininess * 128f * 4f, gold.Shininess);
            Assert.AreEqual(BuiltInMaterials.Ruby.DiffuseColor, ruby.DiffuseColor);
            Assert.AreNotEqual(gold.DiffuseColor, ruby.DiffuseColor, "Distinct built-ins must have distinct colors");
        }

        #endregion
    }
}