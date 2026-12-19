using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the progress bar control
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIProgressBarTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("UIProgressBar testing game");

            scene = new Scene(game);
        }

        /// <summary>
        /// Creates a progress bar and reads its assets
        /// </summary>
        static UIProgressBar CreateBar(UIProgressBarDescription description)
        {
            var bar = new UIProgressBar(scene, "bar", "Bar");
            bar.ReadAssets(description).GetAwaiter().GetResult();

            return bar;
        }

        /// <summary>
        /// The progress bar must create the sprite and the caption
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithFont_ShouldCreateChildren()
        {
            // Act
            var bar = CreateBar(UIProgressBarDescription.Default());

            // Assert
            Assert.HasCount(2, bar.GetChildren(), "The sprite and the caption must be created");
            Assert.IsNotNull(bar.Caption, "The caption must be created");
        }

        /// <summary>
        /// A progress bar without font must not create a caption
        /// </summary>
        [TestMethod()]
        public void ReadAssets_WithoutFont_ShouldNotCreateCaption()
        {
            // Arrange
            var description = UIProgressBarDescription.Default();
            description.Font = null;

            // Act
            var bar = CreateBar(description);

            // Assert
            Assert.HasCount(1, bar.GetChildren(), "Only the sprite must be created");
            Assert.IsNull(bar.Caption, "The caption must be null");
        }

        /// <summary>
        /// The progress value must round trip
        /// </summary>
        [TestMethod()]
        public void ProgressValue_ShouldRoundTrip()
        {
            // Arrange
            var bar = CreateBar(UIProgressBarDescription.Default());

            // Act
            bar.ProgressValue = 0.5f;

            // Assert
            Assert.AreEqual(0.5f, bar.ProgressValue, "The progress value must round trip");
        }

        /// <summary>
        /// The progress color must forward to the sprite
        /// </summary>
        [TestMethod()]
        public void ProgressColor_ShouldSetSpriteColor2()
        {
            // Arrange
            var bar = CreateBar(UIProgressBarDescription.Default());
            var color = new Color4(0.1f, 0.9f, 0.2f, 1f);

            // Act
            bar.ProgressColor = color;

            // Assert
            Assert.AreEqual(color, bar.ProgressColor, "The progress color must round trip");
            Assert.AreEqual(color, ((Sprite)bar.GetChildren()[0]).Color2, "The sprite color 2 must be set");
        }

        /// <summary>
        /// The base color must forward to the sprite
        /// </summary>
        [TestMethod()]
        public void BaseColor_ShouldSetSpriteColor1()
        {
            // Arrange
            var bar = CreateBar(UIProgressBarDescription.Default());
            var color = new Color4(0.5f, 0.5f, 0.5f, 1f);

            // Act
            bar.BaseColor = color;

            // Assert
            Assert.AreEqual(color, bar.BaseColor, "The base color must round trip");
            Assert.AreEqual(color, ((Sprite)bar.GetChildren()[0]).Color1, "The sprite color 1 must be set");
        }

        /// <summary>
        /// The alpha must propagate to the caption
        /// </summary>
        [TestMethod()]
        public void Alpha_ShouldPropagateToCaption()
        {
            // Arrange
            var bar = CreateBar(UIProgressBarDescription.Default());

            // Act
            bar.Alpha = 0.5f;

            // Assert
            Assert.AreEqual(0.5f, bar.Alpha, "The alpha must round trip");
            Assert.AreEqual(0.5f, bar.Caption.Alpha, "The caption alpha must be set");
        }

        /// <summary>
        /// The update must apply the progress value to the sprite
        /// </summary>
        [TestMethod()]
        public void Update_ShouldApplyProgress()
        {
            // Arrange
            var bar = CreateBar(UIProgressBarDescription.Default());
            bar.Active = true;
            bar.ProgressValue = 0.25f;

            // Act
            bar.Update(default);

            // Assert
            Assert.AreEqual(0.25f, ((Sprite)bar.GetChildren()[0]).Percentage1, "The sprite percentage must be applied");
        }

        /// <summary>
        /// An inactive progress bar must not apply the progress
        /// </summary>
        [TestMethod()]
        public void Update_Inactive_ShouldNotApplyProgress()
        {
            // Arrange
            var bar = CreateBar(UIProgressBarDescription.Default());
            bar.Active = false;
            bar.ProgressValue = 0.75f;

            // Act
            bar.Update(default);

            // Assert
            Assert.AreEqual(0f, ((Sprite)bar.GetChildren()[0]).Percentage1, "The sprite percentage must not be applied");
        }
    }
}