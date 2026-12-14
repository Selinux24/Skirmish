using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class CrowdAgentAnimationTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void Animation_SetAndGetAllProperties()
        {
            var a = new CrowdAgentAnimation
            {
                Active = true,
                InitPos = new Vector3(1f, 2f, 3f),
                StartPos = new Vector3(4f, 5f, 6f),
                EndPos = new Vector3(7f, 8f, 9f),
                PolyRef = 42,
                T = 0.5f,
                TMax = 1f,
            };

            Assert.IsTrue(a.Active);
            Assert.AreEqual(1f, a.InitPos.X);
            Assert.AreEqual(3f, a.InitPos.Z);
            Assert.AreEqual(4f, a.StartPos.X);
            Assert.AreEqual(6f, a.StartPos.Z);
            Assert.AreEqual(7f, a.EndPos.X);
            Assert.AreEqual(9f, a.EndPos.Z);
            Assert.AreEqual(42, a.PolyRef);
            Assert.AreEqual(0.5f, a.T);
            Assert.AreEqual(1f, a.TMax);
        }

        [TestMethod()]
        public void Animation_Defaults()
        {
            var a = new CrowdAgentAnimation();
            Assert.IsFalse(a.Active);
            Assert.AreEqual(0, a.PolyRef);
            Assert.AreEqual(0f, a.T);
            Assert.AreEqual(0f, a.TMax);
        }
    }
}