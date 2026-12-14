using Engine.PathFinding.RecastNavigation.Recast;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests.Recast
{
    /// <summary>
    /// Test class for CompactSpan unit tests
    /// </summary>
    [TestClass]
    public sealed class CompactSpanTests
    {
        [TestMethod]
        public void Default_HasExpectedValues()
        {
            var cs = CompactSpan.Default;

            Assert.AreEqual(0, cs.Y);
            Assert.AreEqual(0, cs.Reg);
            Assert.AreEqual(24, cs.Con);
            Assert.AreEqual(8, cs.H);
        }

        [TestMethod]
        public void Properties_SetAndGet()
        {
            var cs = new CompactSpan { Y = 3, Reg = 7, Con = 11, H = 5 };

            Assert.AreEqual(3, cs.Y);
            Assert.AreEqual(7, cs.Reg);
            Assert.AreEqual(11, cs.Con);
            Assert.AreEqual(5, cs.H);
        }

        [TestMethod]
        public void GetCon_ReturnsTrueForConnectedDirection()
        {
            // Con = 24 packs dir0 = 24 (connected). Other directions decode to 0.
            var cs = new CompactSpan { Con = 24 };

            Assert.IsTrue(cs.GetCon(0, out int con0));
            Assert.AreEqual(24, con0);
        }

        [TestMethod]
        public void GetCon_ReturnsFalseWhenNotConnected()
        {
            // Pack direction 0 with the not-connected sentinel (0x3f).
            var cs = new CompactSpan();
            cs.SetCon(0, 0x3f);

            Assert.IsFalse(cs.GetCon(0, out _));
        }

        [TestMethod]
        public void SetCon_StoresIndexInDirection()
        {
            var cs = new CompactSpan();
            cs.SetCon(1, 5);

            Assert.IsTrue(cs.GetCon(1, out int con));
            Assert.AreEqual(5, con);
            // Other directions remain disconnected (default zero packs decode to 0 which is connected,
            // so only verify the set direction).
        }

        [TestMethod]
        public void Disconnect_MarksDirectionNotConnected()
        {
            var cs = new CompactSpan();
            cs.SetCon(2, 3);
            Assert.IsTrue(cs.GetCon(2, out _));

            cs.Disconnect(2);
            Assert.IsFalse(cs.GetCon(2, out _));
        }

        [TestMethod]
        public void IterateSpanConnections_YieldsConnectedDirections()
        {
            var cs = new CompactSpan();
            cs.SetCon(0, 4);
            cs.SetCon(2, 9);
            cs.Disconnect(1);
            cs.Disconnect(3);

            var connections = cs.IterateSpanConnections().ToList();

            Assert.HasCount(2, connections);
            Assert.AreEqual(0, connections[0].dir);
            Assert.AreEqual(4, connections[0].con);
            Assert.AreEqual(2, connections[1].dir);
            Assert.AreEqual(9, connections[1].con);
        }

        [TestMethod]
        public void IterateSpanConnections_AllDisconnected_YieldsEmpty()
        {
            var cs = new CompactSpan();
            for (int dir = 0; dir < 4; dir++)
            {
                cs.Disconnect(dir);
            }

            Assert.IsEmpty(cs.IterateSpanConnections());
        }

        [TestMethod]
        public void ToString_ReportsAllFields()
        {
            var cs = new CompactSpan { Y = 1, Reg = 2, Con = 3, H = 4 };

            Assert.Contains("Lower Extent 1", cs.ToString());
            Assert.Contains("Region 2", cs.ToString());
            Assert.Contains("Connection 3", cs.ToString());
            Assert.Contains("Height 4", cs.ToString());
        }
    }
}