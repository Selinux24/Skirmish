using Engine.Mathematics;
using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests the pathfinder registration and selection manager.
    /// </summary>
    [TestClass()]
    public class GamePathFinderManagerTests
    {
        private IPathFinder previousCurrent;

        [TestInitialize]
        public void SetupTest()
        {
            previousCurrent = GamePathFinderManager.Current;
            GamePathFinderManager.Current = null;
        }

        [TestCleanup]
        public void CleanupTest()
        {
            GamePathFinderManager.Current = previousCurrent;
        }

        [TestMethod]
        public void RegisterPathFinder_FirstBecomesCurrent()
        {
            // Unique name: the manager registry is static and shared across tests.
            Assert.IsTrue(GamePathFinderManager.RegisterPathFinder<FirstPathFinder>());
            Assert.AreEqual("First", GamePathFinderManager.Current.Name);
        }

        [TestMethod]
        public void RegisterPathFinder_DuplicateNameFails()
        {
            Assert.IsTrue(GamePathFinderManager.RegisterPathFinder<DuplicatePathFinder>());
            Assert.IsFalse(GamePathFinderManager.RegisterPathFinder<DuplicatePathFinder>());
        }

        [TestMethod]
        public void Use_SelectsRegisteredBackend()
        {
            GamePathFinderManager.RegisterPathFinder<AlphaPathFinder>();
            GamePathFinderManager.RegisterPathFinder<BetaPathFinder>();

            Assert.IsTrue(GamePathFinderManager.Use("Beta"));
            Assert.AreEqual("Beta", GamePathFinderManager.Current.Name);

            Assert.IsFalse(GamePathFinderManager.Use("Nope"));
            Assert.AreEqual("Beta", GamePathFinderManager.Current.Name);
        }

        [TestMethod]
        public void Groups_NotSupportedByDefault()
        {
            IPathFinder backend = new AlphaPathFinder();

            Assert.IsFalse(backend.SupportsGroups);
            Assert.Throws<NotSupportedException>(() => backend.CreateGroupManaged(null, new AgentType(), 1));
            Assert.Throws<NotSupportedException>(() => backend.CreateGroupCustom(null, new AgentType(), 1));
        }

        [TestMethod]
        public void Names_ContainsRegistered()
        {
            GamePathFinderManager.RegisterPathFinder<AlphaPathFinder>();
            GamePathFinderManager.RegisterPathFinder<BetaPathFinder>();

            Assert.Contains("Alpha", GamePathFinderManager.Names.ToList());
            Assert.Contains("Beta", GamePathFinderManager.Names.ToList());
        }
    }

    sealed class AlphaPathFinder : IPathFinder
    {
        public string Name => "Alpha";
        public PathFinderSettings CreateSettings() => new TestSettings();
        public PathFinderInput CreateGeometryInput(Func<Triangle[]> trianglesFunc) => new TestPathFinderInput(trianglesFunc);
    }

    sealed class BetaPathFinder : IPathFinder
    {
        public string Name => "Beta";
        public PathFinderSettings CreateSettings() => new TestSettings();
        public PathFinderInput CreateGeometryInput(Func<Triangle[]> trianglesFunc) => new TestPathFinderInput(trianglesFunc);
    }

    sealed class FirstPathFinder : IPathFinder
    {
        public string Name => "First";
        public PathFinderSettings CreateSettings() => new TestSettings();
        public PathFinderInput CreateGeometryInput(Func<Triangle[]> trianglesFunc) => new TestPathFinderInput(trianglesFunc);
    }

    sealed class DuplicatePathFinder : IPathFinder
    {
        public string Name => "Duplicate";
        public PathFinderSettings CreateSettings() => new TestSettings();
        public PathFinderInput CreateGeometryInput(Func<Triangle[]> trianglesFunc) => new TestPathFinderInput(trianglesFunc);
    }
}