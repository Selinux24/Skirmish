using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PathFinding.RecastNavigationTests
{
    /// <summary>
    /// PathPoint tests
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class PathPointTests
    {
        private static Triangle[] _planeTriangles;
        private static Graph _graph;
        private static NavMesh _navMesh;
        private static int _validRef;

        [TestInitialize]
        public void Setup()
        {
            var plane = GeometryUtil.CreateXZPlane(10, 10, 0);
            _planeTriangles = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);

            var settings = BuildSettings.CreateDefault();
            var input = new InputGeometry(() => _planeTriangles);
            var description = new PathFinderDescription(settings, input, [GraphAgentType.Default]);
            _graph = description.Build() as Graph;
            _navMesh = _graph.GetAgents()[0].NavMesh;

            // Find a valid non-zero poly reference from a populated tile
            _validRef = 0;
            foreach (var tile in _navMesh.Tiles.Take(_navMesh.MaxTiles))
            {
                int r = _navMesh.GetTileRef(tile);
                if (_navMesh.IsValidPolyRef(r))
                {
                    _validRef = r;
                    break;
                }
            }
        }

        [TestCleanup]
        public void Cleanup()
        {
            _graph?.Dispose();
        }

        /// <summary>
        /// The constructor stores the reference and position.
        /// </summary>
        [TestMethod]
        public void Constructor_StoresReferenceAndPosition()
        {
            var pos = new Vector3(1, 2, 3);
            var point = new PathPoint(7, pos);

            Assert.AreEqual(7, point.Reference);
            Assert.AreEqual(1, point.Position.X);
            Assert.AreEqual(2, point.Position.Y);
            Assert.AreEqual(3, point.Position.Z);
        }

        /// <summary>
        /// ToString reports the reference followed by the position.
        /// </summary>
        [TestMethod]
        public void ToString_ReportsReferenceAndPosition()
        {
            var point = new PathPoint(5, Vector3.Zero);

            Assert.StartsWith("5 => ", point.ToString());
        }

        /// <summary>
        /// A valid reference with a finite position is valid.
        /// </summary>
        [TestMethod]
        public void IsValid_WithValidReferenceAndFinitePosition_ReturnsTrue()
        {
            Assert.AreNotEqual(0, _validRef, "Fixture must find a valid poly reference");

            var point = new PathPoint(_validRef, Vector3.Zero);

            Assert.IsTrue(point.IsValid(_navMesh));
        }

        /// <summary>
        /// Reference zero is never valid, so the point is invalid.
        /// </summary>
        [TestMethod]
        public void IsValid_WithInvalidReference_ReturnsFalse()
        {
            var point = new PathPoint(0, Vector3.Zero);

            Assert.IsFalse(point.IsValid(_navMesh));
        }

        /// <summary>
        /// An infinite position makes the point invalid regardless of the reference.
        /// </summary>
        [TestMethod]
        public void IsValid_WithInfinityPosition_ReturnsFalse()
        {
            var point = new PathPoint(_validRef, new Vector3(float.PositiveInfinity, 0, 0));

            Assert.IsFalse(point.IsValid(_navMesh));
        }
    }
}