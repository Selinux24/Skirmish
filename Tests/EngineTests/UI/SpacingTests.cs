using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class SpacingTests
    {
        [TestMethod]
        public void TestSpacingZero()
        {
            Spacing spacing0 = Spacing.Zero;

            Assert.AreEqual(0, spacing0.Horizontal);
            Assert.AreEqual(0, spacing0.Vertical);
        }

        [TestMethod]
        public void TestSpacingConstructor()
        {
            Spacing spacing1 = new(1);
            Spacing spacing23 = new(2, 3);

            Assert.AreEqual(1, spacing1.Horizontal);
            Assert.AreEqual(1, spacing1.Vertical);

            Assert.AreEqual(2, spacing23.Horizontal);
            Assert.AreEqual(3, spacing23.Vertical);
        }

        [TestMethod]
        public void TestSpacingEquality()
        {
            Spacing spacing1 = new(10, 20);
            Spacing spacing2 = new(10, 20);
            Spacing spacing3 = new(5, 10);
            object obj2 = new Spacing(10, 20);
            object obj3 = new Spacing(5, 10);

            Assert.AreEqual(spacing1, spacing2);
            Assert.AreNotEqual(spacing1, spacing3);
            Assert.IsTrue(spacing1 == spacing2);
            Assert.IsTrue(spacing1 != spacing3);
            Assert.IsTrue(spacing1.Equals(spacing2));
            Assert.IsFalse(spacing1.Equals(spacing3));
            Assert.IsTrue(spacing1.Equals(obj2));
            Assert.IsFalse(spacing1.Equals(obj3));
        }

        [TestMethod]
        public void TestSpacingGetHashCode()
        {
            Spacing spacing1 = new(10, 20);
            Spacing spacing2 = new(10, 20);

            int hc1 = spacing1.GetHashCode();
            int hc2 = spacing2.GetHashCode();

            Assert.AreEqual(hc1, hc2);
        }

        [TestMethod]
        public void TestSpacingToString()
        {
            Spacing spacing = new(10, 20);

            string expected = "Horizontal: 10; Vertical: 20;";
            string actual = spacing.ToString();

            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        public void TestSpacingImplicitIntegerConversion()
        {
            Spacing spacing1 = 10;
            Spacing spacing2 = new int[] { 10, 20 };
            Spacing spacing3 = 5;

            Assert.AreEqual(new Spacing(10, 10), spacing1);
            Assert.AreEqual(new Spacing(10, 20), spacing2);
            Assert.AreEqual(new Spacing(5, 5), spacing3);
        }

        [TestMethod]
        public void TestSpacingImplicitFloatConversion()
        {
            Spacing spacing1 = 10f;
            Spacing spacing2 = new float[] { 10f, 20f };
            Spacing spacing3 = 5f;

            Assert.AreEqual(new Spacing(10f, 10f), spacing1);
            Assert.AreEqual(new Spacing(10f, 20f), spacing2);
            Assert.AreEqual(new Spacing(5f, 5f), spacing3);
        }

        [TestMethod]
        public void TestSpacingImplicitSingleAndInvalidArrays()
        {
            Spacing fromSingleInt = new int[] { 7 };
            Spacing fromTripleInt = new int[] { 1, 2, 3 };
            Spacing fromNullInt = (int[])null;
            Spacing fromSingleFloat = new float[] { 7f };
            Spacing fromTripleFloat = new float[] { 1f, 2f, 3f };
            Spacing fromNullFloat = (float[])null;

            Assert.AreEqual(new Spacing(7, 7), fromSingleInt, "A single element int array must set both components");
            Assert.IsTrue(float.IsNaN(fromTripleInt.Horizontal) && float.IsNaN(fromTripleInt.Vertical), "An invalid int array length must produce NaN components");
            Assert.IsTrue(float.IsNaN(fromNullInt.Horizontal) && float.IsNaN(fromNullInt.Vertical), "A null int array must produce NaN components");
            Assert.AreEqual(new Spacing(7f, 7f), fromSingleFloat, "A single element float array must set both components");
            Assert.IsTrue(float.IsNaN(fromTripleFloat.Horizontal) && float.IsNaN(fromTripleFloat.Vertical), "An invalid float array length must produce NaN components");
            Assert.IsTrue(float.IsNaN(fromNullFloat.Horizontal) && float.IsNaN(fromNullFloat.Vertical), "A null float array must produce NaN components");
        }

        [TestMethod]
        public void TestSpacingEqualsObjectWithDifferentType()
        {
            Spacing spacing = new(1f, 2f);

            Assert.IsTrue(spacing.Equals((object)spacing), "Comparing with the same spacing must be true");
            Assert.IsFalse(spacing.Equals("not a spacing"), "Comparing with another type must be false");
            Assert.IsFalse(spacing.Equals((object)null), "Comparing with null must be false");
        }
    }
}
