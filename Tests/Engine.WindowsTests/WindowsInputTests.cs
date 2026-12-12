using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Reflection;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsInput mouse and keyboard helper
    /// </summary>
    /// <remarks>
    /// The pressed/just-pressed/just-released query logic is exercised deterministically by
    /// seeding the private key, stroke and button state through reflection, plus the early
    /// return path of Update using a mocked game time. The hardware-bound members that read
    /// the live cursor or mouse state are not exercised.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsInputTests
    {
        public TestContext TestContext { get; set; }

        const BindingFlags NonPublic = BindingFlags.NonPublic | BindingFlags.Instance;

        static WindowsInput input;

        [TestInitialize]
        public void SetupTest()
        {
            input = new WindowsInput();
        }

        [TestCleanup]
        public void CleanupTest()
        {
            input?.Dispose();
            input = null;
        }

        static object GetField(string name)
        {
            var field = typeof(WindowsInput).GetField(name, NonPublic);

            Assert.IsNotNull(field, "WindowsInput field not found: " + name);

            return field.GetValue(input);
        }

        static void SetField(string name, object value)
        {
            var field = typeof(WindowsInput).GetField(name, NonPublic);

            Assert.IsNotNull(field, "WindowsInput field not found: " + name);

            field.SetValue(input, value);
        }

        static void SetProperty(string name, object value)
        {
            var property = typeof(WindowsInput).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

            Assert.IsNotNull(property, "WindowsInput property not found: " + name);

            property.SetValue(input, value);
        }

        static void SetKeys(string name, params Keys[] keys)
        {
            var list = (List<Keys>)GetField(name);

            list.Clear();

            foreach (var key in keys)
            {
                list.Add(key);
            }
        }

        [TestMethod]
        public void KeyPressed_ShouldReflectCurrentKeys()
        {
            SetKeys("currentKeyboardKeys", Keys.A, Keys.B);

            Assert.IsTrue(input.KeyPressed(Keys.A));
            Assert.IsTrue(input.KeyPressed(Keys.B));
            Assert.IsFalse(input.KeyPressed(Keys.C));
        }

        [TestMethod]
        public void KeyJustPressed_ShouldDetectNewlyPressed()
        {
            SetKeys("lastKeyboardKeys", Keys.B);
            SetKeys("currentKeyboardKeys", Keys.B, Keys.C);

            Assert.IsTrue(input.KeyJustPressed(Keys.C));
            Assert.IsFalse(input.KeyJustPressed(Keys.B));
        }

        [TestMethod]
        public void KeyJustReleased_ShouldDetectReleasedKeys()
        {
            SetKeys("lastKeyboardKeys", Keys.A, Keys.B);
            SetKeys("currentKeyboardKeys", Keys.B);

            Assert.IsTrue(input.KeyJustReleased(Keys.A));
            Assert.IsFalse(input.KeyJustReleased(Keys.B));
        }

        [TestMethod]
        public void ShiftPressed_ShouldReflectShiftKey()
        {
            SetKeys("currentKeyboardKeys", Keys.LShiftKey);

            Assert.IsTrue(input.ShiftPressed);
        }

        [TestMethod]
        public void ControlPressed_ShouldReflectControlKey()
        {
            SetKeys("currentKeyboardKeys", Keys.RControlKey);

            Assert.IsTrue(input.ControlPressed);
        }

        [TestMethod]
        public void GetJustPressedKeys_ShouldReturnCurrent()
        {
            SetKeys("currentKeyboardKeys", Keys.A, Keys.B);

            Keys[] keys = input.GetJustPressedKeys();

            Assert.HasCount(2, keys);
            Assert.IsTrue(keys.Contains(Keys.A));
            Assert.IsTrue(keys.Contains(Keys.B));
        }

        [TestMethod]
        public void GetJustReleasedKeys_ShouldReturnNewlyReleased()
        {
            SetKeys("lastKeyboardKeys", Keys.A, Keys.B);
            SetKeys("currentKeyboardKeys", Keys.B);

            Keys[] keys = input.GetJustReleasedKeys();

            Assert.HasCount(1, keys);
            Assert.AreEqual(Keys.A, keys[0]);
        }

        [TestMethod]
        public void MouseButtonPressed_ShouldReflectButtonState()
        {
            SetProperty("PressedMouseButtons", MouseButtons.Left);

            Assert.IsTrue(input.MouseButtonPressed(MouseButtons.Left));
            Assert.IsFalse(input.MouseButtonPressed(MouseButtons.Right));
        }

        [TestMethod]
        public void CharStrokeQueries_ShouldReflectStrokeState()
        {
            SetField("currentStrokes", "abc");
            SetField("lastStrokes", "bc");

            Assert.IsTrue(input.KeyPressed('a'));
            Assert.IsFalse(input.KeyPressed('z'));
            Assert.IsTrue(input.KeyJustPressed('a'));
            Assert.IsFalse(input.KeyJustReleased('b'));
        }

        [TestMethod]
        public void Update_ShouldAccumulateElapsedBelowFrameTime()
        {
            var gameTime = new Mock<IGameTime>();

            gameTime.Setup(t => t.ElapsedSeconds).Returns(0.001f);

            input.Update(gameTime.Object);

            Assert.AreEqual(0.001f, input.Elapsed);
        }

        static IEngineForm MockForm(bool mouseIn, Point pointToClient)
        {
            var form = new Mock<IEngineForm>();

            form.Setup(f => f.MouseIn).Returns(mouseIn);
            form.Setup(f => f.RenderCenter).Returns(new Point(50, 50));
            form.Setup(f => f.PointToClient(It.IsAny<Point>())).Returns(pointToClient);
            form.Setup(f => f.MouseWheelDelta).Returns(5);
            form.Setup(f => f.MouseWheelDeltaTimestamp).Returns(1L);

            return form.Object;
        }

        static IGameTime FrameTimeGameTime()
        {
            var gameTime = new Mock<IGameTime>();

            gameTime.Setup(t => t.ElapsedSeconds).Returns(GameEnvironment.FrameTime);

            return gameTime.Object;
        }

        [TestMethod]
        public void Update_ShouldReturnWhenFormIsNull()
        {
            input.Update(FrameTimeGameTime());

            Assert.AreEqual(0f, input.Elapsed);
        }

        [TestMethod]
        public void Update_MouseNotIn_ShouldClearInputData()
        {
            input.SetForm(MockForm(false, Point.Empty));

            input.Update(FrameTimeGameTime());

            Assert.AreEqual(MouseButtons.None, input.PressedMouseButtons);
            Assert.IsFalse(input.KeyPressed(Keys.A));
        }

        [TestMethod]
        public void Update_FirstUpdate_ShouldInitializeMousePosition()
        {
            input.SetForm(MockForm(true, new Point(10, 20)));

            input.Update(FrameTimeGameTime());

            Assert.IsFalse((bool)GetField("firstUpdate"));
        }

        [TestMethod]
        public void Update_Normal_ShouldRefreshMouseState()
        {
            SetField("firstUpdate", false);
            input.SetForm(MockForm(true, new Point(10, 20)));

            input.Update(FrameTimeGameTime());

            Assert.AreEqual(10, input.MouseX);
            Assert.AreEqual(20, input.MouseY);
        }

        [TestMethod]
        public void SetForm_ShouldStoreForm()
        {
            var form = MockForm(true, Point.Empty);

            input.SetForm(form);

            Assert.AreSame(form, GetField("form"));
        }

        [TestMethod]
        public void SetMousePosition_ShouldUpdateLastMousePosition()
        {
            input.SetForm(MockForm(true, new Point(7, 8)));

            input.SetMousePosition(new Point(1, 2));

            var last = (Point)GetField("lastMousePos");

            Assert.AreEqual(7, last.X);
            Assert.AreEqual(8, last.Y);
        }

        [TestMethod]
        public void GetPressedKeys_ShouldReturnArray()
        {
            Assert.IsNotNull(input.GetPressedKeys());
        }
    }
}