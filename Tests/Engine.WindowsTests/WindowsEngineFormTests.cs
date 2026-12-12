using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsEngineForm render form
    /// </summary>
    /// <remarks>
    /// The form is instantiated without being shown so its constructor defaults, size
    /// bookkeeping (UpdateSizes), border style selection, screen/render geometry helpers
    /// and the event/message handlers can be exercised deterministically through
    /// reflection without creating a window handle or real UI interaction.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsEngineFormTests
    {
        public TestContext TestContext { get; set; }

        const BindingFlags NonPublic = BindingFlags.NonPublic | BindingFlags.Instance;

        static WindowsEngineForm form;

        [TestInitialize]
        public void SetupTest()
        {
            form = new WindowsEngineForm("Test form");
        }

        [TestCleanup]
        public void CleanupTest()
        {
            form?.Dispose();
            form = null;
            ResetWindowsCursor();
        }

        //Initialize registers a UI marshal on the shared static WindowsCursor state, which
        //WindowsCursorTests asserts against, so it is cleared here to keep the parallel
        //classes from observing each other's cursor state
        static void ResetWindowsCursor()
        {
            var type = typeof(WindowsCursor);

            type.GetField("uiMarshal", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);
            type.GetField("uiThreadId", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, -1);
        }

        static object Invoke(string name, params object[] args)
        {
            var method = typeof(WindowsEngineForm).GetMethod(name, NonPublic);

            Assert.IsNotNull(method, "WindowsEngineForm method not found: " + name);

            return method.Invoke(form, args);
        }

        static object GetField(string name)
        {
            var field = typeof(WindowsEngineForm).GetField(name, NonPublic);

            Assert.IsNotNull(field, "WindowsEngineForm field not found: " + name);

            return field.GetValue(form);
        }

        static void SetField(string name, object value)
        {
            var field = typeof(WindowsEngineForm).GetField(name, NonPublic);

            Assert.IsNotNull(field, "WindowsEngineForm field not found: " + name);

            field.SetValue(form, value);
        }

        static void SetProperty(string name, object value)
        {
            var property = typeof(WindowsEngineForm).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

            Assert.IsNotNull(property, "WindowsEngineForm property not found: " + name);

            property.SetValue(form, value);
        }

        [TestMethod]
        public void Constructor_ShouldInitializeDefaults()
        {
            Assert.AreEqual("Test form", form.Name);
            Assert.AreEqual("Test form", form.Text);
            Assert.IsTrue(form.AllowUserResizing);
            Assert.IsTrue(form.MaximizeBox);
            Assert.AreEqual(new Size(800, 600), form.ClientSize);
            Assert.IsTrue((bool)GetField("initialized"));
        }

        [TestMethod]
        public void AllowUserResizing_ShouldToggleBorderStyleAndMaximizeBox()
        {
            form.AllowUserResizing = false;

            Assert.IsFalse(form.AllowUserResizing);
            Assert.IsFalse(form.MaximizeBox);
            Assert.AreEqual(FormBorderStyle.FixedSingle, form.FormBorderStyle);

            form.AllowUserResizing = true;

            Assert.IsTrue(form.AllowUserResizing);
            Assert.IsTrue(form.MaximizeBox);
            Assert.AreEqual(FormBorderStyle.Sizable, form.FormBorderStyle);
        }

        [TestMethod]
        public void GetFormBorderStyle_ShouldBeNoneWhenFullscreen()
        {
            form.IsFullscreen = true;

            Assert.AreEqual(FormBorderStyle.None, (FormBorderStyle)Invoke("GetFormBorderStyle"));
        }

        [TestMethod]
        public void UpdateSizes_Windowed_ShouldUseClientSize()
        {
            Invoke("UpdateSizes", false);

            Assert.IsTrue(form.SizeUpdated);
            Assert.AreEqual((uint)800, form.RenderWidth);
            Assert.AreEqual((uint)600, form.RenderHeight);
            Assert.AreEqual(new Point(400, 300), form.RenderCenter);
        }

        [TestMethod]
        public void UpdateSizes_FullScreen_ShouldUseOuterSize()
        {
            form.Size = new Size(1024, 768);

            Invoke("UpdateSizes", true);

            Assert.AreEqual((uint)1024, form.RenderWidth);
            Assert.AreEqual((uint)768, form.RenderHeight);
        }

        [TestMethod]
        public void RenderRectangle_ShouldReflectRenderSize()
        {
            Invoke("UpdateSizes", false);

            Assert.AreEqual(0, form.RenderRectangle.Left);
            Assert.AreEqual(0, form.RenderRectangle.Top);
            Assert.AreEqual((uint)form.RenderWidth, form.RenderRectangle.Width);
            Assert.AreEqual((uint)form.RenderHeight, form.RenderRectangle.Height);
        }

        [TestMethod]
        public void GetViewport_ShouldUseRenderSize()
        {
            Invoke("UpdateSizes", false);

            var viewport = form.GetViewport();

            Assert.AreEqual(0f, viewport.X);
            Assert.AreEqual(0f, viewport.Y);
            Assert.AreEqual((float)form.RenderWidth, viewport.Width);
            Assert.AreEqual((float)form.RenderHeight, viewport.Height);
        }

        [TestMethod]
        public void ToScreenSpace_ShouldOffsetCenterAndFlipY()
        {
            Invoke("UpdateSizes", false);

            var result = form.ToScreenSpace(new Vector2(500, 400));

            Assert.AreEqual(100f, result.X);
            Assert.AreEqual(-100f, result.Y);
        }

        [TestMethod]
        public void ScreenSize_ShouldReadPrimaryScreenBounds()
        {
            var size = WindowsEngineForm.ScreenSize;

            Assert.IsGreaterThan(0, size.X);
            Assert.IsGreaterThan(0, size.Y);
        }

        [TestMethod]
        public void Initialize_ShouldConfigureAndSetSizes()
        {
            form.Initialize("MyForm", 1024, 768, true);

            Assert.AreEqual("MyForm", form.Name);
            Assert.IsTrue(form.IsFullscreen);
            Assert.IsFalse(form.AllowUserResizing);
            Assert.AreEqual(new Size(1024, 768), form.Size);
            Assert.AreEqual((uint)1024, form.RenderWidth);
        }

        [TestMethod]
        public void OnMessageActivateApp_ShouldRaiseActivateOrDeactivate()
        {
            bool activated = false;
            bool deactivated = false;

            form.AppActivated += (s, e) => activated = true;
            form.AppDeactivated += (s, e) => deactivated = true;

            Invoke("OnMessageActivateApp", 1L);

            Assert.IsTrue(activated);
            Assert.IsFalse(deactivated);

            activated = false;
            Invoke("OnMessageActivateApp", 0L);

            Assert.IsTrue(deactivated);
        }

        [TestMethod]
        public void OnMessagePowerBroadcast_ShouldRaiseSuspendAndResume()
        {
            bool suspended = false;
            bool resumed = false;

            form.SystemSuspend += (s, e) => suspended = true;
            form.SystemResume += (s, e) => resumed = true;

            Assert.IsTrue((bool)Invoke("OnMessagePowerBroadcast", 0L, new Message()));
            Assert.IsTrue(suspended);

            Assert.IsTrue((bool)Invoke("OnMessagePowerBroadcast", 7L, new Message()));
            Assert.IsTrue(resumed);
        }

        [TestMethod]
        public void OnMessageSysCommand_ShouldRaiseScreensaverWithoutCancel()
        {
            bool raised = false;

            form.Screensaver += (s, e) => raised = true;

            Assert.IsFalse((bool)Invoke("OnMessageSysCommand", 0xF140L, new Message()));
            Assert.IsTrue(raised);
        }

        [TestMethod]
        public void OnMessageSysCommand_ShouldCancelWhenScreensaverCancelled()
        {
            form.Screensaver += (s, e) => e.Cancel = true;

            Assert.IsTrue((bool)Invoke("OnMessageSysCommand", 0xF170L, new Message()));
        }

        [TestMethod]
        public void ProcessDialogKey_ShouldHandleF10()
        {
            Assert.IsTrue((bool)Invoke("ProcessDialogKey", System.Windows.Forms.Keys.F10));
        }

        [TestMethod]
        public void OnKeyDown_ShouldSuppressF10()
        {
            var args = new KeyEventArgs(System.Windows.Forms.Keys.F10);

            Invoke("OnKeyDown", args);

            Assert.IsTrue(args.SuppressKeyPress);
        }

        [TestMethod]
        public void ProcessDialogKey_ShouldHandleMenuAltAndFallBack()
        {
            Assert.IsTrue((bool)Invoke("ProcessDialogKey", System.Windows.Forms.Keys.Menu | System.Windows.Forms.Keys.Alt));
            Assert.IsFalse((bool)Invoke("ProcessDialogKey", System.Windows.Forms.Keys.A));
        }

        [TestMethod]
        public void IsMinimized_ShouldReflectWindowState()
        {
            form.WindowState = FormWindowState.Minimized;

            Assert.IsTrue(form.IsMinimized);
        }

        [TestMethod]
        public void WndProc_SizeMinimized_ShouldPauseRendering()
        {
            bool paused = false;

            form.PauseRendering += (s, e) => paused = true;

            Invoke("WndProc", new Message { Msg = 0x0005, WParam = new IntPtr(1) });

            Assert.IsTrue(paused);
        }

        [TestMethod]
        public void WndProc_ActivateApp_ShouldRaiseActivate()
        {
            bool activated = false;

            form.AppActivated += (s, e) => activated = true;

            Invoke("WndProc", new Message { Msg = 0x001C, WParam = new IntPtr(1) });

            Assert.IsTrue(activated);
        }

        [TestMethod]
        public void WndProc_PowerBroadcast_ShouldSuspend()
        {
            bool suspended = false;

            form.SystemSuspend += (s, e) => suspended = true;

            Invoke("WndProc", new Message { Msg = 0x0218, WParam = new IntPtr(0) });

            Assert.IsTrue(suspended);
        }

        [TestMethod]
        public void WndProc_SysCommand_ShouldRaiseScreensaver()
        {
            bool raised = false;

            form.Screensaver += (s, e) => raised = true;

            Invoke("WndProc", new Message { Msg = 0x0112, WParam = new IntPtr(0xF140) });

            Assert.IsTrue(raised);
        }

        [TestMethod]
        public void WndProc_DisplayChange_ShouldRaiseMonitorChanged()
        {
            bool changed = false;

            form.MonitorChanged += (s, e) => changed = true;

            Invoke("WndProc", new Message { Msg = 0x007E });

            Assert.IsTrue(changed);
        }

        [TestMethod]
        public void OnMessageSize_Minimized_ShouldPauseRendering()
        {
            bool paused = false;

            form.PauseRendering += (s, e) => paused = true;

            Invoke("OnMessageSize", 1L, IntPtr.Zero);

            Assert.IsTrue(paused);
        }

        [TestMethod]
        public void OnMessagePowerBroadcast_OtherWParam_ShouldReturnFalse()
        {
            Assert.IsFalse((bool)Invoke("OnMessagePowerBroadcast", 5L, new Message()));
        }

        [TestMethod]
        public void OnClientSizeChanged_ShouldRaiseUserResized()
        {
            bool resized = false;

            form.UserResized += (s, e) => resized = true;

            SetField("cachedSize", System.Drawing.Size.Empty);

            Invoke("OnClientSizeChanged", EventArgs.Empty);

            Assert.IsTrue(resized);
        }

        [TestMethod]
        public void OnResize_ShouldTrackWindowState()
        {
            Invoke("OnResize", EventArgs.Empty);

            Assert.AreEqual(form.WindowState, (FormWindowState)GetField("lastWindowState"));
        }

        [TestMethod]
        public void OnMouseWheel_ShouldRecordDelta()
        {
            Invoke("OnMouseWheel", new MouseEventArgs(System.Windows.Forms.MouseButtons.None, 1, 0, 0, 5));

            Assert.AreEqual(5, form.MouseWheelDelta);
        }

        [TestMethod]
        public void OnMouseEnterLeave_ShouldToggleMouseIn()
        {
            Invoke("OnMouseEnter", EventArgs.Empty);

            Assert.IsTrue(form.MouseIn);

            Invoke("OnMouseLeave", EventArgs.Empty);

            Assert.IsFalse(form.MouseIn);
        }

        [TestMethod]
        public void OnResizeBegin_ShouldPauseAndMarkResizing()
        {
            bool paused = false;

            form.PauseRendering += (s, e) => paused = true;

            Invoke("OnResizeBegin", EventArgs.Empty);

            Assert.IsTrue(form.Resizing);
            Assert.IsTrue(paused);
        }

        [TestMethod]
        public void OnResizeEnd_ShouldResumeAndRaiseUserResized()
        {
            bool resized = false;
            bool resumed = false;

            form.UserResized += (s, e) => resized = true;
            form.ResumeRendering += (s, e) => resumed = true;

            SetProperty("Resizing", true);
            SetField("cachedSize", System.Drawing.Size.Empty);

            Invoke("OnResizeEnd", EventArgs.Empty);

            Assert.IsFalse(form.Resizing);
            Assert.IsTrue(resized);
            Assert.IsTrue(resumed);
        }
    }
}