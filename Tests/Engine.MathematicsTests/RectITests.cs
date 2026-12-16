using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Engine.MathematicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class RectITests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        #region Constructors and Constants

        [TestMethod]
        public void Constructor_DefaultValues()
        {
            var rect = new RectI();
            Assert.AreEqual(0, rect.Left);
            Assert.AreEqual(0, rect.Top);
            Assert.AreEqual(0, rect.Right);
            Assert.AreEqual(0, rect.Bottom);
            Assert.AreEqual(0, rect.Width);
            Assert.AreEqual(0, rect.Height);
        }

        [TestMethod]
        public void Constructor_WithExplicitValues()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(10, rect.Left);
            Assert.AreEqual(20, rect.Top);
            Assert.AreEqual(60, rect.Right); // 10 + 50
            Assert.AreEqual(50, rect.Bottom); // 20 + 30
            Assert.AreEqual(50, rect.Width);
            Assert.AreEqual(30, rect.Height);
        }

        [TestMethod]
        public void Constructor_WithNegativeValues()
        {
            var rect = new RectI(-10, -20, 40, 60);
            Assert.AreEqual(-10, rect.Left);
            Assert.AreEqual(-20, rect.Top);
            Assert.AreEqual(30, rect.Right); // -10 + 40
            Assert.AreEqual(40, rect.Bottom); // -20 + 60
            Assert.AreEqual(40, rect.Width);
            Assert.AreEqual(60, rect.Height);
        }

        [TestMethod]
        public void Constructor_WithZeroWidthAndHeight()
        {
            var rect = new RectI(5, 10, 0, 0);
            Assert.AreEqual(5, rect.Left);
            Assert.AreEqual(10, rect.Top);
            Assert.AreEqual(5, rect.Right);
            Assert.AreEqual(10, rect.Bottom);
            // IsEmpty requires Width==Height==X==Y==0, so this should be false
            Assert.IsFalse(rect.IsEmpty);
        }

        #endregion

        #region Properties - Left, Top, Right, Bottom

        [TestMethod]
        public void LeftProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(10, rect.Left);

            // Note: Left is a field without setter that doesn't maintain consistency with Right
            rect.Left = 15;
            Assert.AreEqual(15, rect.Left);
            Assert.AreEqual(60, rect.Right); // Original value (Left + Width = 10 + 50) - not updated
            Assert.AreEqual(20, rect.Top);
            Assert.AreEqual(50, rect.Bottom);

            rect.Left = 0;
            Assert.AreEqual(0, rect.Left);
            Assert.AreEqual(60, rect.Right); // Still original value (not updated)
        }

        [TestMethod]
        public void TopProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(20, rect.Top);

            // Note: Top is a field without setter that doesn't maintain consistency with Bottom or Right
            rect.Top = 25;
            Assert.AreEqual(25, rect.Top);
            Assert.AreEqual(50, rect.Bottom); // Original value (Top + Height = 20 + 30) - not updated
            Assert.AreEqual(60, rect.Right); // Original value (Left + Width = 10 + 50) - not affected by Top change

            rect.Top = 0;
            Assert.AreEqual(0, rect.Top);
        }

        [TestMethod]
        public void RightProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(60, rect.Right);

            rect.Right = 70;
            Assert.AreEqual(70, rect.Right);
            Assert.AreEqual(60, rect.Width); // Right - Left (70 - 10)
            Assert.AreEqual(10, rect.Left);
            Assert.AreEqual(50, rect.Bottom);

            rect.Right = 80;
            Assert.AreEqual(80, rect.Right);
        }

        [TestMethod]
        public void BottomProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(50, rect.Bottom);

            rect.Bottom = 60;
            Assert.AreEqual(60, rect.Bottom);
            Assert.AreEqual(40, rect.Height); // Bottom - Top (60 - 20)
            Assert.AreEqual(10, rect.Left);
            Assert.AreEqual(20, rect.Top);

            rect.Bottom = 70;
            Assert.AreEqual(70, rect.Bottom);
        }

        #endregion

        #region Properties - X, Y, Width, Height

        [TestMethod]
        public void XProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(10, rect.X);

            rect.X = 15;
            Assert.AreEqual(15, rect.X);
            // Verify Right is updated: X + Width should equal Right
            Assert.AreEqual(rect.Width, rect.Right - rect.Left);
            Assert.AreEqual(65, rect.Right); // X + Width (15 + 50)

            rect.X = 0;
            Assert.AreEqual(0, rect.X);
        }

        [TestMethod]
        public void YProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(20, rect.Y);

            // Note: Y setter updates Top (and Bottom), but since Height is maintained at 30, 
            // when Y changes to 25, Top becomes 25 and Bottom becomes 55 (25 + 30)
            float expectedBottom = 25f + rect.Height;
            rect.Y = 25;
            Assert.AreEqual(25, rect.Y);
            Assert.AreEqual(expectedBottom, rect.Bottom); // Verify Bottom is updated: Y + Height
            Assert.AreEqual(55, rect.Bottom); // Y + Height (25 + 30)

            rect.Y = 0;
            Assert.AreEqual(0, rect.Y);
        }

        [TestMethod]
        public void WidthProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(50, rect.Width);

            rect.Width = 60;
            Assert.AreEqual(60, rect.Width);
            Assert.AreEqual(rect.Left + rect.Width, rect.Right); // Verify Right is updated
            Assert.AreEqual(70, rect.Right); // Left + Width (10 + 60)

            rect.Width = 20;
            Assert.AreEqual(20, rect.Width);
        }

        [TestMethod]
        public void HeightProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(30, rect.Height);

            rect.Height = 40;
            Assert.AreEqual(40, rect.Height);
            Assert.AreEqual(rect.Top + rect.Height, rect.Bottom); // Verify Bottom is updated
            Assert.AreEqual(60, rect.Bottom); // Top + Height (20 + 40)

            rect.Height = 15;
            Assert.AreEqual(15, rect.Height);
        }

        #endregion

        #region Location and Size Properties

        [TestMethod]
        public void LocationProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(new Vector2I(10, 20), rect.Location);

            rect.Location = new Vector2I(5, 15);
            Assert.AreEqual(5, rect.X);
            Assert.AreEqual(15, rect.Y);
        }

        [TestMethod]
        public void SizeProperty_GetAndSet()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(new Vector2I(50, 30), rect.Size);

            rect.Size = new Vector2I(80, 60);
            Assert.AreEqual(80, rect.Width);
            Assert.AreEqual(60, rect.Height);
        }

        #endregion

        #region IsEmpty Property

        [TestMethod]
        public void IsEmpty_Property()
        {
            var emptyRectI = new RectI(5, 10, 0, 0); // X and Y are non-zero, so not empty
            Assert.IsFalse(emptyRectI.IsEmpty); // IsEmpty requires X==Y==Width==Height==0 simultaneously

            var rectWithZeroWidth = new RectI(5, 10, 0, 30);
            Assert.IsFalse(rectWithZeroWidth.IsEmpty); // Height is non-zero

            var rectWithZeroHeight = new RectI(5, 10, 50, 0);
            Assert.IsFalse(rectWithZeroHeight.IsEmpty); // Width is non-zero

            var normalRectI = new RectI(10, 20, 50, 30);
            Assert.IsFalse(normalRectI.IsEmpty);

            var emptyAtOrigin = new RectI();
            Assert.IsTrue(emptyAtOrigin.IsEmpty);
        }

        #endregion

        #region Corner Properties - TopLeft, TopRight, BottomLeft, BottomRight

        [TestMethod]
        public void CornerProperties_AreComputedCorrectly()
        {
            var rect = new RectI(10, 20, 50, 30);

            Assert.AreEqual(new Vector2I(10, 20), rect.TopLeft);
            Assert.AreEqual(new Vector2I(60, 20), rect.TopRight);
            Assert.AreEqual(new Vector2I(10, 50), rect.BottomLeft);
            Assert.AreEqual(new Vector2I(60, 50), rect.BottomRight);
        }

        [TestMethod]
        public void CornerProperties_AreComputedCorrectly_WithNegativeValues()
        {
            var rect = new RectI(-10, -20, 40, 60);

            Assert.AreEqual(new Vector2I(-10, -20), rect.TopLeft);
            Assert.AreEqual(new Vector2I(30, -20), rect.TopRight); // -10 + 40 = 30
            Assert.AreEqual(new Vector2I(-10, 40), rect.BottomLeft); // -20 + 60 = 40
            Assert.AreEqual(new Vector2I(30, 40), rect.BottomRight);
        }

        #endregion

        #region Center Property

        [TestMethod]
        public void CenterProperty_ComputedCorrectly()
        {
            var rect = new RectI(10, 20, 50, 30);
            Assert.AreEqual(new Vector2I(35, 35), rect.Center); // (10 + 50/2, 20 + 30/2)

            var smallRectI = new RectI(5, 10, 10, 20);
            Assert.AreEqual(new Vector2I(10, 20), smallRectI.Center); // (5 + 10/2, 10 + 20/2)

            var negativeRectI = new RectI(-10, -20, 40, 60);
            Assert.AreEqual(new Vector2I(10, 10), negativeRectI.Center); // (-10 + 40/2, -20 + 60/2)
        }

        #endregion

        #region GetVertices Method

        [TestMethod]
        public void GetVertices_ReturnsClockwiseOrder()
        {
            var rect = new RectI(10, 20, 50, 30);
            var vertices = rect.GetVertices();

            Assert.HasCount(4, vertices);
            Assert.AreEqual(new Vector2I(10, 20), vertices[0]); // Top Left
            Assert.AreEqual(new Vector2I(60, 20), vertices[1]); // Top Right
            Assert.AreEqual(new Vector2I(60, 50), vertices[2]); // Bottom Right
            Assert.AreEqual(new Vector2I(10, 50), vertices[3]); // Bottom Left
        }

        [TestMethod]
        public void GetVertices_ReturnsCorrectOrder_WithNegativeValues()
        {
            var rect = new RectI(-10, -20, 40, 60);
            var vertices = rect.GetVertices();

            Assert.HasCount(4, vertices);
            Assert.AreEqual(new Vector2I(-10, -20), vertices[0]); // Top Left
            Assert.AreEqual(new Vector2I(30, -20), vertices[1]); // Top Right
            Assert.AreEqual(new Vector2I(30, 40), vertices[2]); // Bottom Right
            Assert.AreEqual(new Vector2I(-10, 40), vertices[3]); // Bottom Left
        }

        #endregion

        #region Offset Method

        [TestMethod]
        public void Offset_Method_WithPoint()
        {
            var rect = new RectI(10, 20, 50, 30);
            var p = new System.Drawing.Point(7, 4);
            rect.Offset(in p);

            Assert.AreEqual(17, rect.X); // 10 + 7
            Assert.AreEqual(24, rect.Y); // 20 + 4
        }

        [TestMethod]
        public void Offset_Method_WithVector2I()
        {
            var rect = new RectI(10, 20, 50, 30);
            var v = new Vector2I(7, 4);
            rect.Offset(in v);

            Assert.AreEqual(17, rect.X); // 10 + 7
            Assert.AreEqual(24, rect.Y); // 20 + 4
        }

        [TestMethod]
        public void Offset_Method_WithFloatValues()
        {
            var rect = new RectI(10, 20, 50, 30);
            rect.Offset(12, 9);

            Assert.AreEqual(22, rect.X); // 10 + 12
            Assert.AreEqual(29, rect.Y); // 20 + 9
        }

        [TestMethod]
        public void Offset_NegativeValues()
        {
            var rect = new RectI(50, 60, 30, 40);
            rect.Offset(-10, -15);

            Assert.AreEqual(40, rect.X); // 50 - 10
            Assert.AreEqual(45, rect.Y); // 60 - 15
        }

        #endregion

        #region Inflate Method

        [TestMethod]
        public void Inflate_Method_WithPositiveValues()
        {
            var rect = new RectI(10, 20, 50, 30);
            rect.Inflate(5, 8);

            Assert.AreEqual(5, rect.X); // 10 - 5
            Assert.AreEqual(12, rect.Y); // 20 - 8
            Assert.AreEqual(60, rect.Width); // 50 + 5 * 2
            Assert.AreEqual(46, rect.Height); // 30 + 8 * 2
        }

        [TestMethod]
        public void Inflate_Method_WithZeroValues()
        {
            var rect = new RectI(10, 20, 50, 30);
            rect.Inflate(0, 0);

            Assert.AreEqual(10, rect.X);
            Assert.AreEqual(20, rect.Y);
            Assert.AreEqual(50, rect.Width);
            Assert.AreEqual(30, rect.Height);
        }

        [TestMethod]
        public void Inflate_Method_WithNegativeValues()
        {
            var rect = new RectI(10, 20, 50, 30);
            rect.Inflate(-3, -6);

            Assert.AreEqual(13, rect.X); // 10 - (-3) = 13
            Assert.AreEqual(26, rect.Y); // 20 - (-6) = 26
            Assert.AreEqual(44, rect.Width); // 50 + (-3) * 2 = 44
            Assert.AreEqual(18, rect.Height); // 30 + (-6) * 2 = 18
        }

        #endregion

        #region Contains Methods

        [TestMethod]
        public void Contains_Method_WithVector2I()
        {
            var rect = new RectI(10, 20, 50, 30);

            var v1 = new Vector2I(20, 30);
            var v2 = new Vector2I(5, 15);

            Assert.IsTrue(rect.Contains(v1)); // Inside
            Assert.IsFalse(rect.Contains(v2)); // Outside (left)

            Assert.IsTrue(rect.Contains(in v1)); // Inside
            Assert.IsFalse(rect.Contains(in v2)); // Outside (left)
        }

        [TestMethod]
        public void Contains_Method_WithPoint()
        {
            var rect = new RectI(10, 20, 50, 30);

            var v1 = new System.Drawing.Point(20, 30);
            var v2 = new System.Drawing.Point(5, 15);

            Assert.IsTrue(rect.Contains(v1)); // Inside
            Assert.IsFalse(rect.Contains(v2)); // Outside (left)

            Assert.IsTrue(rect.Contains(in v1)); // Inside
            Assert.IsFalse(rect.Contains(in v2)); // Outside (left)
        }

        [TestMethod]
        public void Contains_Method_WithFloatValues()
        {
            var rect = new RectI(10, 20, 50, 30);

            Assert.IsTrue(rect.Contains(20f, 30f)); // Inside
            Assert.IsFalse(rect.Contains(5f, 15f)); // Outside (left)

            Assert.IsTrue(rect.Contains(20f, 30f, 40f, 20f)); // Inside
            Assert.IsFalse(rect.Contains(5f, 15f, 60f, 40f)); // Outside
        }

        [TestMethod]
        public void Contains_Method_WithIntValues()
        {
            var rect = new RectI(10, 20, 50, 30);

            Assert.IsTrue(rect.Contains(20, 30)); // Inside
            Assert.IsFalse(rect.Contains(5, 15)); // Outside (left)

            Assert.IsTrue(rect.Contains(20, 30, 40, 20)); // Inside
            Assert.IsFalse(rect.Contains(5, 15, 60, 40)); // Outside
        }

        [TestMethod]
        public void Contains_Method_WithRectI()
        {
            var rect = new RectI(10, 20, 50, 30);
            var innerRectI = new RectI(20, 30, 10, 10);
            var largerRectI = new RectI(0, 0, 60, 40);

            Assert.IsTrue(rect.Contains(innerRectI)); // Inner is contained in outer
            Assert.IsFalse(rect.Contains(largerRectI)); // Outer contains rect but not vice versa

            Assert.IsTrue(rect.Contains(in innerRectI)); // Inner is contained in outer
            Assert.IsFalse(rect.Contains(in largerRectI)); // Outer contains rect but not vice versa
        }

        [TestMethod]
        public void Contains_Method_WithSystemDrawingRectIangle()
        {
            var rect = new RectI(10, 20, 50, 30);
            var systemRectI = new System.Drawing.Rectangle(20, 30, 10, 10);

            Assert.IsTrue(rect.Contains(systemRectI)); // Inner is contained in outer
            Assert.IsTrue(rect.Contains(in systemRectI)); // Inner is contained in outer
        }

        #endregion

        #region Intersects Method

        [TestMethod]
        public void Intersects_Method_WithSameRectIangle()
        {
            var rect = new RectI(10, 20, 50, 30);

            Assert.IsTrue(rect.Intersects(rect)); // Should intersect with itself
            Assert.IsTrue(rect.Intersects(in rect)); // Should intersect with itself
        }

        [TestMethod]
        public void Intersects_Method_WithOverlappingRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(30, 30, 40, 20); // Overlaps with rect1

            Assert.IsTrue(rect1.Intersects(rect2));
            Assert.IsTrue(rect1.Intersects(in rect2));
        }

        [TestMethod]
        public void Intersects_Method_WithNonOverlappingRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(70, 40, 20, 10); // Completely to the right of rect1

            Assert.IsFalse(rect1.Intersects(rect2));
            Assert.IsFalse(rect1.Intersects(in rect2));
        }

        [TestMethod]
        public void Intersects_Method_WithTouchingRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30); // Ends at X=60, Y=50
            var rect2 = new RectI(60, 50, 20, 10); // Starts exactly where rect1 ends

            Assert.IsFalse(rect1.Intersects(rect2)); // Touching edges don't count as intersecting (implementation uses < not <=)
            Assert.IsFalse(rect1.Intersects(in rect2)); // Touching edges don't count as intersecting (implementation uses < not <=)
        }

        #endregion

        #region Intersect Static Method

        [TestMethod]
        public void StaticIntersect_WithOverlappingRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30); // X: 10-60, Y: 20-50
            var rect2 = new RectI(30, 30, 40, 20); // X: 30-70, Y: 30-50

            RectI.Intersect(in rect1, in rect2, out RectI result);
            Assert.AreEqual(30, result.Left); // Max of 10 and 30
            Assert.AreEqual(30, result.Top); // Max of 20 and 30
            Assert.AreEqual(60, result.Right); // Min of 60 and 70 (rect1's right edge)
            Assert.AreEqual(50, result.Bottom); // Min of 50 and 50

            result = RectI.Intersect(rect1, rect2);
            Assert.AreEqual(30, result.Left); // Max of 10 and 30
            Assert.AreEqual(30, result.Top); // Max of 20 and 30
            Assert.AreEqual(60, result.Right); // Min of 60 and 70 (rect1's right edge)
            Assert.AreEqual(50, result.Bottom); // Min of 50 and 50
        }

        [TestMethod]
        public void StaticIntersect_WithNonOverlappingRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(70, 40, 20, 10);

            RectI.Intersect(in rect1, in rect2, out RectI result);
            Assert.AreEqual(RectI.Empty.Left, result.Left); // Should be Empty

            result = RectI.Intersect(rect1, rect2);
            Assert.AreEqual(RectI.Empty.Left, result.Left); // Should be Empty
        }

        [TestMethod]
        public void StaticIntersect_WithOneInsideAnother()
        {
            var largeRectI = new RectI(0, 0, 100, 100);
            var smallRectI = new RectI(20, 30, 10, 10);

            RectI.Intersect(in largeRectI, in smallRectI, out RectI result);
            Assert.AreEqual(smallRectI, result); // Should return the smaller one

            result = RectI.Intersect(largeRectI, smallRectI);
            Assert.AreEqual(smallRectI, result); // Should return the smaller one
        }

        [TestMethod]
        public void StaticIntersect_WithReversedOrder()
        {
            var rect1 = new RectI(70, 40, 20, 10);
            var largeRectI = new RectI(0, 0, 100, 100);

            RectI.Intersect(in rect1, in largeRectI, out RectI result);
            Assert.AreEqual(rect1.Left, result.Left);
            Assert.AreEqual(rect1.Top, result.Top);
            Assert.AreEqual(rect1.Right, result.Right);
            Assert.AreEqual(rect1.Bottom, result.Bottom);

            result = RectI.Intersect(rect1, largeRectI);
            Assert.AreEqual(rect1.Left, result.Left);
            Assert.AreEqual(rect1.Top, result.Top);
            Assert.AreEqual(rect1.Right, result.Right);
            Assert.AreEqual(rect1.Bottom, result.Bottom);
        }

        #endregion

        #region ComputeIntersectionArea Static Method

        [TestMethod]
        public void ComputeIntersectionArea_WithOverlappingRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30); // X: 10-60, Y: 20-50
            var rect2 = new RectI(30, 30, 40, 20); // X: 30-70, Y: 30-50

            // Trace through manually:
            // rect1: Left=10, Top=20, Right=60, Bottom=50
            // rect2: Left=30, Top=30, Right=70, Bottom=50
            // Intersection X: max(10, 30)=30 to min(60, 70)=60 -> width = 30
            // Intersection Y: max(20, 30)=30 to min(50, 50)=50 -> height = 20
            // Area = 30 * 20 = 600

            Assert.AreEqual(10, rect1.Left);
            Assert.AreEqual(20, rect1.Top);
            Assert.AreEqual(60, rect1.Right); // 10 + 50
            Assert.AreEqual(50, rect1.Bottom); // 20 + 30

            Assert.AreEqual(600, RectI.ComputeIntersectionArea(in rect1, in rect2), 0.0001);
            Assert.AreEqual(600, RectI.ComputeIntersectionArea(rect1, rect2), 0.0001);
        }

        [TestMethod]
        public void ComputeIntersectionArea_WithNonOverlappingRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30); // X: 10-60, Y: 20-50
            var rect2 = new RectI(70, 40, 20, 10); // X: 70-90, Y: 40-50
            Assert.AreEqual(0, RectI.ComputeIntersectionArea(in rect1, in rect2), 0.0001);
            Assert.AreEqual(0, RectI.ComputeIntersectionArea(rect1, rect2), 0.0001);
        }

        [TestMethod]
        public void ComputeIntersectionArea_WithOneInsideAnother()
        {
            var largeRectI = new RectI(0, 0, 100, 100);
            var smallRectI = new RectI(20, 30, 10, 10); // X: 20-30, Y: 30-40

            Assert.AreEqual(0, largeRectI.Left);
            Assert.AreEqual(0, largeRectI.Top);
            Assert.AreEqual(100, largeRectI.Right); // 0 + 100
            Assert.AreEqual(100, largeRectI.Bottom); // 0 + 100

            Assert.AreEqual(20, smallRectI.Left);
            Assert.AreEqual(30, smallRectI.Top);
            Assert.AreEqual(30, smallRectI.Right); // 20 + 10
            Assert.AreEqual(40, smallRectI.Bottom); // 30 + 10

            // Intersection should be the smaller rectangle itself (10 * 10 = 100)
            Assert.AreEqual(100, RectI.ComputeIntersectionArea(in largeRectI, in smallRectI), 0.0001);
            Assert.AreEqual(100, RectI.ComputeIntersectionArea(largeRectI, smallRectI), 0.0001);
        }

        #endregion

        #region Union Static Method

        [TestMethod]
        public void Union_Method_WithTwoSeparateRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30); // X: 10-60, Y: 20-50
            var rect2 = new RectI(70, 40, 20, 10); // X: 70-90, Y: 40-50

            RectI.Union(in rect1, in rect2, out RectI result);
            Assert.AreEqual(10, result.Left); // Min of 10 and 70
            Assert.AreEqual(20, result.Top); // Min of 20 and 40
            Assert.AreEqual(90, result.Right); // Max of 60 and 90
            Assert.AreEqual(50, result.Bottom); // Max of 50 and 50

            result = RectI.Union(rect1, rect2);
            Assert.AreEqual(10, result.Left); // Min of 10 and 70
            Assert.AreEqual(20, result.Top); // Min of 20 and 40
            Assert.AreEqual(90, result.Right); // Max of 60 and 90
            Assert.AreEqual(50, result.Bottom); // Max of 50 and 50
        }

        [TestMethod]
        public void Union_Method_WithOneInsideAnother()
        {
            var largeRectI = new RectI(0, 0, 100, 100);
            var smallRectI = new RectI(20, 30, 10, 10);

            RectI.Union(in largeRectI, in smallRectI, out RectI result);
            Assert.AreEqual(largeRectI, result); // Should return the larger one

            result = RectI.Union(largeRectI, smallRectI);
            Assert.AreEqual(largeRectI, result); // Should return the larger one
        }

        [TestMethod]
        public void Union_Method_WithOverlappingRectIangles()
        {
            var rect1 = new RectI(10, 20, 50, 30); // X: 10-60, Y: 20-50
            var rect2 = new RectI(30, 30, 40, 20); // X: 30-70, Y: 30-50

            RectI.Union(in rect1, in rect2, out RectI result);
            Assert.AreEqual(10, result.Left); // Min of 10 and 30
            Assert.AreEqual(20, result.Top); // Min of 20 and 30
            Assert.AreEqual(70, result.Right); // Max of 60 and 70
            Assert.AreEqual(50, result.Bottom); // Max of 50 and 50

            result = RectI.Union(rect1, rect2);
            Assert.AreEqual(10, result.Left); // Min of 10 and 30
            Assert.AreEqual(20, result.Top); // Min of 20 and 30
            Assert.AreEqual(70, result.Right); // Max of 60 and 70
            Assert.AreEqual(50, result.Bottom); // Max of 50 and 50
        }

        #endregion

        #region Scale Static Method

        [TestMethod]
        public void Scale_Method_WithPositiveScale()
        {
            var rect = new RectI(10, 20, 50, 30);

            int width = rect.Width * 2;
            int height = rect.Height * 2;
            int dWidth = width - rect.Width; // 100 - 50 = 50
            int dHeight = height - rect.Height; // 60 - 30 = 30

            int left = rect.Left - (dWidth / 2); // 10 - 25 = -15
            int top = rect.Top - (dHeight / 2); // 20 - 15 = 5

            RectI.Scale(in rect, 2, out var result);
            Assert.AreEqual(-15, result.Left); // (10 - 25) = -15
            Assert.AreEqual(result.Width + result.Left, result.Right); // Width + Left should equal Right
            Assert.AreEqual(left, result.Left);
            Assert.AreEqual(top, result.Top);
            Assert.AreEqual(width, result.Width);
            Assert.AreEqual(height, result.Height);

            result = RectI.Scale(rect, 2);
            Assert.AreEqual(-15, result.Left); // (10 - 25) = -15
            Assert.AreEqual(result.Width + result.Left, result.Right); // Width + Left should equal Right
            Assert.AreEqual(left, result.Left);
            Assert.AreEqual(top, result.Top);
            Assert.AreEqual(width, result.Width);
            Assert.AreEqual(height, result.Height);
        }

        [TestMethod]
        public void Scale_Method_WithNegativeScale()
        {
            var rect = new RectI(10, 20, 50, 30);

            int width = rect.Width * (-1); // -50
            int height = rect.Height * (-1); // -30
            int dWidth = width - rect.Width; // -100
            int dHeight = height - rect.Height; // -60

            int left = rect.Left - (dWidth / 2); // 10 - (-50) = 60
            int top = rect.Top - (dHeight / 2); // 20 - (-30) = 50

            RectI.Scale(in rect, -1, out var result);
            Assert.AreEqual(left, result.Left);
            Assert.AreEqual(top, result.Top);
            Assert.AreEqual(width, result.Width);
            Assert.AreEqual(height, result.Height);

            result = RectI.Scale(rect, -1);
            Assert.AreEqual(left, result.Left);
            Assert.AreEqual(top, result.Top);
            Assert.AreEqual(width, result.Width);
            Assert.AreEqual(height, result.Height);
        }

        #endregion

        #region Equals and Equality Operators

        [TestMethod]
        public void Equality_WithSameRectangle()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(10, 20, 50, 30);

            bool equals = rect1 == rect2;
            bool distinct = rect1 != rect2;
            Assert.IsTrue(equals);
            Assert.IsFalse(distinct);
        }

        [TestMethod]
        public void Equality_WithDifferentRectangle()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(15, 25, 60, 40);

            bool equals = rect1 == rect2;
            bool distinct = rect1 != rect2;
            Assert.IsFalse(equals);
            Assert.IsTrue(distinct);
        }

        [TestMethod]
        public void Equals_WithSameRectIangle()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(10, 20, 50, 30);

            Assert.IsTrue(rect1.Equals(in rect2));
            Assert.IsTrue(rect1.Equals(rect2));
            Assert.IsTrue(rect1.Equals((object)rect2));
        }

        [TestMethod]
        public void Equals_WithDifferentRectIangle()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(15, 25, 60, 40);

            Assert.IsFalse(rect1.Equals(in rect2));
            Assert.IsFalse(rect1.Equals(rect2));
        }

        [TestMethod]
        public void Equals_WithNullObject()
        {
            var rect = new RectI(10, 20, 50, 30);

            Assert.IsFalse(rect.Equals((object)null));
        }

        #endregion

        #region HashCode and ToString Methods

        [TestMethod]
        public void GetHashCode_ReturnsConsistentValue()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(10, 20, 50, 30);

            Assert.AreEqual(rect1.GetHashCode(), rect2.GetHashCode());
        }

        [TestMethod]
        public void GetHashCode_ReturnsDifferentValue_WithDifferentValues()
        {
            var rect1 = new RectI(10, 20, 50, 30);
            var rect2 = new RectI(15, 25, 60, 40);

            Assert.AreNotEqual(rect1.GetHashCode(), rect2.GetHashCode());
        }

        [TestMethod]
        public void ToString_Method_Default()
        {
            var rect = new RectI(10, 20, 50, 30);
            string output = rect.ToString();

            Assert.IsNotNull(output);
            Assert.Contains("X:", output);
            Assert.Contains("Y:", output);
            Assert.Contains("Width:", output);
            Assert.Contains("Height:", output);
        }

        [TestMethod]
        public void ToString_Method_WithFormat()
        {
            var rect = new RectI(10, 20, 50, 30);
            string output = rect.ToString("F2");

            Assert.IsNotNull(output);
            string decimalSeparator = 1f.ToString("F2", CultureInfo.CurrentCulture).Substring(1, 1);
            Assert.Contains(decimalSeparator + "00", output);
        }

        [TestMethod]
        public void ToString_Method_WithFormatAndProvider()
        {
            var rect = new RectI(10, 20, 50, 30);
            string output = rect.ToString("F2", CultureInfo.InvariantCulture);

            Assert.IsNotNull(output);
            Assert.Contains(".00", output);
        }

        [TestMethod]
        public void ToString_Method_WithFormatProvider()
        {
            var rect = new RectI(10, 20, 50, 30);
            string output = rect.ToString(CultureInfo.InvariantCulture);

            Assert.IsNotNull(output);
        }

        [TestMethod]
        public void ToString_Method_WithNegativeValues()
        {
            var rect = new RectI(-10, -20, 40, 60);
            string output = rect.ToString();

            Assert.IsNotNull(output);
            Assert.Contains("X:", output); // Format is "X: -10" not "-X:"
            Assert.Contains("Y:-", output);
        }

        #endregion

        #region Implicit and Explicit Conversions

        [TestMethod]
        public void ImplicitConversion_ToRectI()
        {
            var rect = new RectI(10, 20, 50, 30);
            Rect rectInt = rect;

            Assert.AreEqual(10, rectInt.X);
            Assert.AreEqual(20, rectInt.Y);
            Assert.AreEqual(50, rectInt.Width);
            Assert.AreEqual(30, rectInt.Height);
        }

        [TestMethod]
        public void ExplicitConversion_ToSystemDrawingRectIangle()
        {
            var rect = new RectI(10, 20, 50, 30);
            var systemRectI = (System.Drawing.Rectangle)rect;

            Assert.AreEqual(10, systemRectI.X);
            Assert.AreEqual(20, systemRectI.Y);
            Assert.AreEqual(50, systemRectI.Width);
            Assert.AreEqual(30, systemRectI.Height);
        }

        [TestMethod]
        public void ExplicitConversion_ToSystemDrawingRectIangleF()
        {
            var rect = new RectI(10, 20, 50, 30);
            var systemRectI = (System.Drawing.RectangleF)rect;

            Assert.AreEqual(10, systemRectI.X);
            Assert.AreEqual(20, systemRectI.Y);
            Assert.AreEqual(50, systemRectI.Width);
            Assert.AreEqual(30, systemRectI.Height);
        }

        #endregion

        #region Edge Cases and Boundary Conditions

        [TestMethod]
        public void InvertedRectIangle_Containing()
        {
            var invertedRectI = new RectI(60, 50, -50, -30); // Width and height are negative
            var v = new Vector2I(30, 40);

            // Contains uses Left <= point.X <= Right. With negative dimensions:
            // Left=60, Right=-10. Point (30, 40) doesn't satisfy this condition.
            // The rectangle technically contains points between its corners but the 
            // implementation checks against Left/Right directly which fails for inverted rects.

            Assert.IsFalse(invertedRectI.Contains(v)); // Implementation uses direct comparison
            Assert.IsFalse(invertedRectI.Contains(in v)); // Implementation uses direct comparison
        }

        #endregion
    }
}
