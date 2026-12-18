using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Drawing;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the scroll bar control
    /// </summary>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class UIScrollBarTests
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

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            if (game == null)
            {
                input = new Mock<IInput>();
                input.Setup(i => i.MouseButtonsState).Returns(MouseButtons.None);
                input.Setup(i => i.MousePosition).Returns(new Point(0, 0));

                EngineServiceFactory.Register<IInput, MockInputFactory>();

                game = new Game("UIScrollBar testing game");
            }

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a scroll bar description with deterministic values
        /// </summary>
        static UIScrollBarDescription Description(ScrollModes scrollMode = ScrollModes.Vertical)
        {
            return new UIScrollBarDescription
            {
                Width = 15f,
                Height = 100f,
                BaseColor = new Color4(0.2f, 0.2f, 0.2f, 1f),
                MarkerColor = new Color4(0.8f, 0.8f, 0.8f, 1f),
                MarkerSize = 20f,
                ScrollMode = scrollMode,
                EventsEnabled = true,
            };
        }

        /// <summary>
        /// Creates a scroll bar and reads its assets
        /// </summary>
        static UIScrollBar CreateScrollBar(UIScrollBarDescription description)
        {
            var bar = new UIScrollBar(scene, "scroll-bar", "Scroll bar");
            bar.ReadAssets(description).GetAwaiter().GetResult();

            return bar;
        }

        /// <summary>
        /// The scroll bar must copy the description values and create the bar sprite
        /// </summary>
        [TestMethod()]
        public void ReadAssets_ShouldInitializeFromDescription()
        {
            // Act
            var bar = CreateScrollBar(Description());

            // Assert
            Assert.AreEqual(ScrollModes.Vertical, bar.ScrollMode, "The scroll mode must be copied");
            Assert.AreEqual(20f, bar.MarkerSize, "The marker size must be copied");
            Assert.AreEqual(0f, bar.MarkerPosition, "The marker position must start at zero");
            Assert.HasCount(1, bar.GetChildren(), "The bar sprite child must be created");
        }

        /// <summary>
        /// The horizontal description must be kept
        /// </summary>
        [TestMethod()]
        public void ReadAssets_Horizontal_ShouldKeepMode()
        {
            // Act
            var bar = CreateScrollBar(Description(ScrollModes.Horizontal));

            // Assert
            Assert.AreEqual(ScrollModes.Horizontal, bar.ScrollMode, "The scroll mode must be copied");
        }

        /// <summary>
        /// The marker color must round trip through the bar sprite
        /// </summary>
        [TestMethod()]
        public void MarkerColor_ShouldRoundTrip()
        {
            // Arrange
            var bar = CreateScrollBar(Description());
            var color = new Color4(0.1f, 0.9f, 0.1f, 1f);

            // Act
            bar.MarkerColor = color;

            // Assert
            Assert.AreEqual(color, bar.MarkerColor, "The marker color must round trip");
        }

        /// <summary>
        /// The base color setter must keep the value
        /// </summary>
        [TestMethod()]
        public void BaseColor_ShouldKeepValue()
        {
            // Arrange
            var bar = CreateScrollBar(Description());
            var color = new Color4(0.5f, 0.5f, 0.5f, 1f);

            // Act
            bar.BaseColor = color;

            // Assert
            Assert.AreEqual(color, bar.BaseColor, "The base color must round trip");
        }

        /// <summary>
        /// An inactive scroll bar must skip the update
        /// </summary>
        [TestMethod()]
        public void Update_Inactive_ShouldSkip()
        {
            // Arrange
            var bar = CreateScrollBar(Description());
            bar.Active = false;

            // Act
            bar.Update(default);

            // Assert
            Assert.AreEqual(0f, bar.MarkerPosition, "The marker position must stay untouched");
        }

        /// <summary>
        /// An active scroll bar must sync the marker layout without throwing
        /// </summary>
        [TestMethod()]
        public void Update_Active_ShouldSyncMarkerLayout()
        {
            // Arrange
            var bar = CreateScrollBar(Description());
            bar.MarkerPosition = 0.5f;

            // Act
            bar.Update(default);

            // Assert
            Assert.AreEqual(0.5f, bar.MarkerPosition, "The marker position must stay in range");
        }
    }
}