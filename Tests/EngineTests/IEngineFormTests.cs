using Engine;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    [DoNotParallelize]
    public sealed class IEngineFormTests
    {
        /// <summary>
        /// Minimal form stub. The render rectangle is intentionally not implemented so the
        /// default interface implementation is the one under test.
        /// </summary>
        sealed class FormStub : IEngineForm
        {
            readonly uint width;
            readonly uint height;
            static uint screenWidth;
            static uint screenHeight;

            public FormStub(uint width, uint height)
            {
                this.width = width;
                this.height = height;
                screenWidth = width;
                screenHeight = height;
            }

            public static Vector2 ScreenSize => new(screenWidth, screenHeight);

#pragma warning disable CS0067 // The stub only needs to declare the interface events, never raise them
            public event EventHandler Resize;
            public event EventHandler ResizeBegin;
            public event EventHandler ResizeEnd;
            public event EventHandler Activated;
            public event EventHandler Deactivate;
#pragma warning restore CS0067

            public string Name { get; set; }
            public string Text { get; set; }
            public nint Handle => 0;
            public bool IsFullscreen { get; set; }
            public uint RenderWidth => width;
            public uint RenderHeight => height;
            public System.Drawing.Point RenderCenter => new((int)width / 2, (int)height / 2);
            public System.Drawing.Point ScreenCenter => new((int)width / 2, (int)height / 2);
            public bool Resizing => false;
            public bool SizeUpdated => false;
            public bool FormModeUpdated => false;
            public bool IsMinimized => false;
            public bool MouseIn => false;
            public int MouseWheelDelta => 0;
            public long MouseWheelDeltaTimestamp => 0L;

            public void Initialize(string name, int screenWidth, int screenHeight, bool fullScreen)
            {
                Name = name;
                IsFullscreen = fullScreen;
            }
            public Viewport GetViewport()
            {
                return default;
            }
            public Matrix4x4 GetOrthoProjectionMatrix()
            {
                return Matrix4x4.Identity;
            }
            public Vector2 ToScreenSpace(Vector2 position)
            {
                return position;
            }
            public void Render(Action renderCallback)
            {
                renderCallback?.Invoke();
            }
            public void Close()
            {
            }
            public System.Drawing.Point PointToClient(System.Drawing.Point p)
            {
                return p;
            }
            public System.Drawing.Point PointToScreen(System.Drawing.Point p)
            {
                return p;
            }
            public void Dispose()
            {
            }
        }

        [TestMethod]
        public void RenderRectangle_DefaultImplementation_UsesTheRenderSize()
        {
            IEngineForm form = new FormStub(800u, 600u);

            Rect rectangle = form.RenderRectangle;

            Assert.AreEqual(0f, rectangle.Left);
            Assert.AreEqual(0f, rectangle.Top);
            Assert.AreEqual(800f, rectangle.Width);
            Assert.AreEqual(600f, rectangle.Height);
        }

        [TestMethod]
        public void RenderRectangle_WithZeroSize_IsEmpty()
        {
            IEngineForm form = new FormStub(0u, 0u);
            Rect rectangle = form.RenderRectangle;

            Assert.AreEqual(0f, rectangle.Width);
            Assert.AreEqual(0f, rectangle.Height);
        }

        [TestMethod]
        public void RenderRectangle_FollowsTheStubSize()
        {
            IEngineForm form = new FormStub(1024u, 768u);
            Rect rectangle = form.RenderRectangle;

            Assert.AreEqual(0f, rectangle.Left);
            Assert.AreEqual(0f, rectangle.Top);
            Assert.AreEqual(1024f, rectangle.Right);
            Assert.AreEqual(768f, rectangle.Bottom);
        }

        [TestMethod]
        public void ScreenSize_StaticAbstractMember_IsImplementedByTheStub()
        {
            var form = new FormStub(640u, 480u);

            Assert.AreEqual(new Vector2(640f, 480f), FormStub.ScreenSize);
            Assert.AreEqual(640u, form.RenderWidth);
            Assert.AreEqual(480u, form.RenderHeight);
        }

        [TestMethod]
        public void Initialize_SetsNameAndFullScreen()
        {
            var form = new FormStub(100u, 100u);

            form.Initialize("game", 1280, 720, true);

            Assert.AreEqual("game", form.Name);
            Assert.IsTrue(form.IsFullscreen);
        }

        [TestMethod]
        public void PointConversions_AndRender_AreDelegated()
        {
            var form = new FormStub(100u, 100u);
            var point = new System.Drawing.Point(3, 4);
            bool rendered = false;

            Assert.AreEqual(point, form.PointToClient(point));
            Assert.AreEqual(point, form.PointToScreen(point));
            Assert.AreEqual(new Vector2(5f, 6f), form.ToScreenSpace(new Vector2(5f, 6f)));
            Assert.AreEqual(Matrix4x4.Identity, form.GetOrthoProjectionMatrix());

            form.Render(() => rendered = true);

            Assert.IsTrue(rendered);
        }
    }
}