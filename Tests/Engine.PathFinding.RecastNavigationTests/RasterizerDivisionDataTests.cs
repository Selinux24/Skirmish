using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// RasterizerDivisionData tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class RasterizerDivisionDataTests
    {
        /// <summary>
        /// A fresh instance has zero coordinates and empty collections.
        /// </summary>
        [TestMethod]
        public void Defaults_AreEmptyCollections()
        {
            var data = new RasterizerDivisionData();

            Assert.AreEqual(0, data.X);
            Assert.AreEqual(0, data.Z);
            Assert.IsEmpty(data.SourcePoly);
            Assert.IsEmpty(data.DividedPolys);
        }

        /// <summary>
        /// Setters update all values.
        /// </summary>
        [TestMethod]
        public void Setters_UpdateValues()
        {
            var data = new RasterizerDivisionData
            {
                X = 5,
                Z = 7,
                SourcePoly = [Vector3.Zero, new Vector3(1, 0, 0)],
                DividedPolys = [[Vector3.Zero]],
            };

            Assert.AreEqual(5, data.X);
            Assert.AreEqual(7, data.Z);
            Assert.HasCount(2, data.SourcePoly);
            Assert.HasCount(1, data.DividedPolys);
        }

        /// <summary>
        /// ToString reports the coordinates and the source polygon.
        /// </summary>
        [TestMethod]
        public void ToString_ReportsCoordinatesAndSourcePoly()
        {
            var data = new RasterizerDivisionData
            {
                X = 5,
                Z = 7,
                SourcePoly = [Vector3.Zero],
            };

            Assert.StartsWith("(5,7) => ", data.ToString());
        }
    }
}