using Engine.Content.FmtCollada;
using Engine.Content.FmtCollada.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.Content.FmtColladaTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public class TypesTests
    {
        [TestMethod]
        public void BasicFloatArray_TextRoundTrips()
        {
            var arr = new BasicFloatArray
            {
                Text = "1 2 3"
            };
            Assert.AreSequenceEqual([1, 2, 3], arr.Values);
            Assert.AreEqual("1 2 3", arr.Text);
        }

        [TestMethod]
        public void BasicFloatArray_IndexerAndGetSet()
        {
            var arr = new BasicFloatArray { Values = [1f, 2f, 3f] };
            Assert.AreEqual(2f, arr[1]);
            arr[0] = 9f;
            Assert.AreEqual(9f, arr.Values[0]);
        }

        [TestMethod]
        public void BasicFloatArray_Sums()
        {
            var arr = new BasicFloatArray { Values = [1f, 2f, 3.5f] };
            Assert.AreEqual(6.5f, arr.Sum());
        }

        [TestMethod]
        public void BasicFloatArray_ToStringReportsCount()
        {
            Assert.AreEqual("Count: 0;", new BasicFloatArray().ToString());
            Assert.AreEqual("Count: 3;", new BasicFloatArray { Values = [1f, 2f, 3f] }.ToString());
        }

        [TestMethod]
        public void NamedIntArray_ConstructorDefaults()
        {
            var arr = new NamedIntArray();
            Assert.AreEqual(-2147483648, arr.MinInclusive);
            Assert.AreEqual(2147483647, arr.MaxInclusive);
        }

        [TestMethod]
        public void NamedIntArray_TextAndToString()
        {
            var arr = new NamedIntArray { Text = "4 5" };
            Assert.AreSequenceEqual([4, 5], arr.Values);
            Assert.AreEqual(5, arr[1]);
            Assert.Contains("Values: 4 5", arr.ToString());
        }

        [TestMethod]
        public void NamedFloatArray_ConstructorDefaults()
        {
            var arr = new NamedFloatArray();
            Assert.AreEqual(6, arr.Digits);
            Assert.AreEqual(38, arr.Magnitude);
        }

        [TestMethod]
        public void NamedFloatArray_TextAndToString()
        {
            var arr = new NamedFloatArray { Text = "1.5 2.5" };
            Assert.AreSequenceEqual([1.5f, 2.5f], arr.Values);
            Assert.Contains("Values: 1.5 2.5", arr.ToString());
        }

        [TestMethod]
        public void NamedNameArray_TextRoundTrips()
        {
            var arr = new NamedNameArray { Text = "a b c" };
            Assert.AreSequenceEqual(["a", "b", "c"], arr.Values);
            Assert.AreEqual("b", arr[1]);
            Assert.Contains("Values: a b c", arr.ToString());
        }

        [TestMethod]
        public void NamedBoolArray_TextRoundTrips()
        {
            var arr = new NamedBoolArray { Text = "true false" };
            Assert.AreSequenceEqual([true, false], arr.Values);
            Assert.IsTrue(arr[0]);
            Assert.Contains("Values:", arr.ToString());
        }

        [TestMethod]
        public void NamedIdRefArray_TextRoundTrips()
        {
            var arr = new NamedIdRefArray { Value = "x y" };
            Assert.AreSequenceEqual(["x", "y"], arr.Values);
            Assert.Contains("Value: x y", arr.ToString());
        }

        [TestMethod]
        public void NamedArray_ToStringIncludesCount()
        {
            var arr = new NamedIntArray { Count = 7, Id = "id1", Name = "nm" };
            Assert.Contains("Count: 7", arr.ToString());
            Assert.Contains("Id: id1", arr.ToString());
        }

        [TestMethod]
        public void NamedNode_ToString()
        {
            var node = new NamedNode { Id = "i", Name = "n" };
            Assert.AreEqual("NamedNode; Id: i; Name: n;", node.ToString());
        }

        [TestMethod]
        public void BasicColor_ConstructorsAndToString()
        {
            Assert.AreEqual("(R:1, G:2, B:3)", new BasicColor(1, 2, 3).ToString());
            Assert.AreEqual("(R:1, G:2, B:3, A4)", new BasicColor(1, 2, 3, 4).ToString());
            Assert.AreEqual("Count: 0;", new BasicColor().ToString());
        }

        [TestMethod]
        public void BasicFloat4X4_ToString()
        {
            var m = new BasicFloat4X4 { Values = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16] };
            Assert.Contains("M11:1", m.ToString());
            Assert.Contains("M44:16", m.ToString());
            Assert.AreEqual("Count: 0;", new BasicFloat4X4().ToString());
        }

        [TestMethod]
        public void BasicVectorTypes_ToString()
        {
            Assert.AreEqual("(1, 2)", new BasicFloat2 { Values = [1, 2] }.ToString());
            Assert.AreEqual("(1, 2, 3)", new BasicFloat3 { Values = [1, 2, 3] }.ToString());
            Assert.AreEqual("(1, 2, 3, 4)", new BasicFloat4 { Values = [1, 2, 3, 4] }.ToString());
            Assert.AreEqual("(True, False)", new BasicBool2 { Values = [true, false] }.ToString());
            Assert.AreEqual("(1, 2, 3)", new BasicInt3 { Values = [1, 2, 3] }.ToString());
        }

        [TestMethod]
        public void BasicBool_TextAndToString()
        {
            var b = new BasicBool
            {
                Text = "true"
            };
            Assert.IsTrue(b.Value);
            Assert.AreEqual("True", b.Text);
            Assert.AreEqual("True", b.ToString());
        }

        [TestMethod]
        public void BasicInt_TextAndToString()
        {
            var i = new BasicInt
            {
                Text = "42"
            };
            Assert.AreEqual(42, i.Value);
            Assert.AreEqual("42", i.Text);
            Assert.AreEqual("42", i.ToString());
        }

        [TestMethod]
        public void BasicTexture_ToString()
        {
            var t = new BasicTexture { Texture = "tex", TextureCoordinate = "tc" };
            Assert.AreEqual("Texture: tex; TextureCoordinate: tc;", t.ToString());
        }

        [TestMethod]
        public void BasicParam_ToString()
        {
            Assert.AreEqual("Reference: r;", new BasicParam { Reference = "r" }.ToString());
        }

        [TestMethod]
        public void BasicIdRef_ToString()
        {
            Assert.AreEqual("ref1", new BasicIdRef { Reference = "ref1" }.ToString());
        }

        [TestMethod]
        public void Param_ToStringVariants()
        {
            Assert.AreEqual("SId: s; Name: n; Semantic: sem; Type: ty;", new Param { SId = "s", Name = "n", Semantic = "sem", Type = "ty" }.ToString());
            Assert.AreEqual("SId: s; Semantic: sem; Type: ty;", new Param { SId = "s", Semantic = "sem", Type = "ty" }.ToString());
            Assert.AreEqual("Name: n; Semantic: sem; Type: ty;", new Param { Name = "n", Semantic = "sem", Type = "ty" }.ToString());
            Assert.AreEqual("Semantic: sem; Type: ty;", new Param { Semantic = "sem", Type = "ty" }.ToString());
        }

        [TestMethod]
        public void Source_ToStringReportsType()
        {
            Assert.AreEqual("NamedNode; Id: s; Name: ; Type: None", new Source { Id = "s" }.ToString());
            Assert.AreEqual("NamedNode; Id: s; Name: ; Type: FloatArray", new Source { Id = "s", FloatArray = new NamedFloatArray() }.ToString());
            Assert.AreEqual("NamedNode; Id: s; Name: ; Type: NameArray", new Source { Id = "s", NameArray = new NamedNameArray() }.ToString());
        }

        [TestMethod]
        public void VarColorOrTexture_ToString()
        {
            Assert.AreEqual("Empty", new VarColorOrTexture().ToString());
            Assert.AreEqual("(R:1, G:2, B:3)", new VarColorOrTexture { Color = new BasicColor(1, 2, 3) }.ToString());
            Assert.AreEqual("Texture: t; TextureCoordinate: ;", new VarColorOrTexture { Texture = new BasicTexture { Texture = "t" } }.ToString());
        }

        [TestMethod]
        public void VarFloatOrParam_ToString()
        {
            Assert.AreEqual("Empty", new VarFloatOrParam().ToString());
            Assert.AreEqual("Reference: p;", new VarFloatOrParam { Param = new BasicParam { Reference = "p" } }.ToString());
        }
    }
}