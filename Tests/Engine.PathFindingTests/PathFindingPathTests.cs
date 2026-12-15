using Engine.Mathematics;
using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests for PathFindingPath
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class PathFindingPathTests
    {
        [TestMethod()]
        public void DefaultConstructorIsEmpty()
        {
            var path = new PathFindingPath();

            Assert.AreEqual(0, path.Count);
            Assert.IsEmpty(path.GetPositions());
            Assert.IsEmpty(path.GetNormals());
        }

        [TestMethod()]
        public void ConstructorRequiresTwoPoints()
        {
            Assert.ThrowsExactly<ArgumentException>(() =>
            {
                _ = new PathFindingPath([new Vector3(0f, 0f, 0f)], null);
            });
        }

        [TestMethod()]
        public void ConstructorThrowsWhenPositionsIsNull()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
            {
                _ = new PathFindingPath(null, null);
            });
        }

        [TestMethod()]
        public void ConstructorDefaultsNormalsToUp()
        {
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)], null);

            Assert.AreEqual(2, path.Count);
            Assert.HasCount(2, path.GetNormals());
            Assert.AreEqual(Vector3.Up, path.GetNormals()[0]);
            Assert.AreEqual(Vector3.Up, path.GetNormals()[1]);
        }

        [TestMethod()]
        public void ConstructorUsesProvidedNormals()
        {
            var normals = new Vector3[] { Vector3.UnitY * -1f, new(0f, 1f, 0f) };
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)], normals);

            Assert.AreEqual(normals[0], path.GetNormals()[0]);
            Assert.AreEqual(normals[1], path.GetNormals()[1]);
        }

        [TestMethod()]
        public void ConstructorThrowsWhenNormalsCountDiffers()
        {
            Assert.ThrowsExactly<ArgumentException>(() =>
            {
                _ = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f)], [Vector3.Up]);
            });
        }

        [TestMethod()]
        public void GetPositionsReturnsCopy()
        {
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)], null);
            Vector3[] positions = path.GetPositions();

            positions[0] = new Vector3(5f, 5f, 5f);

            Assert.AreEqual(new Vector3(0f, 0f, 0f), path.GetPositions()[0]);
        }

        [TestMethod()]
        public void AddControlPoint()
        {
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)], null);

            path.AddControlPoint(new Vector3(2f, 0f, 0f), Vector3.ForwardLH);

            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(new Vector3(2f, 0f, 0f), path.GetPositions()[2]);
            Assert.AreEqual(Vector3.ForwardLH, path.GetNormals()[2]);
        }

        [TestMethod()]
        public void InsertControlPoint()
        {
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f)], null);

            path.InsertControlPoint(1, new Vector3(1f, 0f, 0f), Vector3.Up);

            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(new Vector3(1f, 0f, 0f), path.GetPositions()[1]);
            Assert.AreEqual(Vector3.Up, path.GetNormals()[1]);
        }

        [TestMethod()]
        public void RemoveControlPoint()
        {
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f)], null);

            path.RemoveControlPoint(1);

            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(new Vector3(2f, 0f, 0f), path.GetPositions()[1]);
            Assert.HasCount(2, path.GetNormals());
        }

        [TestMethod()]
        public void Clear()
        {
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)], null);

            path.Clear();

            Assert.AreEqual(0, path.Count);
            Assert.IsEmpty(path.GetNormals());
        }

        [TestMethod()]
        public void RefinePathWithZeroDeltaDoesNothing()
        {
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f)], null);

            path.RefinePath(0f);

            Assert.AreEqual(2, path.Count);

            path.RefinePath(-1f);

            Assert.AreEqual(2, path.Count);
        }

        [TestMethod()]
        public void RefinePathWithSinglePointDoesNothing()
        {
            var path = new PathFindingPath();
            path.AddControlPoint(new Vector3(0f, 0f, 0f), Vector3.Up);

            path.RefinePath(1f);

            Assert.AreEqual(1, path.Count);
        }

        [TestMethod()]
        public void RefinePathInterpolates()
        {
            var path = new PathFindingPath(
            [
                new Vector3(0f, 0f, 0f),
                new Vector3(10f, 0f, 0f),
                new Vector3(10f, 0f, 10f),
            ], null);

            path.RefinePath(2f);

            Vector3[] positions = path.GetPositions();
            Vector3[] normals = path.GetNormals();

            Assert.IsGreaterThan(3, positions.Length);
            Assert.HasCount(positions.Length, normals);
            Assert.AreEqual(new Vector3(0f, 0f, 0f), positions[0]);
            Assert.AreEqual(Vector3.Up, normals[0]);

            foreach (Vector3 p in positions)
            {
                Assert.IsTrue(p.X >= 0f && p.X <= 10.01f);
            }
        }

        [TestMethod()]
        public void RefinePathWithExactDelta()
        {
            var path = new PathFindingPath([new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f)], null);

            path.RefinePath(4f);

            // The algorithm walks the segment in exact steps and then appends the end point
            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(new Vector3(4f, 0f, 0f), path.GetPositions()[2]);
        }
    }
}