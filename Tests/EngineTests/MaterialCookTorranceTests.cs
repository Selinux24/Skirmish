using Engine;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class MaterialCookTorranceTests
    {
        const float Tolerance = 1e-4f;

        [TestMethod]
        public void Default_CopiesTheMaterialConstants()
        {
            MaterialCookTorrance material = MaterialCookTorrance.Default;

            Assert.AreEqual(MaterialConstants.DiffuseColor, material.DiffuseColor);
            Assert.AreEqual(MaterialConstants.AmbientColor, material.AmbientColor);
            Assert.AreEqual(MaterialConstants.SpecularColor, material.SpecularColor);
            Assert.AreEqual(MaterialConstants.EmissiveColor, material.EmissiveColor);
            Assert.AreEqual(MaterialConstants.Metallic, material.Metallic, Tolerance);
            Assert.AreEqual(MaterialConstants.Roughness, material.Roughness, Tolerance);
            Assert.IsFalse(material.IsTransparent);
            Assert.IsTrue(MaterialCookTorrance.Default == MaterialCookTorrance.Default);
        }

        [TestMethod]
        public void FromBuiltIn_UsesTheShininessAsRoughnessAndTheConstantMetallic()
        {
            var builtIn = new BuiltInMaterial
            {
                AmbientColor = new Color3(0.1f, 0.2f, 0.3f),
                DiffuseColor = new Color4(0.4f, 0.5f, 0.6f, 0.7f),
                SpecularColor = new Color3(0.8f, 0.9f, 1f),
                Shininess = 0.75f,
            };

            MaterialCookTorrance material = MaterialCookTorrance.FromBuiltIn(builtIn);

            Assert.AreEqual(builtIn.AmbientColor, material.AmbientColor);
            Assert.AreEqual(builtIn.DiffuseColor, material.DiffuseColor);
            Assert.AreEqual(builtIn.SpecularColor, material.SpecularColor);
            Assert.AreEqual(0.75f, material.Roughness, Tolerance);
            Assert.AreEqual(MaterialConstants.Metallic, material.Metallic, Tolerance);
            Assert.IsFalse(material.IsTransparent);
        }

        [TestMethod]
        public void Setters_StoreTheRequestedValues()
        {
            var material = new MaterialCookTorrance
            {
                DiffuseColor = new Color4(1f, 0f, 0f, 1f),
                EmissiveColor = new Color3(0f, 1f, 0f),
                AmbientColor = new Color3(0f, 0f, 1f),
                SpecularColor = new Color3(1f, 1f, 1f),
                Metallic = 0.4f,
                Roughness = 0.6f,
                IsTransparent = true,
            };

            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), material.DiffuseColor);
            Assert.AreEqual(new Color3(0f, 1f, 0f), material.EmissiveColor);
            Assert.AreEqual(new Color3(0f, 0f, 1f), material.AmbientColor);
            Assert.AreEqual(new Color3(1f, 1f, 1f), material.SpecularColor);
            Assert.AreEqual(0.4f, material.Metallic, Tolerance);
            Assert.AreEqual(0.6f, material.Roughness, Tolerance);
            Assert.IsTrue(material.IsTransparent);
        }

        [TestMethod]
        public void Convert_PacksTheCookTorranceAlgorithm()
        {
            var material = new MaterialCookTorrance
            {
                DiffuseColor = new Color4(0.2f, 0.3f, 0.4f, 1f),
                EmissiveColor = new Color3(0.5f, 0.6f, 0.7f),
                AmbientColor = new Color3(0.8f, 0.9f, 1f),
                SpecularColor = new Color3(0.1f, 0.2f, 0.3f),
                Metallic = 0.35f,
                Roughness = 0.65f,
            };

            BufferMaterials buffer = material.Convert();

            Assert.AreEqual((uint)SpecularAlgorithms.CookTorrance, buffer.Algorithm);
            Assert.AreEqual(0u, buffer.Block11);
            Assert.AreEqual(0u, buffer.Block12);
            Assert.AreEqual(0u, buffer.Block13);
            Assert.AreEqual(new Vector4(0.35f, 0.65f, 0f, 0f), buffer.Block2);
            Assert.AreEqual(Vector4.Zero, buffer.Block3);
            Assert.AreEqual(Vector4.Zero, buffer.Block4);
            Assert.AreEqual(material.DiffuseColor, buffer.Diffuse);
            Assert.AreEqual(new Color4(material.EmissiveColor, 0f), buffer.Emissive);
            Assert.AreEqual(new Color4(material.AmbientColor, 0f), buffer.Ambient);
            Assert.AreEqual(new Color4(material.SpecularColor, 0f), buffer.Specular);
        }

        [TestMethod]
        public void Equality_ComparesEveryComponent()
        {
            var left = MaterialCookTorrance.Default;
            var right = MaterialCookTorrance.Default;

            Assert.IsTrue(left == right);
            Assert.IsFalse(left != right);
            Assert.IsTrue(left.Equals(right));
            Assert.IsTrue(left.Equals((object)right));
            Assert.AreEqual(left.GetHashCode(), right.GetHashCode());

            right.Metallic = 0.1f;
            Assert.IsTrue(left != right);
            Assert.IsFalse(left.Equals(right));
            Assert.IsFalse(left.Equals("Cook-Torrance"));

            right = MaterialCookTorrance.Default;
            right.Roughness += 1e-6f;
            Assert.IsTrue(left == right);
        }

        [TestMethod]
        public void ToString_DescribesTheMaterial()
        {
            string text = MaterialCookTorrance.Default.ToString();

            Assert.StartsWith("Cook-Torrance.", text);
            Assert.Contains("Metallic:", text);
            Assert.Contains("Roughness:", text);
        }
    }
}