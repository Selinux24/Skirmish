using Engine;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.BuiltIn.UI
{
    /// <summary>
    /// Tests for the minimap description
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class UIMinimapDescriptionTests
    {
        /// <summary>
        /// The constructor must disable deferred and depth and use alpha blend
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldDisableDeferredAndDepth()
        {
            // Act
            var desc = new UIMinimapDescription();

            // Assert
            Assert.IsFalse(desc.DeferredEnabled, "Deferred must be disabled");
            Assert.IsFalse(desc.DepthEnabled, "Depth must be disabled");
            Assert.AreEqual(BlendModes.Alpha, desc.BlendMode, "Blend mode must be alpha");
            Assert.AreEqual((Color4)System.Drawing.Color.Black, desc.BackColor, "The back color must be black");
        }

        /// <summary>
        /// The properties must round trip through the setters and getters
        /// </summary>
        [TestMethod()]
        public void Properties_ShouldRoundTrip()
        {
            // Arrange
            var desc = new UIMinimapDescription();
            var area = new BoundingBox(new Vector3(-5, -5, -5), new Vector3(5, 5, 5));

            // Act
            desc.Top = 10;
            desc.Left = 20;
            desc.Width = 100;
            desc.Height = 50;
            desc.BackColor = new Color4(0.1f, 0.2f, 0.3f, 1f);
            desc.MinimapArea = area;

            // Assert
            Assert.AreEqual(10, desc.Top, "The top must round trip");
            Assert.AreEqual(20, desc.Left, "The left must round trip");
            Assert.AreEqual(100u, desc.Width, "The width must round trip");
            Assert.AreEqual(50u, desc.Height, "The height must round trip");
            Assert.AreEqual(new Color4(0.1f, 0.2f, 0.3f, 1f), desc.BackColor, "The back color must round trip");
            Assert.AreEqual(area, desc.MinimapArea, "The minimap area must round trip");
        }
    }
}