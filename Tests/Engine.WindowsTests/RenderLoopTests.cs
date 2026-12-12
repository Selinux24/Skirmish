using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Forms;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the RenderLoop rendering infrastructure
    /// </summary>
    /// <remarks>
    /// RenderLoop is internal, so it is exercised through reflection. The tests cover the
    /// control-assignment contract, the UseApplicationDoEvents flag, disposal clearing the
    /// control, and the early return path of NextFrame when no control is bound (which
    /// neither creates a window handle nor pumps messages). The blocking Run loop and the
    /// message-queue dependent IsIdle are not exercised.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class RenderLoopTests
    {
        public TestContext TestContext { get; set; }

        static Type LoopType()
        {
            var type = typeof(WindowsInput).Assembly.GetType("Engine.Windows.RenderLoop");

            Assert.IsNotNull(type, "RenderLoop type not found");

            return type;
        }

        static object CreateLoop(Control control = null)
        {
            return control == null
                ? Activator.CreateInstance(LoopType())
                : Activator.CreateInstance(LoopType(), control);
        }

        static Control GetControl(object loop)
        {
            return (Control)LoopType().GetProperty("Control").GetValue(loop);
        }

        static void SetControl(object loop, Control value)
        {
            LoopType().GetProperty("Control").SetValue(loop, value);
        }

        static bool GetUseApplicationDoEvents(object loop)
        {
            return (bool)LoopType().GetProperty("UseApplicationDoEvents").GetValue(loop);
        }

        static void SetUseApplicationDoEvents(object loop, bool value)
        {
            LoopType().GetProperty("UseApplicationDoEvents").SetValue(loop, value);
        }

        static bool NextFrame(object loop)
        {
            return (bool)LoopType().GetMethod("NextFrame").Invoke(loop, null);
        }

        [TestMethod]
        public void ConstructorParameterless_ShouldHaveNullControl()
        {
            var loop = CreateLoop();

            Assert.IsNull(GetControl(loop));
            Assert.IsFalse(GetUseApplicationDoEvents(loop));
        }

        [TestMethod]
        public void ConstructorWithControl_ShouldBindControl()
        {
            using var form = new Form();
            var loop = CreateLoop(form);

            Assert.AreSame(form, GetControl(loop));
        }

        [TestMethod]
        public void ControlSetter_ShouldBindNonDisposedControl()
        {
            using var form = new Form();
            var loop = CreateLoop();

            SetControl(loop, form);

            Assert.AreSame(form, GetControl(loop));
        }

        [TestMethod]
        public void ControlSetter_ShouldThrowForDisposedControl()
        {
            var form = new Form();
            form.Dispose();
            var loop = CreateLoop();

            Assert.ThrowsExactly<InvalidOperationException>(() =>
            {
                try
                {
                    SetControl(loop, form);
                }
                catch (TargetInvocationException ex)
                {
                    throw ex.InnerException;
                }
            });
        }

        [TestMethod]
        public void ControlSetter_ShouldBeNoOpForSameValue()
        {
            using var form = new Form();
            var loop = CreateLoop();

            SetControl(loop, form);
            SetControl(loop, form);

            Assert.AreSame(form, GetControl(loop));
        }

        [TestMethod]
        public void UseApplicationDoEvents_ShouldGetAndSet()
        {
            var loop = CreateLoop();

            SetUseApplicationDoEvents(loop, true);

            Assert.IsTrue(GetUseApplicationDoEvents(loop));
        }

        [TestMethod]
        public void NextFrame_ShouldReturnFalseWhenNoControlBound()
        {
            var loop = CreateLoop();

            Assert.IsFalse(NextFrame(loop));
        }

        [TestMethod]
        public void Dispose_ShouldClearControl()
        {
            using var form = new Form();
            var loop = CreateLoop(form);

            ((IDisposable)loop).Dispose();

            Assert.IsNull(GetControl(loop));
        }

        [TestMethod]
        public void NextFrame_ShouldRunAndReturnTrueWhenControlBound()
        {
            using var form = new Form();
            var loop = CreateLoop(form);

            Assert.IsTrue(NextFrame(loop));
        }

        [TestMethod]
        public void NextFrame_WithApplicationDoEvents_ShouldReturnTrue()
        {
            using var form = new Form();
            var loop = CreateLoop(form);
            SetUseApplicationDoEvents(loop, true);

            Assert.IsTrue(NextFrame(loop));
        }

        [TestMethod]
        public void NextFrame_ShouldReturnFalseAfterControlDisposed()
        {
            using var form = new Form();
            var loop = CreateLoop(form);

            NextFrame(loop);

            var disposed = LoopType().GetMethod("ControlDisposed", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(disposed);

            disposed.Invoke(loop, [form, EventArgs.Empty]);

            Assert.IsFalse(NextFrame(loop));
        }
    }
}