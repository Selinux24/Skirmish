using Engine.Mathematics;
using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests for <see cref="GridInput"/> graph creation, hashing and save/load.
    /// </summary>
    [TestClass]
    public class GridInputTests
    {
        private static GridInput NewInput() => new(TestGeometry.Ground);

        private static GridGenerationSettings Settings() => new();

        private static Grid BuildGrid()
        {
            var grid = new Grid(Settings(), NewInput());
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);
            return grid;
        }

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod]
        public void CreateGraph_BuildsInitializedGrid()
        {
            var input = NewInput();
            var graph = input.CreateGraph(Settings(), [new GridAgentType()]);

            Assert.IsInstanceOfType<Grid>(graph);
            Assert.IsTrue(((Grid)graph).Initialized);
        }

        [TestMethod]
        public async Task CreateGraphAsync_BuildsInitializedGrid()
        {
            var input = NewInput();
            var graph = await input.CreateGraphAsync(Settings(), [new GridAgentType()], TestContext.CancellationToken);

            Assert.IsInstanceOfType<Grid>(graph);
            Assert.IsTrue(((Grid)graph).Initialized);
        }

        [TestMethod]
        public void GetHash_IsDeterministic()
        {
            var input = NewInput();
            var settings = Settings();

            Assert.AreEqual(input.GetHash(settings), input.GetHash(settings));
        }

        [TestMethod]
        public async Task GetHashAsync_IsDeterministic()
        {
            var input = NewInput();
            var settings = Settings();

            Assert.AreEqual(await input.GetHashAsync(settings, TestContext.CancellationToken), await input.GetHashAsync(settings, TestContext.CancellationToken));
        }

        [TestMethod]
        public void Save_NonGridGraph_ThrowsArgumentException()
        {
            var input = NewInput();
            var mock = new Mock<IGraph>();

            Assert.ThrowsExactly<ArgumentException>(() => input.Save("unused.bin", mock.Object));
        }

        [TestMethod]
        public void SaveLoad_RoundTripsThroughDisk()
        {
            string fileName = Path.GetTempFileName();
            var input = NewInput();

            try
            {
                using (var grid = BuildGrid())
                {
                    input.Save(fileName, grid);
                }

                using var loaded = input.Load(fileName) as Grid;

                Assert.IsNotNull(loaded);
                Assert.IsTrue(loaded.Initialized);
                Assert.HasCount(1, loaded.GetNodes());
            }
            finally
            {
                File.Delete(fileName);
            }
        }

        [TestMethod]
        public void Load_MismatchedHash_ReturnsNull()
        {
            string fileName = Path.GetTempFileName();
            var input = NewInput();

            try
            {
                using (var grid = BuildGrid())
                {
                    input.Save(fileName, grid);
                }

                Assert.IsNull(input.Load(fileName, "a-different-hash"));
            }
            finally
            {
                File.Delete(fileName);
            }
        }

        [TestMethod]
        public void Refresh_IsNoOp()
        {
            var input = NewInput();
            var before = input.GetTriangles(null).Length;

            input.Refresh(Settings());

            Assert.HasCount(before, input.GetTriangles(null), "Refresh leaves geometry unchanged");
        }

        [TestMethod]
        public async Task RefreshAsync_Completes()
        {
            var input = NewInput();

            var task = input.RefreshAsync(Settings(), TestContext.CancellationToken);

            Assert.IsTrue(task.IsCompleted, "RefreshAsync completes synchronously");
            await task;
        }
    }
}