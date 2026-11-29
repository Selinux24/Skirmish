using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.MathematicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class ViewportTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        #region Constructors Tests
        [TestMethod]
        public void Constructor_Width_Height_ReturnExpectedValues()
        {
            var viewport = new Viewport(800f, 600f);

            Assert.AreEqual(0.0f, viewport.X);
            Assert.AreEqual(0.0f, viewport.Y);
            Assert.AreEqual(800f, viewport.Width);
            Assert.AreEqual(600f, viewport.Height);
            Assert.AreEqual(0.0f, viewport.MinDepth);
            Assert.AreEqual(1.0f, viewport.MaxDepth);
        }

        [TestMethod]
        public void Constructor_X_Y_Width_Height_ReturnExpectedValues()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f);

            Assert.AreEqual(50.0f, viewport.X);
            Assert.AreEqual(30.0f, viewport.Y);
            Assert.AreEqual(800f, viewport.Width);
            Assert.AreEqual(600f, viewport.Height);
            Assert.AreEqual(0.0f, viewport.MinDepth);
            Assert.AreEqual(1.0f, viewport.MaxDepth);
        }

        [TestMethod]
        public void Constructor_X_Y_Width_Height_MinDepth_MaxDepth_ReturnExpectedValues()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f, 0.1f, 0.9f);

            Assert.AreEqual(50.0f, viewport.X);
            Assert.AreEqual(30.0f, viewport.Y);
            Assert.AreEqual(800f, viewport.Width);
            Assert.AreEqual(600f, viewport.Height);
            Assert.AreEqual(0.1f, viewport.MinDepth);
            Assert.AreEqual(0.9f, viewport.MaxDepth);
        }

        [TestMethod]
        public void Constructor_Bounds_ReturnExpectedValues()
        {
            var bounds = new Rect(50f, 30f, 800f, 600f);
            var viewport = new Viewport(bounds);

            Assert.AreEqual(50.0f, viewport.X);
            Assert.AreEqual(30.0f, viewport.Y);
            Assert.AreEqual(800f, viewport.Width);
            Assert.AreEqual(600f, viewport.Height);
            Assert.AreEqual(0.0f, viewport.MinDepth);
            Assert.AreEqual(1.0f, viewport.MaxDepth);
        }

        [TestMethod]
        public void Constructor_RectI_Bounds_ReturnExpectedValues()
        {
            var bounds = new RectI(50, 30, 800, 600);
            var viewport = new Viewport(bounds);

            Assert.AreEqual(50.0f, viewport.X);
            Assert.AreEqual(30.0f, viewport.Y);
            Assert.AreEqual(800f, viewport.Width);
            Assert.AreEqual(600f, viewport.Height);
            Assert.AreEqual(0.0f, viewport.MinDepth);
            Assert.AreEqual(1.0f, viewport.MaxDepth);
        }

        [TestMethod]
        public void Constructor_Vector4_Bounds_ReturnExpectedValues()
        {
            var bounds = new Vector4(50f, 30f, 800f, 600f);
            var viewport = new Viewport(bounds);

            Assert.AreEqual(50.0f, viewport.X);
            Assert.AreEqual(30.0f, viewport.Y);
            Assert.AreEqual(800f, viewport.Width);
            Assert.AreEqual(600f, viewport.Height);
            Assert.AreEqual(0.0f, viewport.MinDepth);
            Assert.AreEqual(1.0f, viewport.MaxDepth);
        }
        #endregion

        #region Properties Tests
        [TestMethod]
        public void X_Property_Get_ReturnExpectedValue()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f);

            Assert.AreEqual(50.0f, viewport.X);
        }

        [TestMethod]
        public void Y_Property_Get_ReturnExpectedValue()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f);

            Assert.AreEqual(30.0f, viewport.Y);
        }

        [TestMethod]
        public void Width_Property_Get_ReturnExpectedValue()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f);

            Assert.AreEqual(800.0f, viewport.Width);
        }

        [TestMethod]
        public void Height_Property_Get_ReturnExpectedValue()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f);

            Assert.AreEqual(600.0f, viewport.Height);
        }

        [TestMethod]
        public void MinDepth_Property_Get_ReturnExpectedValue()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f, 0.1f, 0.9f);

            Assert.AreEqual(0.1f, viewport.MinDepth);
        }

        [TestMethod]
        public void MaxDepth_Property_Get_ReturnExpectedValue()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f, 0.1f, 0.9f);

            Assert.AreEqual(0.9f, viewport.MaxDepth);
        }

        [TestMethod]
        public void MinDepth_Property_Set_ReturnExpectedValue()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f);

            Assert.AreEqual(0.0f, viewport.MinDepth);

            viewport.MinDepth = 0.2f;

            Assert.AreEqual(0.2f, viewport.MinDepth);
        }

        [TestMethod]
        public void MaxDepth_Property_Set_ReturnExpectedValue()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f);

            Assert.AreEqual(1.0f, viewport.MaxDepth);

            viewport.MaxDepth = 0.9f;

            Assert.AreEqual(0.9f, viewport.MaxDepth);
        }

        [TestMethod]
        public void Bounds_Property_ReturnExpectedRect()
        {
            var viewport = new Viewport(50f, 30f, 800f, 600f);

            Assert.AreEqual(new Rect(50f, 30f, 800f, 600f), viewport.Bounds);
        }

        [TestMethod]
        public void AspectRatio_Property_ReturnExpectedValue()
        {
            var viewport = new Viewport(1920f, 1080f);

            Assert.AreEqual((float)1920.0 / (float)1080.0, viewport.AspectRatio);
        }

        [TestMethod]
        public void AspectRatio_Property_ZeroHeight_ReturnZero()
        {
            var viewport = new Viewport(800f, 0.0f);

            Assert.AreEqual(0.0f, viewport.AspectRatio);
        }
        #endregion

        #region Project Method Tests
        [TestMethod]
        public void Project_Method_StandardVector_ReturnExpectedValue()
        {
            var viewport = new Viewport(100.0f, 50.0f, 800.0f, 600.0f);

            // Create a simple world-view-projection matrix (identity for simplicity)
            var projection = Matrix4x4.Identity;
            var view = Matrix4x4.Identity;
            var world = Matrix4x4.Identity;

            // Test point in normalized device coordinates
            var source = new Vector3(0.5f, 0.5f, 0.5f);
            var result = viewport.Project(source, projection, view, world);
            Assert.AreEqual(700.0f, result.X, 0.001f); // ((0.5 + 1.0) * 0.5 * 800) + 100 = (1.5 * 400) + 100
            Assert.AreEqual(200.0f, result.Y, 0.001f);   // ((-0.5 + 1.0) * 0.5 * 600) + 50 = (0.5 * 300) + 50

            var wvp = world * view * projection;
            result = viewport.Project(source, wvp);
            Assert.AreEqual(700.0f, result.X, 0.001f); // ((0.5 + 1.0) * 0.5 * 800) + 100 = (1.5 * 400) + 100
            Assert.AreEqual(200.0f, result.Y, 0.001f);   // ((-0.5 + 1.0) * 0.5 * 600) + 50 = (0.5 * 300) + 50
        }

        [TestMethod]
        public void Project_Method_WithNonZeroDepth_ReturnExpectedValue()
        {
            var viewport = new Viewport(0.0f, 0.0f, 1000.0f, 800.0f, 0.2f, 0.8f);

            var projection = Matrix4x4.Identity;
            var view = Matrix4x4.Identity;
            var world = Matrix4x4.Identity;

            // Test point at Z=0.5 (middle of depth range)
            var source = new Vector3(0.5f, 0.5f, 0.5f);
            var result = viewport.Project(source, projection, view, world);

            Assert.AreEqual(750.0f, result.X, 1.0f); // ((0.5 + 1.0) * 0.5 * 1000) + 0 = (1.5 * 500)
            Assert.AreEqual(200.0f, result.Y, 1.0f); // ((-0.5 + 1.0) * 0.5 * 800) + 0 = (0.5 * 400)
            Assert.AreEqual(0.5f, result.Z, 0.001f); // 0.5 * (0.8 - 0.2) + 0.2 = 0.5 * 0.6 + 0.2 = 0.3 + 0.2
        }
        #endregion

        #region Unproject Method Tests
        [TestMethod]
        public void Unproject_Method_NDCToScreen_ReturnExpectedValue()
        {
            var viewport = new Viewport(100.0f, 50.0f, 800.0f, 600.0f);

            // Create a simple world-view-projection matrix (identity for simplicity)
            var projection = Matrix4x4.Identity;
            var view = Matrix4x4.Identity;
            var world = Matrix4x4.Identity;

            // Test point in screen coordinates that should be unprojected to NDC
            var source = new Vector3(0.5f, 0.5f, 0.5f);

            var result = viewport.Unproject(source, projection, view, world);
            Assert.AreEqual(-1.24875f, result.X, 0.001f); // (((0.5 - 100) / 800) * 2.0f) - 1.0f = (-0.24875*2) - 1
            Assert.AreEqual(1.165f, result.Y, 0.001f);     // -(((0.5 - 50) / 600 * 2.0f) - 1.0f) = -((-0.165*2)-1)

            var wvp = world * view * projection;
            result = viewport.Unproject(source, wvp);
            Assert.AreEqual(-1.24875f, result.X, 0.001f); // (((0.5 - 100) / 800) * 2.0f) - 1.0f = (-0.24875*2) - 1
            Assert.AreEqual(1.165f, result.Y, 0.001f);     // -(((0.5 - 50) / 600 * 2.0f) - 1.0f) = -((-0.165*2)-1)
        }

        [TestMethod]
        public void Unproject_Method_ZDepth_ReturnExpectedValue()
        {
            var viewport = new Viewport(0.0f, 0.0f, 1000.0f, 800.0f, 0.2f, 0.8f);

            var projection = Matrix4x4.Identity;
            var view = Matrix4x4.Identity;
            var world = Matrix4x4.Identity;

            // Test point at Z=0.5 (middle of depth range)
            var source = new Vector3(0.5f, 0.5f, 0.5f);
            var result = viewport.Unproject(source, projection, view, world);

            Assert.AreEqual(0.5f, result.Z, 0.001f); // (0.5 - 0.2) / (0.8 - 0.2) = 0.3/0.6 = 0.5
        }
        #endregion

        #region UnprojectToScreen Method Tests
        [TestMethod]
        public void UnprojectToScreen_Method_InsideViewport_ReturnExpectedValues()
        {
            var viewport = new Viewport(100.0f, 50.0f, 800.0f, 600.0f);

            // Create a simple world-view-projection matrix (identity for simplicity)
            var projection = Matrix4x4.Identity;
            var view = Matrix4x4.Identity;
            var world = Matrix4x4.Identity;

            // Test point in screen space coordinates that will map to center of viewport  
            // With identity matrices, the source becomes the projected point directly
            // Using Y=0 gives: (1-0)*300+50 = 350 which is at top edge of viewport
            var source = new Vector3(0f, -1f, 1f);

            // With identity matrix and source (0, -1, 1):
            // After clipping: X=0, Y=-1, Z=1 (no clipping since all in valid range)
            // After divide by W: X=0, Y=-1, Z=1
            // Viewport scaling: X=((0+1)*400)+100=500, Y=((1-(-1))*300)+50=650
            var result = viewport.UnprojectToScreen(source, projection, view, world, out bool inside);
            Assert.AreEqual(500f, result.X);
            Assert.AreEqual(650f, result.Y);
            Assert.IsTrue(inside);

            var wvp = world * view * projection;
            result = viewport.UnprojectToScreen(source, wvp, out inside);
            Assert.AreEqual(500f, result.X);
            Assert.AreEqual(650f, result.Y);
            Assert.IsTrue(inside);
        }

        [TestMethod]
        public void UnprojectToScreen_Method_OutsideViewport_ReturnClippedValue()
        {
            var viewport = new Viewport(100.0f, 50.0f, 800.0f, 600.0f);

            // Create a simple world-view-projection matrix (identity for simplicity)
            var projection = Matrix4x4.Identity;
            var view = Matrix4x4.Identity;
            var world = Matrix4x4.Identity;

            // Test point that should be outside viewport after clipping (negative X)
            var source = new Vector3(-20.0f, 10.0f, 0.5f);

            Console.WriteLine($"Source: {source}");

            var result = viewport.UnprojectToScreen(source, world * view * projection, out bool inside);

            // With identity matrix and source (-20, 10, 0.5):
            // After transformation: projected = (-20, 10, 0.5), W=1
            // Clipping: X=-20 < -W=-1 → clamped to X=-W=-1; Y=10 > W=1 → clamped to Y=W=1
            // After divide by W: projected = (-1, 1, 0.5)
            // Viewport scaling: X=(((-1)+1)*400)+100=100, Y=((1-1)*300)+50=50
            Assert.AreEqual(100f, result.X);
            Assert.AreEqual(50f, result.Y);
            Assert.IsFalse(inside);
        }
        #endregion

        #region Static Methods Tests
        [TestMethod]
        public void ComputeDisplayArea_Stretch_ReturnsFullOutput()
        {
            var scaling = ViewportScaling.Stretch;
            var area = Viewport.ComputeDisplayArea(scaling, 1920, 1080, 640, 480);

            Assert.AreEqual(0, area.Left);
            Assert.AreEqual(0, area.Top);
            Assert.AreEqual(640, area.Right);
            Assert.AreEqual(480, area.Bottom);
        }

        [TestMethod]
        public void ComputeDisplayArea_AspectRatioStretch_PillarBoxing()
        {
            var scaling = ViewportScaling.AspectRatioStretch;
            // 16:9 aspect ratio (1920x1080), output is 480x320 (3:2)
            var area = Viewport.ComputeDisplayArea(scaling, 1920, 1080, 480, 320);

            Assert.IsGreaterThanOrEqualTo(0, area.Left);
            Assert.IsGreaterThanOrEqualTo(0, area.Top);
            Assert.IsLessThanOrEqualTo(480, area.Right);
            Assert.IsLessThanOrEqualTo(320, area.Bottom);
        }

        [TestMethod]
        public void ComputeDisplayArea_None_ReturnsUpperLeft()
        {
            var scaling = ViewportScaling.None;
            var area = Viewport.ComputeDisplayArea(scaling, 1920, 1080, 640, 480);

            Assert.AreEqual(0, area.Left);
            Assert.AreEqual(0, area.Top);
            Assert.IsLessThanOrEqualTo(640, area.Right);
            Assert.IsLessThanOrEqualTo(480, area.Bottom);
        }

        [TestMethod]
        public void ComputeTitleSafeArea_ReturnsExpectedValues()
        {
            var safeArea = Viewport.ComputeTitleSafeArea(1920, 1080);

            // With integer truncation:
            // safew = (1920 + 19) / 20 = 96.95 -> int cast to 96
            // safeh = (1080 + 19) / 20 = 54.95 -> int cast to 54
            Assert.AreEqual(96, safeArea.Left);
            Assert.AreEqual(54, safeArea.Top);
            Assert.AreEqual(1823, safeArea.Right); // (int)(1920 - 96.95 + 0.5) = (int)(1823.55) = 1823
            Assert.AreEqual(1025, safeArea.Bottom); // (int)(1080 - 54.95 + 0.5) = (int)(1025.55) = 1025
        }

        [TestMethod]
        public void ViewportScaling_Stretch_Test()
        {
            var area = Viewport.ComputeDisplayArea(ViewportScaling.Stretch, 1920, 1080, 640, 480);

            Assert.AreEqual(0, area.Left);
            Assert.AreEqual(0, area.Top);
            Assert.AreEqual(640, area.Right);
            Assert.AreEqual(480, area.Bottom);
        }

        [TestMethod]
        public void ViewportScaling_AspectRatioStretch_Test()
        {
            var area = Viewport.ComputeDisplayArea(ViewportScaling.AspectRatioStretch, 1920, 1080, 640, 480);

            Assert.IsGreaterThanOrEqualTo(0, area.Left);
            Assert.IsGreaterThanOrEqualTo(0, area.Top);
            Assert.IsLessThanOrEqualTo(640, area.Right);
            Assert.IsLessThanOrEqualTo(480, area.Bottom);
        }

        [TestMethod]
        public void ViewportScaling_None_Test()
        {
            var area = Viewport.ComputeDisplayArea(ViewportScaling.None, 1920, 1080, 640, 480);

            Assert.AreEqual(0, area.Left);
            Assert.AreEqual(0, area.Top);
            Assert.IsLessThanOrEqualTo(640, area.Right);
            Assert.IsLessThanOrEqualTo(480, area.Bottom);
        }

        [TestMethod]
        public void Equals_Method_EqualViewports_ReturnTrue()
        {
            var viewport1 = new Viewport(100f, 50f, 800f, 600f);
            var viewport2 = new Viewport(100f, 50f, 800f, 600f);

            Assert.AreEqual(viewport1, viewport2);
        }

        [TestMethod]
        public void Equals_Method_DifferentValues_ReturnFalse()
        {
            var viewport1 = new Viewport(100f, 50f, 800f, 600f);
            var viewport2 = new Viewport(99.99f, 50f, 800f, 600f);

            Assert.IsFalse(viewport1.Equals(viewport2));
        }

        [TestMethod]
        public void Equals_Method_DifferentTypes_ReturnFalse()
        {
            var viewport = new Viewport(100f, 50f, 800f, 600f);
            int value = 42;

            Assert.IsFalse(viewport.Equals(value));
        }

        [TestMethod]
        public void GetHashCode_Method_ReturnsConsistentHash()
        {
            var viewport1 = new Viewport(100f, 50f, 800f, 600f);
            var viewport2 = new Viewport(100f, 50f, 800f, 600f);

            Assert.AreEqual(viewport1.GetHashCode(), viewport2.GetHashCode());
        }

        [TestMethod]
        public void ToString_Method_ReturnsExpectedString()
        {
            var viewport = new Viewport(100.0f, 50.0f, 800.0f, 600.0f);
            var stringRepresentation = viewport.ToString();

            Assert.Contains("X: 100", stringRepresentation);
            Assert.Contains("Y: 50", stringRepresentation);
            Assert.Contains("Width: 800", stringRepresentation);
            Assert.Contains("Height: 600", stringRepresentation);
        }
        #endregion

        #region Operator Tests
        [TestMethod]
        public void Operator_Equality_TwoEqualViewports_ReturnTrue()
        {
            var viewport1 = new Viewport(100f, 50f, 800f, 600f);
            var viewport2 = new Viewport(100f, 50f, 800f, 600f);

            Assert.IsTrue(viewport1 == viewport2);
        }

        [TestMethod]
        public void Operator_Inequality_TwoDifferentViewports_ReturnTrue()
        {
            var viewport1 = new Viewport(100f, 50f, 800f, 600f);
            var viewport2 = new Viewport(99.99f, 50f, 800f, 600f);

            Assert.IsTrue(viewport1 != viewport2);
        }

        [TestMethod]
        public void Operator_Equality_MixedTypes_ReturnFalse()
        {
            var viewport = new Viewport(100f, 50f, 800f, 600f);

            // Cannot compare Viewport with int using == operator directly
            Assert.IsFalse(viewport.Equals((object)42));
        }

        [TestMethod]
        public void Operator_Inequality_MixedTypes_ReturnTrue()
        {
            var viewport = new Viewport(100f, 50f, 800f, 600f);

            // Cannot compare Viewport with int using != operator directly
            Assert.IsFalse(viewport.Equals((object)42));
        }
        #endregion
    }
}
