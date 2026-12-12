using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Reflection;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsCursor game cursor wrapper
    /// </summary>
    /// <remarks>
    /// WindowsCursor marshals Show/Hide to the UI thread when a dispatcher is registered,
    /// tracks a reference-counted hideCount, and exposes the mouse screen position. The
    /// dispatch logic is exercised with a recording marshal so the wrapping action can be
    /// observed without executing the underlying Win32 cursor calls, while a separate test
    /// drives the real inline path.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsCursorTests
    {
        public TestContext TestContext { get; set; }

        const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
        const int OffThread = int.MaxValue;

        [TestInitialize]
        public void SetupTest()
        {
            SetField("uiMarshal", null);
            SetField("uiThreadId", -1);
            SetField("hideCount", 0);
        }

        static void SetField(string name, object value)
        {
            var field = typeof(WindowsCursor).GetField(name, Static);

            Assert.IsNotNull(field, "WindowsCursor field not found: " + name);
            field.SetValue(null, value);
        }

        static object GetField(string name)
        {
            var field = typeof(WindowsCursor).GetField(name, Static);

            Assert.IsNotNull(field, "WindowsCursor field not found: " + name);

            return field.GetValue(null);
        }

        static void InvokeRun(Action action)
        {
            var run = typeof(WindowsCursor).GetMethod("Run", Static);

            Assert.IsNotNull(run, "WindowsCursor.Run not found");
            run.Invoke(null, [action]);
        }

        [TestMethod]
        public void RegisterUIThread_ShouldRecordMarshalAndCurrentThread()
        {
            Action<Action> marshal = _ => { };

            WindowsCursor.RegisterUIThread(marshal);

            Assert.AreSame(marshal, GetField("uiMarshal"));
            Assert.AreEqual(Environment.CurrentManagedThreadId, GetField("uiThreadId"));
        }

        [TestMethod]
        public void Run_ShouldExecuteInline_WhenNoMarshalRegistered()
        {
            bool executed = false;

            InvokeRun(() => executed = true);

            Assert.IsTrue(executed, "Run should execute the action inline when no marshal is registered");
            Assert.IsNull(GetField("uiMarshal"), "No marshal should be registered");
        }

        [TestMethod]
        public void Run_ShouldDispatchToMarshal_WhenOffRegisteredThread()
        {
            var dispatched = new List<Action>();
            bool executed = false;

            WindowsCursor.RegisterUIThread(dispatched.Add);
            SetField("uiThreadId", OffThread);

            InvokeRun(() => executed = true);

            Assert.HasCount(1, dispatched, "The action should be handed to the UI marshal once");
            Assert.IsFalse(executed, "The action must not run inline when it is dispatched to the marshal");
        }

        [TestMethod]
        public void Run_ShouldExecuteInline_WhenOnRegisteredThread()
        {
            var dispatched = new List<Action>();
            bool executed = false;

            WindowsCursor.RegisterUIThread(a => dispatched.Add(a));

            InvokeRun(() => executed = true);

            Assert.IsEmpty(dispatched, "A registered marshal must not run on its own thread");
            Assert.IsTrue(executed, "The action should run inline on the registered UI thread");
        }

        [TestMethod]
        public void Hide_ShouldDispatchToMarshal_WhenOffRegisteredThread()
        {
            var dispatched = new List<Action>();

            WindowsCursor.RegisterUIThread(a => dispatched.Add(a));
            SetField("uiThreadId", OffThread);

            WindowsCursor.Hide();

            Assert.HasCount(1, dispatched, "Hide should dispatch its wrapping action to the marshal");
            Assert.AreEqual(0, GetField("hideCount"), "hideCount must not change while the action is deferred");
        }

        [TestMethod]
        public void Show_ShouldDispatchToMarshal_WhenOffRegisteredThread()
        {
            var dispatched = new List<Action>();

            WindowsCursor.RegisterUIThread(a => dispatched.Add(a));
            SetField("uiThreadId", OffThread);

            WindowsCursor.Show();

            Assert.HasCount(1, dispatched, "Show should dispatch its wrapping action to the marshal");
        }

        [TestMethod]
        public void HideAndShow_ShouldTrackHideCount_WhenRunInline()
        {
            WindowsCursor.Hide();

            Assert.AreEqual(1, GetField("hideCount"), "Hide should increment hideCount");

            WindowsCursor.Show();

            Assert.AreEqual(0, GetField("hideCount"), "Show should reset hideCount");
        }

        [TestMethod]
        public void ScreenPosition_ShouldReadCursorPosition()
        {
            Point position = WindowsCursor.ScreenPosition;

            Assert.IsGreaterThanOrEqualTo(0, position.X, "Screen position X should be non-negative");
            Assert.IsGreaterThanOrEqualTo(0, position.Y, "Screen position Y should be non-negative");
        }
    }
}