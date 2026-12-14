using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// Test class for RasterizerTriangleData unit tests
    /// </summary>
    [TestClass]
    public sealed class RasterizerTriangleDataTests
    {
        /// <summary>
        /// A new instance starts with an empty division list.
        /// </summary>
        [TestMethod]
        public void Defaults_DivisionsEmpty()
        {
            var data = new RasterizerTriangleData();

            Assert.IsEmpty(data.Divisions);
        }

        /// <summary>
        /// Triangle and divisions can be assigned and read back.
        /// </summary>
        [TestMethod]
        public void SetTriangleAndDivisions()
        {
            var triangle = new Triangle(Vector3.Zero, new Vector3(1, 0, 0), new Vector3(0, 0, 1));
            var data = new RasterizerTriangleData { Triangle = triangle };

            Assert.AreEqual(triangle, data.Triangle);

            data.Divisions.Add(new RasterizerDivisionData { X = 1, Z = 2, SourcePoly = [Vector3.Zero] });

            Assert.HasCount(1, data.Divisions);
        }

        /// <summary>
        /// ToString combines the triangle and the division count.
        /// </summary>
        [TestMethod]
        public void ToString_FormatsTriangleAndDivisionCount()
        {
            var triangle = new Triangle(Vector3.Zero, new Vector3(1, 0, 0), new Vector3(0, 0, 1));
            var data = new RasterizerTriangleData { Triangle = triangle };

            string text = data.ToString();

            Assert.StartsWith(triangle.ToString(), text);
            Assert.Contains("0 divisions.", text);
        }
    }
}