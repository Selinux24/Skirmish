using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class OffMeshConnectionTests
    {
        [TestMethod]
        public void Properties_AreStored()
        {
            var con = new OffMeshConnection
            {
                Start = new Vector3(1, 2, 3),
                End = new Vector3(4, 5, 6),
                Rad = 1.5f,
                Poly = 2,
                Direction = OffMeshConnectionDirections.Bidirectional,
                Side = 1,
                UserId = 7,
            };

            Assert.AreEqual(1f, con.Start.X);
            Assert.AreEqual(2f, con.Start.Y);
            Assert.AreEqual(3f, con.Start.Z);
            Assert.AreEqual(4f, con.End.X);
            Assert.AreEqual(5f, con.End.Y);
            Assert.AreEqual(6f, con.End.Z);
            Assert.AreEqual(1.5f, con.Rad);
            Assert.AreEqual(2, con.Poly);
            Assert.AreEqual(OffMeshConnectionDirections.Bidirectional, con.Direction);
            Assert.AreEqual(1, con.Side);
            Assert.AreEqual(7, con.UserId);
        }

        [TestMethod]
        public void Properties_CanBeUpdated()
        {
            var con = new OffMeshConnection
            {
                Start = new Vector3(0, 0, 0),
                End = new Vector3(0, 0, 0),
            };

            con.Start = new Vector3(1, 1, 1);
            con.End = new Vector3(2, 2, 2);
            con.Rad = 0.5f;
            con.Poly = 9;
            con.Direction = OffMeshConnectionDirections.Unique;
            con.Side = 3;
            con.UserId = 11;

            Assert.AreEqual(1f, con.Start.X);
            Assert.AreEqual(2f, con.End.X);
            Assert.AreEqual(0.5f, con.Rad);
            Assert.AreEqual(9, con.Poly);
            Assert.AreEqual(OffMeshConnectionDirections.Unique, con.Direction);
            Assert.AreEqual(3, con.Side);
            Assert.AreEqual(11, con.UserId);
        }

        [TestMethod]
        public void IsBidirectional_ReturnsTrueForBidirectional()
        {
            var con = new OffMeshConnection { Direction = OffMeshConnectionDirections.Bidirectional };

            Assert.IsTrue(con.IsBidirectional());
        }

        [TestMethod]
        public void IsBidirectional_ReturnsFalseForUnique()
        {
            var con = new OffMeshConnection { Direction = OffMeshConnectionDirections.Unique };

            Assert.IsFalse(con.IsBidirectional());
        }

        [TestMethod]
        public void IsBidirectional_FollowsDirectionChanges()
        {
            var con = new OffMeshConnection { Direction = OffMeshConnectionDirections.Unique };

            con.Direction = OffMeshConnectionDirections.Bidirectional;
            Assert.IsTrue(con.IsBidirectional());

            con.Direction = OffMeshConnectionDirections.Unique;
            Assert.IsFalse(con.IsBidirectional());
        }

        [TestMethod]
        public void ToString_IncludesAllFields()
        {
            var con = new OffMeshConnection
            {
                Start = new Vector3(1, 2, 3),
                End = new Vector3(4, 5, 6),
                Rad = 2f,
                Poly = 2,
                Direction = OffMeshConnectionDirections.Bidirectional,
                Side = 1,
                UserId = 7,
            };

            string text = con.ToString();

            Assert.Contains("rad: 2", text);
            Assert.Contains("poly: 2", text);
            Assert.Contains("direction: Bidirectional", text);
            Assert.Contains("side: 1", text);
            Assert.Contains("userId: 7", text);
        }
    }
}