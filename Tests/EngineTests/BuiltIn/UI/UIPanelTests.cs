using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the panel control
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIPanelTests
    {
        static Game game;
        static Scene scene;
        static Mock<IGameTime> game_time;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("UIPanel testing game");
            scene = new Scene(game);

            game_time = new Mock<IGameTime>();
            game_time.Setup(t => t.ElapsedSeconds).Returns(0f);

            typeof(Game).GetProperty(nameof(Game.GameTime))!.SetValue(game, game_time.Object);
        }

        /// <summary>
        /// Creates a panel description with a background
        /// </summary>
        static UIPanelDescription Description(bool withBackground = true)
        {
            return new UIPanelDescription
            {
                Width = 200f,
                Height = 100f,
                Background = withBackground ? SpriteDescription.Default() : null,
                EventsEnabled = true,
            };
        }

        /// <summary>
        /// Creates a panel and reads its assets
        /// </summary>
        static UIPanel CreatePanel(UIPanelDescription description)
        {
            var panel = new UIPanel(scene, "panel", "Panel");
            panel.ReadAssets(description).GetAwaiter().GetResult();

            return panel;
        }

        /// <summary>
        /// The panel must create the background child
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldCreateBackground()
        {
            // Act
            var panel = CreatePanel(Description());

            // Assert
            Assert.HasCount(1, panel.GetChildren(), "The background child must be created");
        }

        /// <summary>
        /// A panel without background must not create children
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithoutBackground_ShouldNotCreateChildren()
        {
            // Act
            var panel = CreatePanel(Description(withBackground: false));

            // Assert
            Assert.IsEmpty(panel.GetChildren(), "No children must be created");
        }

        /// <summary>
        /// The grid layout must round trip through the setter and getter
        /// </summary>
        [TestMethod()]
        public void GridLayout_ShouldRoundTrip()
        {
            // Arrange
            var panel = CreatePanel(Description());
            var layout = GridLayout.FixedCell(new Vector2(20f, 10f));

            // Act
            panel.SetGridLayout(layout);
            var result = panel.GetGridLayout();

            // Assert
            Assert.AreEqual(layout.FitType, result.FitType, "The fit type must round trip");
            Assert.AreEqual(layout.Rows, result.Rows, "The rows must round trip");
            Assert.AreEqual(layout.Columns, result.Columns, "The columns must round trip");
            Assert.AreEqual(layout.CellSize, result.CellSize, "The cell size must round trip");
            Assert.AreEqual(layout.FitX, result.FitX, "The fit X must round trip");
            Assert.AreEqual(layout.FitY, result.FitY, "The fit Y must round trip");
        }

        /// <summary>
        /// The vertical scroll position must clamp to the unit range
        /// </summary>
        [TestMethod()]
        public void ScrollVerticalPosition_ShouldClamp()
        {
            // Arrange
            var panel = CreatePanel(Description());

            // Act
            panel.ScrollVerticalPosition = 2f;
            float high = panel.ScrollVerticalPosition;
            panel.ScrollVerticalPosition = -1f;
            float low = panel.ScrollVerticalPosition;

            // Assert
            Assert.AreEqual(1f, high, "The position must clamp to one");
            Assert.AreEqual(0f, low, "The position must clamp to zero");
        }

        /// <summary>
        /// The horizontal scroll position must clamp to the unit range
        /// </summary>
        [TestMethod()]
        public void ScrollHorizontalPosition_ShouldClamp()
        {
            // Arrange
            var panel = CreatePanel(Description());

            // Act
            panel.ScrollHorizontalPosition = 5f;
            float high = panel.ScrollHorizontalPosition;
            panel.ScrollHorizontalPosition = -3f;
            float low = panel.ScrollHorizontalPosition;

            // Assert
            Assert.AreEqual(1f, high, "The position must clamp to one");
            Assert.AreEqual(0f, low, "The position must clamp to zero");
        }

        /// <summary>
        /// The scroll methods must respect the bounds with no elapsed time
        /// </summary>
        [TestMethod()]
        public void ScrollMethods_ZeroElapsed_ShouldNotMove()
        {
            // Arrange
            var panel = CreatePanel(Description());

            // Act
            panel.ScrollUp(10f);
            panel.ScrollDown(10f);
            panel.ScrollLeft(10f);
            panel.ScrollRight(10f);

            // Assert
            Assert.AreEqual(0f, panel.ScrollVerticalOffset, "The vertical offset must not move");
            Assert.AreEqual(0f, panel.ScrollHorizontalOffset, "The horizontal offset must not move");
        }

        /// <summary>
        /// An empty panel must return an empty control area
        /// </summary>
        [TestMethod()]
        public void GetControlArea_WithoutChildren_ShouldBeEmpty()
        {
            // Arrange
            var panel = CreatePanel(Description(withBackground: false));

            // Act
            var area = panel.GetControlArea();

            // Assert
            Assert.AreEqual(Rect.Empty, area, "The control area must be empty");
        }
    }
}