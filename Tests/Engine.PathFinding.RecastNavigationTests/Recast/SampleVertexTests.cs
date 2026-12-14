using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Unit tests for the internal SampleVertex struct.
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class SampleVertexTests
    {
        [TestMethod]
        public void Constructor_SetsAllFields()
        {
            var v = new SampleVertex(1, 2, 3, true);

            Assert.AreEqual(1, v.X);
            Assert.AreEqual(2, v.Y);
            Assert.AreEqual(3, v.Z);
            Assert.IsTrue(v.Added);
        }

        [TestMethod]
        public void Added_IsSettable()
        {
            var v = new SampleVertex(0, 0, 0, false)
            {
                Added = true
            };

            Assert.IsTrue(v.Added);
        }

        [TestMethod]
        public void ToString_IncludesAllFields()
        {
            var v = new SampleVertex(4, 5, 6, true);

            string s = v.ToString();

            Assert.Contains("X: 4", s);
            Assert.Contains("Y: 5", s);
            Assert.Contains("Z: 6", s);
            Assert.Contains("Added: True", s);
        }
    }
}