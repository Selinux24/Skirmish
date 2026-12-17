using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the cursor control
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class UICursorTests
    {
        static Game game;
        static Scene scene;
        static Mock<IInput> input;

        /// <summary>
        /// Input factory that returns the current mock so the game uses it as its input
        /// </summary>
        class MockInputFactory : IGameServiceFactory<IInput>
        {
            public IInput Instance()
            {
                return input.Object;
            }
        }

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            input = new Mock<IInput>();
            input.Setup(i => i.MousePosition).Returns(new Point(0, 0));
            input.Setup(i => i.MouseX).Returns(0);
            input.Setup(i => i.MouseY).Returns(0);
            input.Setup(i => i.LockMouse).Returns(false);

            EngineServiceFactory.Register<IInput, MockInputFactory>();

            game = new Game("UICursor testing game");
            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a cursor and reads its assets
        /// </summary>
        static UICursor CreateCursor(UICursorDescription description)
        {
            var cursor = new UICursor(scene, "cursor", "Cursor");
            cursor.ReadAssets(description).GetAwaiter().GetResult();

            return cursor;
        }

        /// <summary>
        /// The cursor must create its sprite child
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldCreateSprite()
        {
            // Act
            var cursor = CreateCursor(UICursorDescription.Default("Font.png", 16f, 16f));

            // Assert
            Assert.HasCount(1, cursor.GetChildren(), "The sprite must be created");
            Assert.IsFalse(cursor.EventsEnabled, "Events must be disabled");
            Assert.AreEqual(Vector2.Zero, cursor.CursorPosition, "The cursor position must start at zero");
        }

        /// <summary>
        /// The description values must be copied to the control
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldCopyDescriptionValues()
        {
            // Arrange
            var description = UICursorDescription.Default("Font.png", 16f, 16f, true, new Vector2(1f, 2f));

            // Act
            var cursor = CreateCursor(description);

            // Assert
            Assert.IsTrue(cursor.Centered, "The centered flag must be copied");
            Assert.AreEqual(new Vector2(1f, 2f), cursor.Delta, "The delta must be copied");
        }

        /// <summary>
        /// The update must follow the mouse position
        /// </summary>
        [TestMethod()]
        public void Update_ShouldFollowMouse()
        {
            // Arrange
            var cursor = CreateCursor(UICursorDescription.Default("Font.png", 16f, 16f));
            cursor.Active = true;
            input.Setup(i => i.MouseX).Returns(10);
            input.Setup(i => i.MouseY).Returns(20);

            // Act
            cursor.Update(default);

            // Assert
            Assert.AreEqual(new Vector2(10f, 20f), cursor.CursorPosition, "The cursor position must follow the mouse");
            Assert.AreEqual(10f, cursor.GetChildren()[0].Left, "The sprite must follow the mouse X");
            Assert.AreEqual(20f, cursor.GetChildren()[0].Top, "The sprite must follow the mouse Y");
        }

        /// <summary>
        /// A centered cursor must offset the sprite to the center
        /// </summary>
        [TestMethod()]
        public void Update_Centered_ShouldOffsetSprite()
        {
            // Arrange
            var cursor = CreateCursor(UICursorDescription.Default("Font.png", 16f, 8f, true));
            cursor.Active = true;
            input.Setup(i => i.MouseX).Returns(10);
            input.Setup(i => i.MouseY).Returns(20);

            // Act
            cursor.Update(default);

            // Assert
            Assert.AreEqual(2f, cursor.GetChildren()[0].Left, "The sprite must be centered on X");
            Assert.AreEqual(16f, cursor.GetChildren()[0].Top, "The sprite must be centered on Y");
        }

        /// <summary>
        /// A locked mouse must position the sprite at the render center
        /// </summary>
        [TestMethod()]
        public void Update_LockMouse_ShouldUseRenderCenter()
        {
            // Arrange
            var cursor = CreateCursor(UICursorDescription.Default("Font.png", 16f, 16f));
            cursor.Active = true;
            input.Setup(i => i.LockMouse).Returns(true);

            // Act
            cursor.Update(default);

            // Assert
            var center = game.Form.RenderCenter;
            Assert.AreEqual(center.X, cursor.GetChildren()[0].Left, "The sprite must be at the render center X");
            Assert.AreEqual(center.Y, cursor.GetChildren()[0].Top, "The sprite must be at the render center Y");
        }

        /// <summary>
        /// An inactive cursor must not move
        /// </summary>
        [TestMethod()]
        public void Update_Inactive_ShouldNotMove()
        {
            // Arrange
            var cursor = CreateCursor(UICursorDescription.Default("Font.png", 16f, 16f));
            cursor.Active = false;
            input.Setup(i => i.MouseX).Returns(10);
            input.Setup(i => i.MouseY).Returns(20);

            // Act
            cursor.Update(default);

            // Assert
            Assert.AreEqual(Vector2.Zero, cursor.CursorPosition, "The cursor position must not change");
        }
    }
}