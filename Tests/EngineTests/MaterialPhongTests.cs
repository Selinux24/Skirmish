using Engine;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class MaterialPhongTests
    {
        const float Tolerance = 1e-4f;

        [TestMethod]
        public void Default_CopiesTheMaterialConstants()
        {
            MaterialPhong material = MaterialPhong.Default;

            Assert.AreEqual(MaterialConstants.DiffuseColor, material.DiffuseColor);
            Assert.AreEqual(MaterialConstants.AmbientColor, material.AmbientColor);
            Assert.AreEqual(MaterialConstants.SpecularColor, material.SpecularColor);
            Assert.AreEqual(MaterialConstants.EmissiveColor, material.EmissiveColor);
            Assert.AreEqual(MaterialConstants.Shininess, material.Shininess, Tolerance);
            Assert.IsFalse(material.IsTransparent);
            Assert.IsTrue(MaterialPhong.Default == MaterialPhong.Default);
        }

        [TestMethod]
        public void FromBuiltIn_ScalesTheShininessByThePhongFactor()
        {
            var builtIn = new BuiltInMaterial
            {
                AmbientColor = new Color3(0.1f, 0.2f, 0.3f),
                DiffuseColor = new Color4(0.4f, 0.5f, 0.6f, 0.7f),
                SpecularColor = new Color3(0.8f, 0.9f, 1f),
                Shininess = 0.5f,
            };

            MaterialPhong material = MaterialPhong.FromBuiltIn(builtIn);

            Assert.AreEqual(builtIn.AmbientColor, material.AmbientColor);
            Assert.AreEqual(builtIn.DiffuseColor, material.DiffuseColor);
            Assert.AreEqual(builtIn.SpecularColor, material.SpecularColor);
            Assert.AreEqual(0.5f * 128f * 4f, material.Shininess, Tolerance);
            Assert.IsFalse(material.IsTransparent);
        }

        [TestMethod]
        public void Setters_StoreTheRequestedValues()
        {
            var material = new MaterialPhong
            {
                DiffuseColor = new Color4(1f, 0f, 0f, 1f),
                EmissiveColor = new Color3(0f, 1f, 0f),
                AmbientColor = new Color3(0f, 0f, 1f),
                SpecularColor = new Color3(1f, 1f, 1f),
                Shininess = 64f,
                IsTransparent = true,
            };

            Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), material.DiffuseColor);
            Assert.AreEqual(new Color3(0f, 1f, 0f), material.EmissiveColor);
            Assert.AreEqual(new Color3(0f, 0f, 1f), material.AmbientColor);
            Assert.AreEqual(new Color3(1f, 1f, 1f), material.SpecularColor);
            Assert.AreEqual(64f, material.Shininess, Tolerance);
            Assert.IsTrue(material.IsTransparent);
        }

        [TestMethod]
        public void Convert_PacksThePhongAlgorithm()
        {
            var material = new MaterialPhong
            {
                DiffuseColor = new Color4(0.2f, 0.3f, 0.4f, 1f),
                EmissiveColor = new Color3(0.5f, 0.6f, 0.7f),
                AmbientColor = new Color3(0.8f, 0.9f, 1f),
                SpecularColor = new Color3(0.1f, 0.2f, 0.3f),
                Shininess = 12f,
            };

            BufferMaterials buffer = material.Convert();

            Assert.AreEqual((uint)SpecularAlgorithms.Phong, buffer.Algorithm);
            Assert.AreEqual(0u, buffer.Pad12);
            Assert.AreEqual(0u, buffer.Pad13);
            Assert.AreEqual(0u, buffer.Pad14);
            Assert.AreEqual(0f, buffer.Metallic);
            Assert.AreEqual(0f, buffer.Roughness);
            Assert.AreEqual(0f, buffer.Pad23);
            Assert.AreEqual(0f, buffer.Pad24);
            Assert.AreEqual(material.DiffuseColor, buffer.Diffuse);
            Assert.AreEqual(new Color4(material.EmissiveColor, 0f), buffer.Emissive);
            Assert.AreEqual(new Color4(material.AmbientColor, 0f), buffer.Ambient);
            Assert.AreEqual(new Color4(material.SpecularColor, material.Shininess), buffer.Specular);
            Assert.HasCount(6, buffer.Pack());
        }

        [TestMethod]
        public void Equality_ComparesEveryComponent()
        {
            var left = MaterialPhong.Default;
            var right = MaterialPhong.Default;

            Assert.IsTrue(left == right);
            Assert.IsFalse(left != right);
            Assert.IsTrue(left.Equals(right));
            Assert.IsTrue(left.Equals((object)right));
            Assert.AreEqual(left.GetHashCode(), right.GetHashCode());

            right.Shininess = 8f;
            Assert.IsTrue(left != right);
            Assert.IsFalse(left.Equals(right));
            Assert.IsFalse(left.Equals(null));
            Assert.IsFalse(left.Equals("Phong"));

            var nearShininess = MaterialPhong.Default;
            nearShininess.Shininess += 1e-6f;
            Assert.IsTrue(MaterialPhong.Default == nearShininess);
        }

        [TestMethod]
        public void ToString_DescribesTheMaterial()
        {
            string text = MaterialPhong.Default.ToString();

            Assert.StartsWith("Phong.", text);
            Assert.Contains("DiffuseColor:", text);
            Assert.Contains("Shininess:", text);
        }
    }
}