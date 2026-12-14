using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for PotentialDiagonal unit tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class PotentialDiagonalTests
    {
        [TestMethod]
        public void Properties_StoreValues()
        {
            var pd = new PotentialDiagonal
            {
                Vert = 3,
                Dist = 7,
            };

            Assert.AreEqual(3, pd.Vert);
            Assert.AreEqual(7, pd.Dist);
        }

        [TestMethod]
        public void DefaultComparer_OrdersByDistance()
        {
            var closer = new PotentialDiagonal { Vert = 1, Dist = 2 };
            var farther = new PotentialDiagonal { Vert = 2, Dist = 9 };

            Assert.AreEqual(-1, PotentialDiagonal.DefaultComparer(closer, farther));
            Assert.AreEqual(1, PotentialDiagonal.DefaultComparer(farther, closer));
            Assert.AreEqual(0, PotentialDiagonal.DefaultComparer(closer, new PotentialDiagonal { Vert = 5, Dist = 2 }));
        }

        [TestMethod]
        public void ToString_FormatsValues()
        {
            var pd = new PotentialDiagonal { Vert = 3, Dist = 7 };

            Assert.AreEqual("Vertex: 3; Distance: 7;", pd.ToString());
        }
    }
}