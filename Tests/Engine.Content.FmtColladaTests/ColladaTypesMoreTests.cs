using Engine.Content.FmtCollada;
using Engine.Content.FmtCollada.FX;
using Engine.Content.FmtCollada.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.Content.FmtColladaTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public class ColladaTypesMoreTests
    {
        [TestMethod]
        public void BasicBoolArray_TextIndexerToString()
        {
            var arr = new BasicBoolArray { Text = "true false" };
            Assert.AreSequenceEqual([true, false], arr.Values);
            Assert.IsFalse(arr[1]);
            Assert.AreEqual("Count: 2;", arr.ToString());
            Assert.AreEqual("Count: 0;", new BasicBoolArray().ToString());
        }

        [TestMethod]
        public void BasicIntArray_TextSumIndexer()
        {
            var arr = new BasicIntArray { Text = "3 4" };
            Assert.AreSequenceEqual([3, 4], arr.Values);
            Assert.AreEqual(7, arr.Sum());
            Assert.AreEqual(4, arr[1]);
            arr[0] = 10;
            Assert.AreEqual(10, arr.Values[0]);
        }

        [TestMethod]
        public void BasicFloat_TextAndToString()
        {
            var f = new BasicFloat
            {
                Text = "2.5"
            };
            Assert.AreEqual(2.5f, f.Value);
            Assert.AreEqual("2.5", f.Text);
        }

        [TestMethod]
        public void BasicMultiValueTypes_ToString()
        {
            Assert.AreEqual("(True, False, True)", new BasicBool3 { Values = [true, false, true] }.ToString());
            Assert.AreEqual("(False, True, False, True)", new BasicBool4 { Values = [false, true, false, true] }.ToString());
            Assert.AreEqual("(1, 2)", new BasicInt2 { Values = [1, 2] }.ToString());
            Assert.AreEqual("(1, 2, 3, 4)", new BasicInt4 { Values = [1, 2, 3, 4] }.ToString());
            Assert.AreEqual("(M11:1, M12:2, M21:3, M22:4)", new BasicFloat2X2 { Values = [1, 2, 3, 4] }.ToString());
            Assert.Contains("M33:9", new BasicFloat3X3 { Values = [1, 2, 3, 4, 5, 6, 7, 8, 9] }.ToString());
        }

        [TestMethod]
        public void Contributor_ToString()
        {
            Assert.AreEqual("Author: a; Tool: t;", new Contributor { Author = "a", AuthoringTool = "t" }.ToString());
        }

        [TestMethod]
        public void Extra_ToString()
        {
            Assert.AreEqual("NamedNode; Id: e; Name: ; Type: ty;", new Extra { Id = "e", Type = "ty" }.ToString());
        }

        [TestMethod]
        public void AnimationClip_ConstructorAndToString()
        {
            var clip = new AnimationClip { End = 5 };
            Assert.AreEqual(0, clip.Start);
            Assert.Contains("Start: 0", clip.ToString());
            Assert.Contains("End 5", clip.ToString());
        }

        [TestMethod]
        public void TechniqueCommon_ToStringAndIndexer()
        {
            var tech = new TechniqueCommon { Id = "t" };
            Assert.AreEqual("TechniqueCommon FX", tech.ToString());
            tech.Params = [new NewParam { SId = "p1" }];
            Assert.IsNotNull(tech["p1"]);
            Assert.IsNull(tech["missing"]);
            Assert.IsNull(new TechniqueCommon()["anything"]);
        }

        [TestMethod]
        public void ProfileGlsl_ToString()
        {
            Assert.AreEqual("ProfileGLSL;", new ProfileGlsl().ToString());
        }

        [TestMethod]
        public void TechniqueFx_ToString()
        {
            Assert.Contains("Technique (FX)", new TechniqueFX { Id = "fx" }.ToString());
        }

        [TestMethod]
        public void InstanceMaterial_ToStrings()
        {
            Assert.AreEqual("Semantic: s; Source: n; Offset: o; Set: t", new InstanceMaterial { SId = "s", Name = "n", Symbol = "o", Target = "t" }.ToString());
            Assert.AreEqual("Semantic: sem; Target: tg;", new InstanceMaterialBind { Semantic = "sem", Target = "tg" }.ToString());
            Assert.AreEqual("Semantic: sem; Input: in; Set: 3;", new InstanceMaterialBindVertexInput { Semantic = "sem", InputSemantic = "in", InputSet = 3 }.ToString());
        }

        [TestMethod]
        public void Geometry_ToString()
        {
            Assert.AreEqual("NamedNode; Id: g; Name: ; Type: None;", new Geometry { Id = "g" }.ToString());
            Assert.AreEqual("NamedNode; Id: g; Name: ; Type: Mesh;", new Geometry { Id = "g", Mesh = new Mesh() }.ToString());
        }

        [TestMethod]
        public void Surface_ConstructorDefaults()
        {
            var s = new Surface();
            Assert.AreSequenceEqual([0, 0, 0], s.Size.Values);
            Assert.AreSequenceEqual([1, 1], s.ViewportRatio.Values);
            Assert.AreEqual(0, s.MipLevels);
            Assert.IsFalse(s.MipMapGenerate);
        }

        [TestMethod]
        public void NewParam_ToString()
        {
            Assert.AreEqual("Title: p; sem", new NewParam { SId = "p", Semantic = "sem" }.ToString());
        }

        [TestMethod]
        public void Annotate_PropertiesAssignable()
        {
            var a = new Annotate
            {
                Name = "n",
                Bool = new BasicBool { Value = true },
                Int = new BasicInt { Text = "5" },
                Float = new BasicFloat { Text = "1.5" },
                Float4x4 = new BasicFloat4X4 { Values = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16] },
                String = "s",
            };
            Assert.AreEqual("n", a.Name);
            Assert.AreEqual(5, a.Int.Value);
            Assert.AreEqual(1.5f, a.Float.Value);
            Assert.AreEqual("s", a.String);
        }
    }
}