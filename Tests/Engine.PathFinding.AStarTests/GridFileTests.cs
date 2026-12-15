using Engine.Mathematics;
using Engine.PathFinding.AStar;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Tests for <see cref="GridFile"/> hashing, conversion and disk round-trips.
    /// </summary>
    [TestClass]
    public class GridFileTests
    {
        private static Grid BuildGrid()
        {
            var grid = new Grid(new GridGenerationSettings(), new GridInput(TestGeometry.Ground));
            grid.SetNodes([
                new GridNode(new Vector3(10, 0, 10), new Vector3(0, 0, 10),
                    new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(5, 0, 5), 1f),
            ]);
            return grid;
        }

        [TestMethod]
        public void GetHash_SameGeometry_IsDeterministic()
        {
            var settings = new GridGenerationSettings();

            var first = GridFile.GetHash(settings, TestGeometry.Ground());
            var second = GridFile.GetHash(settings, TestGeometry.Ground());

            Assert.AreEqual(first, second);
            Assert.IsNotEmpty(first);
        }

        [TestMethod]
        public void GetHash_DifferentGeometry_Differs()
        {
            var settings = new GridGenerationSettings();

            var ground = GridFile.GetHash(settings, TestGeometry.Ground());
            var other = GridFile.GetHash(settings,
            [
                new Triangle(new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1)),
            ]);

            Assert.AreNotEqual(ground, other);
        }

        [TestMethod]
        public void FromGrid_CapturesNodesAndHash()
        {
            using var grid = BuildGrid();

            var file = GridFile.FromGrid(grid);

            Assert.HasCount(1, file.Nodes);
            Assert.IsNotEmpty(file.Hash);
            Assert.IsNotNull(file.Settings);
        }

        [TestMethod]
        public void FromGraphFile_RebuildsInitializedGrid()
        {
            using var grid = BuildGrid();
            var file = GridFile.FromGrid(grid);

            using var rebuilt = GridFile.FromGraphFile(file, new GridInput(TestGeometry.Ground));

            Assert.IsTrue(rebuilt.Initialized);
            Assert.HasCount(1, rebuilt.GetNodes());
        }

        [TestMethod]
        public void CompressDecompress_RoundTrips()
        {
            using var grid = BuildGrid();
            var file = GridFile.FromGrid(grid);

            byte[] buffer = file.Compress();
            var restored = buffer.Decompress<GridFile>();

            Assert.AreEqual(file.Hash, restored.Hash);
            Assert.HasCount(1, restored.Nodes);
        }

        [TestMethod]
        public void SaveLoad_RoundTripsThroughDisk()
        {
            string fileName = Path.GetTempFileName();

            try
            {
                using (var grid = BuildGrid())
                {
                    GridFile.Save(fileName, grid);
                }

                Assert.IsGreaterThan(0, new FileInfo(fileName).Length, "Saved file must not be empty");

                var loaded = GridFile.Load(fileName);

                Assert.IsNotEmpty(loaded.Hash);
                Assert.HasCount(1, loaded.Nodes);
            }
            finally
            {
                File.Delete(fileName);
            }
        }
    }
}