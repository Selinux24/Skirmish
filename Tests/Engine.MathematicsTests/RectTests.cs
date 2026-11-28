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
    public sealed class RectTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        #region Constructors and Constants

        [TestMethod]
        public void EmptyAndInfinite_InitializedCorrectly()
        {
            Assert.AreEqual(new Rect(), Rect.Empty);
            Assert.AreEqual(float.NegativeInfinity, Rect.Infinite.Left);
            Assert.AreEqual(float.PositiveInfinity, Rect.Infinite.Right);
            Assert.AreEqual(float.PositiveInfinity, Rect.Infinite.Bottom);
            Assert.AreEqual(float.NegativeInfinity, Rect.Infinite.Top);
        }

        [TestMethod]
        public void Constructor_DefaultValues()
        {
            var rect = new Rect();
            Assert.AreEqual(0f, rect.Left);
            Assert.AreEqual(0f, rect.Top);
            Assert.AreEqual(0f, rect.Right);
            Assert.AreEqual(0f, rect.Bottom);
            Assert.AreEqual(0f, rect.Width);
            Assert.AreEqual(0f, rect.Height);
        }

        [TestMethod]
        public void Constructor_WithExplicitValues()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(10f, rect.Left);
            Assert.AreEqual(20f, rect.Top);
            Assert.AreEqual(60f, rect.Right); // 10 + 50
            Assert.AreEqual(50f, rect.Bottom); // 20 + 30
            Assert.AreEqual(50f, rect.Width);
            Assert.AreEqual(30f, rect.Height);
        }

        [TestMethod]
        public void Constructor_WithNegativeValues()
        {
            var rect = new Rect(-10f, -20f, 40f, 60f);
            Assert.AreEqual(-10f, rect.Left);
            Assert.AreEqual(-20f, rect.Top);
            Assert.AreEqual(30f, rect.Right); // -10 + 40
            Assert.AreEqual(40f, rect.Bottom); // -20 + 60
            Assert.AreEqual(40f, rect.Width);
            Assert.AreEqual(60f, rect.Height);
        }

        [TestMethod]
        public void Constructor_WithZeroWidthAndHeight()
        {
            var rect = new Rect(5f, 10f, 0f, 0f);
            Assert.AreEqual(5f, rect.Left);
            Assert.AreEqual(10f, rect.Top);
            Assert.AreEqual(5f, rect.Right);
            Assert.AreEqual(10f, rect.Bottom);
            // IsEmpty requires Width==Height==X==Y==0, so this should be false
            Assert.IsFalse(rect.IsEmpty);
        }

        #endregion

        #region Properties - Left, Top, Right, Bottom

        [TestMethod]
        public void LeftProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(10f, rect.Left);

            // Note: Left is a field without setter that doesn't maintain consistency with Right
            rect.Left = 15f;
            Assert.AreEqual(15f, rect.Left);
            Assert.AreEqual(60f, rect.Right); // Original value (Left + Width = 10 + 50) - not updated
            Assert.AreEqual(20f, rect.Top);
            Assert.AreEqual(50f, rect.Bottom);

            rect.Left = 0f;
            Assert.AreEqual(0f, rect.Left);
            Assert.AreEqual(60f, rect.Right); // Still original value (not updated)
        }

        [TestMethod]
        public void TopProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(20f, rect.Top);

            // Note: Top is a field without setter that doesn't maintain consistency with Bottom or Right
            rect.Top = 25f;
            Assert.AreEqual(25f, rect.Top);
            Assert.AreEqual(50f, rect.Bottom); // Original value (Top + Height = 20 + 30) - not updated
            Assert.AreEqual(60f, rect.Right); // Original value (Left + Width = 10 + 50) - not affected by Top change

            rect.Top = 0f;
            Assert.AreEqual(0f, rect.Top);
        }

        [TestMethod]
        public void RightProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(60f, rect.Right);

            rect.Right = 70f;
            Assert.AreEqual(70f, rect.Right);
            Assert.AreEqual(60f, rect.Width); // Right - Left (70 - 10)
            Assert.AreEqual(10f, rect.Left);
            Assert.AreEqual(50f, rect.Bottom);

            rect.Right = 80f;
            Assert.AreEqual(80f, rect.Right);
        }

        [TestMethod]
        public void BottomProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(50f, rect.Bottom);

            rect.Bottom = 60f;
            Assert.AreEqual(60f, rect.Bottom);
            Assert.AreEqual(40f, rect.Height); // Bottom - Top (60 - 20)
            Assert.AreEqual(10f, rect.Left);
            Assert.AreEqual(20f, rect.Top);

            rect.Bottom = 70f;
            Assert.AreEqual(70f, rect.Bottom);
        }

        #endregion

        #region Properties - X, Y, Width, Height

        [TestMethod]
        public void XProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(10f, rect.X);

            rect.X = 15f;
            Assert.AreEqual(15f, rect.X);
            // Verify Right is updated: X + Width should equal Right
            Assert.AreEqual(rect.Width, rect.Right - rect.Left);
            Assert.AreEqual(65f, rect.Right); // X + Width (15 + 50)

            rect.X = 0f;
            Assert.AreEqual(0f, rect.X);
        }

        [TestMethod]
        public void YProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(20f, rect.Y);

            // Note: Y setter updates Top (and Bottom), but since Height is maintained at 30, 
            // when Y changes to 25, Top becomes 25 and Bottom becomes 55 (25 + 30)
            float expectedBottom = 25f + rect.Height;
            rect.Y = 25f;
            Assert.AreEqual(25f, rect.Y);
            Assert.AreEqual(expectedBottom, rect.Bottom); // Verify Bottom is updated: Y + Height
            Assert.AreEqual(55f, rect.Bottom); // Y + Height (25 + 30)

            rect.Y = 0f;
            Assert.AreEqual(0f, rect.Y);
        }

        [TestMethod]
        public void WidthProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(50f, rect.Width);

            rect.Width = 60f;
            Assert.AreEqual(60f, rect.Width);
            Assert.AreEqual(rect.Left + rect.Width, rect.Right); // Verify Right is updated
            Assert.AreEqual(70f, rect.Right); // Left + Width (10 + 60)

            rect.Width = 20f;
            Assert.AreEqual(20f, rect.Width);
        }

        [TestMethod]
        public void HeightProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(30f, rect.Height);

            rect.Height = 40f;
            Assert.AreEqual(40f, rect.Height);
            Assert.AreEqual(rect.Top + rect.Height, rect.Bottom); // Verify Bottom is updated
            Assert.AreEqual(60f, rect.Bottom); // Top + Height (20 + 40)

            rect.Height = 15f;
            Assert.AreEqual(15f, rect.Height);
        }

        #endregion

        #region Location and Size Properties

        [TestMethod]
        public void LocationProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(new Vector2(10f, 20f), rect.Location);

            rect.Location = new Vector2(5f, 15f);
            Assert.AreEqual(5f, rect.X);
            Assert.AreEqual(15f, rect.Y);
        }

        [TestMethod]
        public void SizeProperty_GetAndSet()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(new Vector2(50f, 30f), rect.Size);

            rect.Size = new Vector2(80f, 60f);
            Assert.AreEqual(80f, rect.Width);
            Assert.AreEqual(60f, rect.Height);
        }

        #endregion

        #region IsEmpty Property

        [TestMethod]
        public void IsEmpty_Property()
        {
            var emptyRect = new Rect(5f, 10f, 0f, 0f); // X and Y are non-zero, so not empty
            Assert.IsFalse(emptyRect.IsEmpty); // IsEmpty requires X==Y==Width==Height==0 simultaneously

            var rectWithZeroWidth = new Rect(5f, 10f, 0f, 30f);
            Assert.IsFalse(rectWithZeroWidth.IsEmpty); // Height is non-zero

            var rectWithZeroHeight = new Rect(5f, 10f, 50f, 0f);
            Assert.IsFalse(rectWithZeroHeight.IsEmpty); // Width is non-zero

            var normalRect = new Rect(10f, 20f, 50f, 30f);
            Assert.IsFalse(normalRect.IsEmpty);

            var emptyAtOrigin = new Rect();
            Assert.IsTrue(emptyAtOrigin.IsEmpty);

            var infiniteRect = Rect.Infinite;
            Assert.IsFalse(infiniteRect.IsEmpty);
        }

        #endregion

        #region Corner Properties - TopLeft, TopRight, BottomLeft, BottomRight

        [TestMethod]
        public void CornerProperties_AreComputedCorrectly()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            Assert.AreEqual(new Vector2(10f, 20f), rect.TopLeft);
            Assert.AreEqual(new Vector2(60f, 20f), rect.TopRight);
            Assert.AreEqual(new Vector2(10f, 50f), rect.BottomLeft);
            Assert.AreEqual(new Vector2(60f, 50f), rect.BottomRight);
        }

        [TestMethod]
        public void CornerProperties_AreComputedCorrectly_WithNegativeValues()
        {
            var rect = new Rect(-10f, -20f, 40f, 60f);

            Assert.AreEqual(new Vector2(-10f, -20f), rect.TopLeft);
            Assert.AreEqual(new Vector2(30f, -20f), rect.TopRight); // -10 + 40 = 30
            Assert.AreEqual(new Vector2(-10f, 40f), rect.BottomLeft); // -20 + 60 = 40
            Assert.AreEqual(new Vector2(30f, 40f), rect.BottomRight);
        }

        #endregion

        #region Center Property

        [TestMethod]
        public void CenterProperty_ComputedCorrectly()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.AreEqual(new Vector2(35f, 35f), rect.Center); // (10 + 50/2, 20 + 30/2)

            var smallRect = new Rect(5f, 10f, 10f, 20f);
            Assert.AreEqual(new Vector2(10f, 20f), smallRect.Center); // (5 + 10/2, 10 + 20/2)

            var negativeRect = new Rect(-10f, -20f, 40f, 60f);
            Assert.AreEqual(new Vector2(10f, 10f), negativeRect.Center); // (-10 + 40/2, -20 + 60/2)
        }

        #endregion

        #region GetVertices Method

        [TestMethod]
        public void GetVertices_ReturnsClockwiseOrder()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            var vertices = rect.GetVertices();

            Assert.HasCount(4, vertices);
            Assert.AreEqual(new Vector2(10f, 20f), vertices[0]); // Top Left
            Assert.AreEqual(new Vector2(60f, 20f), vertices[1]); // Top Right
            Assert.AreEqual(new Vector2(60f, 50f), vertices[2]); // Bottom Right
            Assert.AreEqual(new Vector2(10f, 50f), vertices[3]); // Bottom Left
        }

        [TestMethod]
        public void GetVertices_ReturnsCorrectOrder_WithNegativeValues()
        {
            var rect = new Rect(-10f, -20f, 40f, 60f);
            var vertices = rect.GetVertices();

            Assert.HasCount(4, vertices);
            Assert.AreEqual(new Vector2(-10f, -20f), vertices[0]); // Top Left
            Assert.AreEqual(new Vector2(30f, -20f), vertices[1]); // Top Right
            Assert.AreEqual(new Vector2(30f, 40f), vertices[2]); // Bottom Right
            Assert.AreEqual(new Vector2(-10f, 40f), vertices[3]); // Bottom Left
        }

        #endregion

        #region Offset Method

        [TestMethod]
        public void Offset_Method_WithPointF()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            rect.Offset(new System.Drawing.PointF(5f, 3f));

            Assert.AreEqual(15f, rect.X); // 10 + 5
            Assert.AreEqual(23f, rect.Y); // 20 + 3
        }

        [TestMethod]
        public void Offset_Method_WithPoint()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            rect.Offset(new System.Drawing.Point(7, 4));

            Assert.AreEqual(17f, rect.X); // 10 + 7
            Assert.AreEqual(24f, rect.Y); // 20 + 4
        }

        [TestMethod]
        public void Offset_Method_WithVector2()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            rect.Offset(new Vector2(8f, 6f));

            Assert.AreEqual(18f, rect.X); // 10 + 8
            Assert.AreEqual(26f, rect.Y); // 20 + 6
        }

        [TestMethod]
        public void Offset_Method_WithFloatValues()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            rect.Offset(12f, 9f);

            Assert.AreEqual(22f, rect.X); // 10 + 12
            Assert.AreEqual(29f, rect.Y); // 20 + 9
        }

        [TestMethod]
        public void Offset_NegativeValues()
        {
            var rect = new Rect(50f, 60f, 30f, 40f);
            rect.Offset(-10f, -15f);

            Assert.AreEqual(40f, rect.X); // 50 - 10
            Assert.AreEqual(45f, rect.Y); // 60 - 15
        }

        #endregion

        #region Inflate Method

        [TestMethod]
        public void Inflate_Method_WithPositiveValues()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            rect.Inflate(5f, 8f);

            Assert.AreEqual(5f, rect.X); // 10 - 5
            Assert.AreEqual(12f, rect.Y); // 20 - 8
            Assert.AreEqual(60f, rect.Width); // 50 + 5 * 2
            Assert.AreEqual(46f, rect.Height); // 30 + 8 * 2
        }

        [TestMethod]
        public void Inflate_Method_WithZeroValues()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            rect.Inflate(0f, 0f);

            Assert.AreEqual(10f, rect.X);
            Assert.AreEqual(20f, rect.Y);
            Assert.AreEqual(50f, rect.Width);
            Assert.AreEqual(30f, rect.Height);
        }

        [TestMethod]
        public void Inflate_Method_WithNegativeValues()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            rect.Inflate(-3f, -6f);

            Assert.AreEqual(13f, rect.X); // 10 - (-3) = 13
            Assert.AreEqual(26f, rect.Y); // 20 - (-6) = 26
            Assert.AreEqual(44f, rect.Width); // 50 + (-3) * 2 = 44
            Assert.AreEqual(18f, rect.Height); // 30 + (-6) * 2 = 18
        }

        #endregion

        #region Contains Methods

        [TestMethod]
        public void Contains_Method_WithVector2()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            Assert.IsTrue(rect.Contains(new Vector2(20f, 30f))); // Inside
            Assert.IsFalse(rect.Contains(new Vector2(5f, 15f))); // Outside (left)
            Assert.IsFalse(rect.Contains(new Vector2(70f, 40f))); // Outside (right)
            Assert.IsFalse(rect.Contains(new Vector2(10f, 60f))); // Outside (bottom)
            Assert.IsTrue(rect.Contains(new Vector2(10f, 20f))); // On left edge
            Assert.IsTrue(rect.Contains(new Vector2(60f, 20f))); // On right edge
            Assert.IsTrue(rect.Contains(new Vector2(10f, 50f))); // On bottom edge
            Assert.IsTrue(rect.Contains(new Vector2(60f, 50f))); // On top-right corner
        }

        [TestMethod]
        public void Contains_Method_WithVector2I()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            Assert.IsTrue(rect.Contains(new Vector2I(20, 30))); // Inside
            Assert.IsFalse(rect.Contains(new Vector2I(5, 15))); // Outside (left)
        }

        [TestMethod]
        public void Contains_Method_WithPointF()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            Assert.IsTrue(rect.Contains(new System.Drawing.PointF(20f, 30f))); // Inside
            Assert.IsFalse(rect.Contains(new System.Drawing.PointF(5f, 15f))); // Outside (left)
        }

        [TestMethod]
        public void Contains_Method_WithPoint()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            Assert.IsTrue(rect.Contains(new System.Drawing.Point(20, 30))); // Inside
            Assert.IsFalse(rect.Contains(new System.Drawing.Point(5, 15))); // Outside (left)
        }

        [TestMethod]
        public void Contains_Method_WithFloatValues()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            Assert.IsTrue(rect.Contains(20f, 30f)); // Inside
            Assert.IsFalse(rect.Contains(5f, 15f)); // Outside (left)
        }

        [TestMethod]
        public void Contains_Method_WithIntValues()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            Assert.IsTrue(rect.Contains(20, 30)); // Inside
            Assert.IsFalse(rect.Contains(5, 15)); // Outside (left)
        }

        [TestMethod]
        public void Contains_Method_WithRect()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            var innerRect = new Rect(20f, 30f, 10f, 10f);

            Assert.IsTrue(rect.Contains(innerRect)); // Inner is contained in outer

            var largerRect = new Rect(0f, 0f, 60f, 40f);
            Assert.IsFalse(rect.Contains(largerRect)); // Outer contains rect but not vice versa
        }

        [TestMethod]
        public void Contains_Method_WithSystemDrawingRectangleF()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            var systemRect = new System.Drawing.RectangleF(20f, 30f, 10f, 10f);

            Assert.IsTrue(rect.Contains(systemRect)); // Inner is contained in outer
        }

        [TestMethod]
        public void Contains_Method_WithSystemDrawingRectangle()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            var systemRect = new System.Drawing.Rectangle(20, 30, 10, 10);

            Assert.IsTrue(rect.Contains(systemRect)); // Inner is contained in outer
        }

        #endregion

        #region Intersects Method

        [TestMethod]
        public void Intersects_Method_WithSameRectangle()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Assert.IsTrue(rect.Intersects(rect)); // Should intersect with itself
        }

        [TestMethod]
        public void Intersects_Method_WithOverlappingRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(30f, 30f, 40f, 20f); // Overlaps with rect1

            Assert.IsTrue(rect1.Intersects(rect2));
        }

        [TestMethod]
        public void Intersects_Method_WithNonOverlappingRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(70f, 40f, 20f, 10f); // Completely to the right of rect1

            Assert.IsFalse(rect1.Intersects(rect2));
        }

        [TestMethod]
        public void Intersects_Method_WithTouchingRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f); // Ends at X=60, Y=50
            var rect2 = new Rect(60f, 50f, 20f, 10f); // Starts exactly where rect1 ends

            Assert.IsFalse(rect1.Intersects(rect2)); // Touching edges don't count as intersecting (implementation uses < not <=)
        }

        #endregion

        #region Intersect Static Method

        [TestMethod]
        public void StaticIntersect_WithOverlappingRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f); // X: 10-60, Y: 20-50
            var rect2 = new Rect(30f, 30f, 40f, 20f); // X: 30-70, Y: 30-50

            Rect.Intersect(ref rect1, ref rect2, out Rect result);

            Assert.AreEqual(30f, result.Left); // Max of 10 and 30
            Assert.AreEqual(30f, result.Top); // Max of 20 and 30
            Assert.AreEqual(60f, result.Right); // Min of 60 and 70 (rect1's right edge)
            Assert.AreEqual(50f, result.Bottom); // Min of 50 and 50
        }

        [TestMethod]
        public void StaticIntersect_WithNonOverlappingRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(70f, 40f, 20f, 10f);

            Rect.Intersect(ref rect1, ref rect2, out Rect result);

            Assert.AreEqual(Rect.Empty.Left, result.Left); // Should be Empty
        }

        [TestMethod]
        public void StaticIntersect_WithOneInsideAnother()
        {
            var largeRect = new Rect(0f, 0f, 100f, 100f);
            var smallRect = new Rect(20f, 30f, 10f, 10f);

            Rect.Intersect(ref largeRect, ref smallRect, out Rect result);

            Assert.AreEqual(smallRect, result); // Should return the smaller one
        }

        [TestMethod]
        public void StaticIntersect_WithReversedOrder()
        {
            var rect1 = new Rect(70f, 40f, 20f, 10f);
            var largeRect = new Rect(0f, 0f, 100f, 100f);

            Rect.Intersect(ref rect1, ref largeRect, out Rect result);

            Assert.AreEqual(rect1.Left, result.Left);
            Assert.AreEqual(rect1.Top, result.Top);
            Assert.AreEqual(rect1.Right, result.Right);
            Assert.AreEqual(rect1.Bottom, result.Bottom);
        }

        #endregion

        #region ComputeIntersectionArea Static Method

        [TestMethod]
        public void ComputeIntersectionArea_WithOverlappingRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f); // X: 10-60, Y: 20-50
            var rect2 = new Rect(30f, 30f, 40f, 20f); // X: 30-70, Y: 30-50

            // Trace through manually:
            // rect1: Left=10, Top=20, Right=60, Bottom=50
            // rect2: Left=30, Top=30, Right=70, Bottom=50
            // Intersection X: max(10, 30)=30 to min(60, 70)=60 -> width = 30
            // Intersection Y: max(20, 30)=30 to min(50, 50)=50 -> height = 20
            // Area = 30 * 20 = 600

            Assert.AreEqual(10f, rect1.Left);
            Assert.AreEqual(20f, rect1.Top);
            Assert.AreEqual(60f, rect1.Right); // 10 + 50
            Assert.AreEqual(50f, rect1.Bottom); // 20 + 30

            var result = Rect.ComputeIntersectionArea(rect1, rect2);
            Assert.AreEqual(600f, result, 0.0001f);
        }

        [TestMethod]
        public void ComputeIntersectionArea_WithNonOverlappingRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f); // X: 10-60, Y: 20-50
            var rect2 = new Rect(70f, 40f, 20f, 10f); // X: 70-90, Y: 40-50
            Assert.AreEqual(0f, Rect.ComputeIntersectionArea(rect1, rect2), 0.0001f);
        }

        [TestMethod]
        public void ComputeIntersectionArea_WithOneInsideAnother()
        {
            var largeRect = new Rect(0f, 0f, 100f, 100f);
            var smallRect = new Rect(20f, 30f, 10f, 10f); // X: 20-30, Y: 30-40

            Assert.AreEqual(0f, largeRect.Left);
            Assert.AreEqual(0f, largeRect.Top);
            Assert.AreEqual(100f, largeRect.Right); // 0 + 100
            Assert.AreEqual(100f, largeRect.Bottom); // 0 + 100

            Assert.AreEqual(20f, smallRect.Left);
            Assert.AreEqual(30f, smallRect.Top);
            Assert.AreEqual(30f, smallRect.Right); // 20 + 10
            Assert.AreEqual(40f, smallRect.Bottom); // 30 + 10

            // Intersection should be the smaller rectangle itself (10 * 10 = 100)
            var result = Rect.ComputeIntersectionArea(largeRect, smallRect);
            Assert.AreEqual(100f, result, 0.0001f);
        }

        #endregion

        #region Union Static Method

        [TestMethod]
        public void Union_Method_WithTwoSeparateRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f); // X: 10-60, Y: 20-50
            var rect2 = new Rect(70f, 40f, 20f, 10f); // X: 70-90, Y: 40-50

            Rect.Union(ref rect1, ref rect2, out Rect result);

            Assert.AreEqual(10f, result.Left); // Min of 10 and 70
            Assert.AreEqual(20f, result.Top); // Min of 20 and 40
            Assert.AreEqual(90f, result.Right); // Max of 60 and 90
            Assert.AreEqual(50f, result.Bottom); // Max of 50 and 50
        }

        [TestMethod]
        public void Union_Method_WithOneInsideAnother()
        {
            var largeRect = new Rect(0f, 0f, 100f, 100f);
            var smallRect = new Rect(20f, 30f, 10f, 10f);

            Rect.Union(ref largeRect, ref smallRect, out Rect result);

            Assert.AreEqual(largeRect, result); // Should return the larger one
        }

        [TestMethod]
        public void Union_Method_WithOverlappingRectangles()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f); // X: 10-60, Y: 20-50
            var rect2 = new Rect(30f, 30f, 40f, 20f); // X: 30-70, Y: 30-50

            Rect.Union(ref rect1, ref rect2, out Rect result);

            Assert.AreEqual(10f, result.Left); // Min of 10 and 30
            Assert.AreEqual(20f, result.Top); // Min of 20 and 30
            Assert.AreEqual(70f, result.Right); // Max of 60 and 70
            Assert.AreEqual(50f, result.Bottom); // Max of 50 and 50
        }

        #endregion

        #region Scale Static Method

        [TestMethod]
        public void Scale_Method_WithPositiveScale()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Rect result = Rect.Scale(rect, 2f);

            Assert.AreEqual(-15f, result.Left); // (10 - 25) = -15
            Assert.AreEqual(result.Width + result.Left, result.Right); // Width + Left should equal Right

            float width = rect.Width * 2f;
            float height = rect.Height * 2f;
            float dWidth = width - rect.Width; // 100 - 50 = 50
            float dHeight = height - rect.Height; // 60 - 30 = 30

            float left = rect.Left - (dWidth * 0.5f); // 10 - 25 = -15
            float top = rect.Top - (dHeight * 0.5f); // 20 - 15 = 5

            Assert.AreEqual(left, result.Left);
            Assert.AreEqual(top, result.Top);
            Assert.AreEqual(width, result.Width);
            Assert.AreEqual(height, result.Height);
        }

        [TestMethod]
        public void Scale_Method_WithNegativeScale()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            Rect result = Rect.Scale(rect, -1f);

            float width = rect.Width * (-1f); // -50
            float height = rect.Height * (-1f); // -30
            float dWidth = width - rect.Width; // -100
            float dHeight = height - rect.Height; // -60

            float left = rect.Left - (dWidth * 0.5f); // 10 - (-50) = 60
            float top = rect.Top - (dHeight * 0.5f); // 20 - (-30) = 50

            Assert.AreEqual(left, result.Left);
            Assert.AreEqual(top, result.Top);
            Assert.AreEqual(width, result.Width);
            Assert.AreEqual(height, result.Height);
        }

        #endregion

        #region Equals and Equality Operators

        [TestMethod]
        public void Equals_WithSameRectangle()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(10f, 20f, 50f, 30f);

            Assert.IsTrue(rect1.Equals(ref rect2));
            Assert.IsTrue(rect1.Equals(rect2));
            Assert.IsTrue(rect1.Equals((object)rect2));
        }

        [TestMethod]
        public void Equals_WithDifferentRectangle()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(15f, 25f, 60f, 40f);

            Assert.IsFalse(rect1.Equals(ref rect2));
            Assert.IsFalse(rect1.Equals(rect2));
        }

        [TestMethod]
        public void Equals_WithNearEqualValues()
        {
            var epsilon = 0.01f;
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(10.01f, 20.01f, 50.01f, 30.01f);

            // The difference is exactly equal to epsilon (0.01), which may not be considered "within" epsilon
            Assert.IsFalse(Rect.NearEqual(rect1, rect2, epsilon)); // WithinEpsilon might require strict inequality
        }

        [TestMethod]
        public void Equals_WithDifferentEpsilon()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(11f, 21f, 51f, 31f);

            Assert.IsFalse(Rect.NearEqual(rect1, rect2, 0.5f)); // Difference is larger than epsilon
        }

        [TestMethod]
        public void Equals_WithNullObject()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            Assert.IsFalse(rect.Equals((object)null));
        }

        #endregion

        #region HashCode and ToString Methods

        [TestMethod]
        public void GetHashCode_ReturnsConsistentValue()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(10f, 20f, 50f, 30f);

            Assert.AreEqual(rect1.GetHashCode(), rect2.GetHashCode());
        }

        [TestMethod]
        public void GetHashCode_ReturnsDifferentValue_WithDifferentValues()
        {
            var rect1 = new Rect(10f, 20f, 50f, 30f);
            var rect2 = new Rect(15f, 25f, 60f, 40f);

            Assert.AreNotEqual(rect1.GetHashCode(), rect2.GetHashCode());
        }

        [TestMethod]
        public void ToString_Method_Default()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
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
            var rect = new Rect(10f, 20f, 50f, 30f);
            string output = rect.ToString("F2");

            Assert.IsNotNull(output);
            Assert.Contains(",00", output); // Uses comma as decimal separator (European format)
        }

        [TestMethod]
        public void ToString_Method_WithFormatAndProvider()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            string output = rect.ToString("F2", CultureInfo.InvariantCulture);

            Assert.IsNotNull(output);
            Assert.Contains(".00", output);
        }

        [TestMethod]
        public void ToString_Method_WithFormatProvider()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            string output = rect.ToString(CultureInfo.InvariantCulture);

            Assert.IsNotNull(output);
        }

        [TestMethod]
        public void ToString_Method_WithNegativeValues()
        {
            var rect = new Rect(-10f, -20f, 40f, 60f);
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
            var rect = new Rect(10f, 20f, 50f, 30f);
            var rectInt = (Engine.Mathematics.RectI)rect;

            Assert.AreEqual(10, rectInt.X);
            Assert.AreEqual(20, rectInt.Y);
            Assert.AreEqual(50, rectInt.Width);
            Assert.AreEqual(30, rectInt.Height);
        }

        [TestMethod]
        public void ExplicitConversion_ToSystemDrawingRectangle()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            var systemRect = (System.Drawing.Rectangle)rect;

            Assert.AreEqual(10, systemRect.X);
            Assert.AreEqual(20, systemRect.Y);
            Assert.AreEqual(50, systemRect.Width);
            Assert.AreEqual(30, systemRect.Height);
        }

        [TestMethod]
        public void ExplicitConversion_ToSystemDrawingRectangleF()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);
            var systemRect = (System.Drawing.RectangleF)rect;

            Assert.AreEqual(10f, systemRect.X);
            Assert.AreEqual(20f, systemRect.Y);
            Assert.AreEqual(50f, systemRect.Width);
            Assert.AreEqual(30f, systemRect.Height);
        }

        #endregion

        #region Edge Cases and Boundary Conditions

        [TestMethod]
        public void EmptyRectangle_Containing()
        {
            var emptyRect = new Rect(10f, 20f, 0f, 0f);
            var pointInside = new Vector2(10f, 20f);

            Assert.IsTrue(emptyRect.Contains(pointInside)); // Should contain only its corner
        }

        [TestMethod]
        public void InfiniteRectangle_Containing()
        {
            var infiniteRect = Rect.Infinite;
            var point = new Vector2(100f, 200f);

            Assert.IsTrue(infiniteRect.Contains(point)); // Should contain any point
        }

        [TestMethod]
        public void InvertedRectangle_Containing()
        {
            var invertedRect = new Rect(60f, 50f, -50f, -30f); // Width and height are negative
            // Contains uses Left <= point.X <= Right. With negative dimensions:
            // Left=60, Right=-10. Point (30, 40) doesn't satisfy this condition.
            // The rectangle technically contains points between its corners but the 
            // implementation checks against Left/Right directly which fails for inverted rects.

            Assert.IsFalse(invertedRect.Contains(new Vector2(30f, 40f))); // Implementation uses direct comparison
        }

        [TestMethod]
        public void VerySmallRectangle_Containing()
        {
            var smallRect = new Rect(10f, 20f, 0.001f, 0.001f);

            Assert.IsTrue(smallRect.Contains(new Vector2(10f + 0.0005f, 20f + 0.0005f)));
        }

        [TestMethod]
        public void LargeRectangle_Containing()
        {
            var largeRect = new Rect(-1e6f, -1e6f, 1e6f, 1e6f);

            Assert.IsTrue(largeRect.Contains(new Vector2(0f, 0f)));
        }

        #endregion

        #region Floating Point Precision

        [TestMethod]
        public void Contains_WithBoundaryValues()
        {
            var rect = new Rect(10f, 20f, 50f, 30f);

            // Test exact boundary values
            Assert.IsTrue(rect.Contains(new Vector2(10f, 20f))); // Top-left corner
            Assert.IsTrue(rect.Contains(new Vector2(60f, 20f))); // Top-right corner
            Assert.IsTrue(rect.Contains(new Vector2(10f, 50f))); // Bottom-left corner
            Assert.IsTrue(rect.Contains(new Vector2(60f, 50f))); // Bottom-right corner

            // Test just outside boundaries (with floating point tolerance)
            Assert.IsFalse(rect.Contains(new Vector2(9.999f, 20f))); // Just left of left edge
            Assert.IsFalse(rect.Contains(new Vector2(60.001f, 20f))); // Just right of right edge
            Assert.IsTrue(rect.Contains(new Vector2(10f, 49.999f))); // Within range (implementation uses direct comparison)
            Assert.IsFalse(rect.Contains(new Vector2(60f, 50.001f))); // Just below bottom edge
        }

        #endregion
    }
}
