using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class PathQueryTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void Properties_SetAndGet()
        {
            var q = new PathQuery
            {
                R = 5,
                StartPos = new Vector3(1f, 2f, 3f),
                EndPos = new Vector3(4f, 5f, 6f),
                StartRef = 10,
                EndRef = 20,
                Status = Status.DT_SUCCESS,
                KeepAlive = 3,
            };

            Assert.AreEqual(5, q.R);
            Assert.AreEqual(1f, q.StartPos.X);
            Assert.AreEqual(2f, q.StartPos.Y);
            Assert.AreEqual(3f, q.StartPos.Z);
            Assert.AreEqual(4f, q.EndPos.X);
            Assert.AreEqual(6f, q.EndPos.Z);
            Assert.AreEqual(10, q.StartRef);
            Assert.AreEqual(20, q.EndRef);
            Assert.AreEqual(Status.DT_SUCCESS, q.Status);
            Assert.AreEqual(3, q.KeepAlive);
        }

        [TestMethod()]
        public void ToString_FormatsQuery()
        {
            var q = new PathQuery
            {
                R = 7,
                StartPos = new Vector3(0f, 0f, 0f),
                EndPos = new Vector3(1f, 1f, 1f),
            };

            var s = q.ToString();
            Assert.Contains("Poly(7)", s);
        }
    }
}