using Engine.Mathematics;
using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests for PathFinderInput
    /// </summary>
    [TestClass()]
    public class PathFinderInputTests
    {
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }
        static Triangle[] CreateTriangles()
        {
            return [
                new Triangle(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f)),
                new Triangle(new Vector3(50f, 0f, 50f), new Vector3(51f, 0f, 50f), new Vector3(50f, 0f, 51f)),
            ];
        }

        static TestPathFinderInput CreateInput()
        {
            return new TestPathFinderInput(CreateTriangles);
        }

        [TestMethod()]
        public void GetTrianglesWithoutBounds()
        {
            var input = CreateInput();

            Triangle[] tris = input.GetTriangles(null);

            Assert.HasCount(2, tris);
            Assert.AreEqual(new Vector3(0f, 0f, 0f), input.BoundingBox.Minimum);
        }

        [TestMethod()]
        public void GetTrianglesWithBounds()
        {
            var input = CreateInput();
            var bounds = new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(2f, 2f, 2f));

            Triangle[] tris = input.GetTriangles(bounds);

            Assert.HasCount(1, tris);
        }

        [TestMethod()]
        public async Task GetTrianglesAsyncWithoutBounds()
        {
            var input = CreateInput();

            Triangle[] tris = await input.GetTrianglesAsync(null, TestContext.CancellationToken);

            Assert.HasCount(2, tris);
            Assert.AreEqual(new Vector3(0f, 0f, 0f), input.BoundingBox.Minimum);
        }

        [TestMethod()]
        public async Task GetTrianglesAsyncWithBounds()
        {
            var input = CreateInput();
            var bounds = new BoundingBox(new Vector3(40f, -1f, 40f), new Vector3(60f, 2f, 60f));

            Triangle[] tris = await input.GetTrianglesAsync(bounds, TestContext.CancellationToken);

            Assert.HasCount(1, tris);
        }

        [TestMethod()]
        public void GetTrianglesWithoutSourceFunction()
        {
            var input = new TestPathFinderInput();

            Assert.IsEmpty(input.GetTriangles(null));
            Assert.IsEmpty(input.GetTrianglesAsync(null, TestContext.CancellationToken).Result);
        }

        [TestMethod()]
        public void AddAreaNullReturnsMinusOne()
        {
            var input = CreateInput();

            Assert.AreEqual(-1, input.AddArea(null));
            Assert.IsEmpty(input.GetAreas());
        }

        [TestMethod()]
        public void AddAreaAndGetArea()
        {
            var input = CreateInput();
            var area = new GraphAreaBox(new Vector3(0f, 0f, 0f), new Vector3(1f, 1f, 1f));

            int id = input.AddArea(area);

            Assert.AreEqual(area.Id, id);
            Assert.HasCount(1, input.GetAreas());
            Assert.AreSame(area, input.GetArea(id));
            Assert.IsNull(input.GetArea(id + 1));
        }

        [TestMethod()]
        public void AddAreaLimit()
        {
            var input = CreateInput();

            for (int i = 0; i < PathFinderInput.MaxAreas; i++)
            {
                input.AddArea(new GraphAreaBox());
            }

            Assert.HasCount(PathFinderInput.MaxAreas, input.GetAreas());
            Assert.AreEqual(-1, input.AddArea(new GraphAreaBox()));
            Assert.HasCount(PathFinderInput.MaxAreas, input.GetAreas());
        }

        [TestMethod()]
        public void RemoveArea()
        {
            var input = CreateInput();
            var area = new GraphAreaBox();
            int id = input.AddArea(area);

            input.RemoveArea(id);

            Assert.IsEmpty(input.GetAreas());
        }

        [TestMethod()]
        public void ClearAreas()
        {
            var input = CreateInput();
            input.AddArea(new GraphAreaBox());
            input.AddArea(new GraphAreaCylinder());

            input.ClearAreas();

            Assert.IsEmpty(input.GetAreas());
        }

        [TestMethod()]
        public void AddConnection()
        {
            var input = CreateInput();

            int id = input.AddConnection(new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f), 1.5f, true, TestAreaType.Ground, TestAreaFlag.Walkable);

            Assert.IsGreaterThan(0, id);
            Assert.AreEqual(1, input.GetConnectionCount());

            IGraphConnection connection = input.GetConnection(id);
            Assert.AreEqual(new Vector3(1f, 0f, 0f), connection.Start);
            Assert.AreEqual(new Vector3(2f, 0f, 0f), connection.End);
            Assert.AreEqual(1.5f, connection.Radius);
            Assert.IsTrue(connection.BiDirectional);
            Assert.AreEqual((int)TestAreaType.Ground, connection.GetAreaType());
            Assert.AreEqual((int)TestAreaFlag.Walkable, connection.GetFlagType());
        }

        [TestMethod()]
        public void AddConnectionLimit()
        {
            var input = CreateInput();

            for (int i = 0; i < PathFinderInput.MaxConnections; i++)
            {
                input.AddConnection(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), 1f, false, TestAreaType.Ground, TestAreaFlag.Walkable);
            }

            Assert.AreEqual(PathFinderInput.MaxConnections, input.GetConnectionCount());
            Assert.AreEqual(-1, input.AddConnection(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), 1f, false, TestAreaType.Ground, TestAreaFlag.Walkable));
        }

        [TestMethod()]
        public void RemoveConnection()
        {
            var input = CreateInput();
            int id = input.AddConnection(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), 1f, false, TestAreaType.Ground, TestAreaFlag.Walkable);

            input.RemoveConnection(id);

            Assert.AreEqual(0, input.GetConnectionCount());
            Assert.IsNull(input.GetConnection(id));
        }

        [TestMethod()]
        public void GetConnectionsAndClear()
        {
            var input = CreateInput();
            input.AddConnection(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), 1f, false, TestAreaType.Ground, TestAreaFlag.Walkable);
            input.AddConnection(new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f), 1f, true, TestAreaType.Water, TestAreaFlag.Blocked);

            Assert.HasCount(2, input.GetConnections());

            input.ClearConnections();

            Assert.AreEqual(0, input.GetConnectionCount());
            Assert.IsEmpty(input.GetConnections());
        }
    }
}