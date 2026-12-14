using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// RasterizerSettings tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class RasterizerSettingsTests
    {
        /// <summary>
        /// Setting CellSize updates the inverse cell size.
        /// </summary>
        [TestMethod]
        public void CellSize_Setter_UpdatesInverseCellSize()
        {
            var settings = new RasterizerSettings { CellSize = 0.5f };

            Assert.AreEqual(0.5f, settings.CellSize);
            Assert.AreEqual(2f, settings.InverseCellSize);
        }

        /// <summary>
        /// Setting CellHeight updates the inverse cell height.
        /// </summary>
        [TestMethod]
        public void CellHeight_Setter_UpdatesInverseCellHeight()
        {
            var settings = new RasterizerSettings { CellHeight = 0.25f };

            Assert.AreEqual(0.25f, settings.CellHeight);
            Assert.AreEqual(4f, settings.InverseCellHeight);
        }

        /// <summary>
        /// The remaining properties set and get.
        /// </summary>
        [TestMethod]
        public void Properties_SetAndGet()
        {
            var bounds = new BoundingBox(Vector3.Zero, new Vector3(10, 10, 10));
            var settings = new RasterizerSettings
            {
                WalkableSlopeAngle = 45f,
                WalkableClimb = 3,
                Bounds = bounds,
                Width = 100,
                Height = 200,
            };

            Assert.AreEqual(45f, settings.WalkableSlopeAngle);
            Assert.AreEqual(3, settings.WalkableClimb);
            Assert.AreEqual(bounds, settings.Bounds);
            Assert.AreEqual(100, settings.Width);
            Assert.AreEqual(200, settings.Height);
        }
    }
}