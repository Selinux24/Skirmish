using Engine.Mathematics;
using Engine.PathFinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Tests for graph areas, connections and update states
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class GraphTests
    {
        [TestMethod()]
        public void GraphAreaBoxDefaultConstructor()
        {
            var area = new GraphAreaBox();

            Assert.IsGreaterThan(0, area.Id);
            Assert.AreEqual(0, area.GetAreaType());
            Assert.AreEqual(new BoundingBox(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)), area.GetBounds());
        }

        [TestMethod()]
        public void GraphAreaBoxMinMaxConstructor()
        {
            var area = new GraphAreaBox(new Vector3(-1f, -2f, -3f), new Vector3(1f, 2f, 3f));

            Assert.AreEqual(new Vector3(-1f, -2f, -3f), area.BMin);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), area.BMax);

            BoundingBox bounds = area.GetBounds();
            Assert.AreEqual(new Vector3(-1f, -2f, -3f), bounds.Minimum);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), bounds.Maximum);
        }

        [TestMethod()]
        public void GraphAreaBoxBoundingBoxConstructor()
        {
            var box = new BoundingBox(new Vector3(-1f, -1f, -1f), new Vector3(2f, 2f, 2f));
            var area = new GraphAreaBox(box);

            Assert.AreEqual(box.Minimum, area.BMin);
            Assert.AreEqual(box.Maximum, area.BMax);
            Assert.AreEqual(box, area.GetBounds());
        }

        [TestMethod()]
        public void GraphAreaBoxToString()
        {
            var area = new GraphAreaBox(new Vector3(0f, 0f, 0f), new Vector3(1f, 1f, 1f));
            area.SetAreaType(3);

            string text = area.ToString();

            Assert.Contains("AreaType 3", text);
            Assert.Contains(area.Id.ToString(), text);
        }

        [TestMethod()]
        public void GraphAreaBoxAreaTypes()
        {
            var area = new GraphAreaBox();

            area.SetAreaType((int)TestAreaType.Water);
            Assert.AreEqual((int)TestAreaType.Water, area.GetAreaType());
            Assert.AreEqual(TestAreaType.Water, area.GetAreaType<TestAreaType>());

            area.SetAreaType(TestAreaType.Ground);
            Assert.AreEqual((int)TestAreaType.Ground, area.GetAreaType());
        }

        [TestMethod()]
        public void GraphAreaIdsIncrement()
        {
            var a1 = new GraphAreaBox();
            var a2 = new GraphAreaBox();

            Assert.IsGreaterThan(a1.Id, a2.Id);
        }

        [TestMethod()]
        public void GraphAreaCylinderBounds()
        {
            BoundingBox bounds = GraphAreaCylinder.GetCylinderBounds(new Vector3(1f, 2f, 3f), 2f, 4f);

            Assert.AreEqual(new Vector3(-1f, 2f, 1f), bounds.Minimum);
            Assert.AreEqual(new Vector3(3f, 6f, 5f), bounds.Maximum);
        }

        [TestMethod()]
        public void GraphAreaCylinderConstructorAndBounds()
        {
            var area = new GraphAreaCylinder(new Vector3(0f, 0f, 0f), 1.5f, 2f);

            Assert.AreEqual(1.5f, area.Radius);
            Assert.AreEqual(2f, area.Height);
            Assert.AreEqual(new Vector3(0f, 0f, 0f), area.Center);

            BoundingBox bounds = area.GetBounds();
            Assert.AreEqual(new Vector3(-1.5f, 0f, -1.5f), bounds.Minimum);
            Assert.AreEqual(new Vector3(1.5f, 2f, 1.5f), bounds.Maximum);
        }

        [TestMethod()]
        public void GraphAreaCylinderFromCylinder()
        {
            var cylinder = new BoundingCylinder(new Vector3(1f, 1f, 1f), 3f, 5f);
            var area = new GraphAreaCylinder(cylinder);

            Assert.AreEqual(cylinder.Center, area.Center);
            Assert.AreEqual(cylinder.Radius, area.Radius);
            Assert.AreEqual(cylinder.Height, area.Height);
        }

        [TestMethod()]
        public void GraphAreaCylinderToString()
        {
            var area = new GraphAreaCylinder(new Vector3(1f, 1f, 1f), 2f, 3f);

            Assert.Contains("Radius 2", area.ToString());
            Assert.Contains("Height 3", area.ToString());
        }

        [TestMethod()]
        public void GraphAreaPolygonRequiresThreeVertices()
        {
            Assert.ThrowsExactly<ArgumentException>(() =>
            {
                _ = new GraphAreaPolygon([new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)], 0f, 1f);
            });
        }

        [TestMethod()]
        public void GraphAreaPolygonConstructor()
        {
            var vertices = new Vector3[]
            {
                new(-2f, 0f, -2f),
                new(2f, 0f, -2f),
                new(0f, 0f, 2f),
            };
            var area = new GraphAreaPolygon(vertices, -1f, 4f);

            Assert.HasCount(3, area.Vertices);
            Assert.AreEqual(-1f, area.MinHeight);
            Assert.AreEqual(4f, area.MaxHeight);

            BoundingBox bounds = area.GetBounds();
            Assert.AreEqual(new Vector3(-2f, -1f, -2f), bounds.Minimum);
            Assert.AreEqual(new Vector3(2f, 4f, 2f), bounds.Maximum);
        }

        [TestMethod()]
        public void GraphAreaPolygonBounds()
        {
            var vertices = new Vector3[]
            {
                new(1f, 5f, 1f),
                new(3f, 7f, 3f),
            };

            BoundingBox bounds = GraphAreaPolygon.GetPolygonBounds(vertices, 0f, 2f);

            Assert.AreEqual(new Vector3(1f, 0f, 1f), bounds.Minimum);
            Assert.AreEqual(new Vector3(3f, 2f, 3f), bounds.Maximum);
        }

        [TestMethod()]
        public void GraphAreaPolygonDefaultToString()
        {
            var area = new GraphAreaPolygon();

            Assert.IsNull(area.Vertices);
            Assert.Contains("MinHeight 0", area.ToString());
        }

        [TestMethod()]
        public void GraphAreaPolygonDefaultGetBoundsReturnsEmpty()
        {
            var area = new GraphAreaPolygon();

            Assert.AreEqual(default, area.GetBounds());
        }

        [TestMethod()]
        public void GraphConnectionDefaults()
        {
            var connection = new GraphConnection();

            Assert.IsGreaterThan(0, connection.Id);
            Assert.AreEqual(new Vector3(0f, 0f, 0f), connection.Start);
            Assert.AreEqual(new Vector3(0f, 0f, 0f), connection.End);
            Assert.AreEqual(0f, connection.Radius);
            Assert.IsFalse(connection.BiDirectional);
            Assert.AreEqual(0, connection.GetAreaType());
            Assert.AreEqual(0, connection.GetFlagType());
        }

        [TestMethod()]
        public void GraphConnectionProperties()
        {
            var connection = new GraphConnection
            {
                Start = new Vector3(1f, 2f, 3f),
                End = new Vector3(4f, 5f, 6f),
                Radius = 0.75f,
                BiDirectional = true,
            };

            Assert.AreEqual(new Vector3(1f, 2f, 3f), connection.Start);
            Assert.AreEqual(new Vector3(4f, 5f, 6f), connection.End);
            Assert.AreEqual(0.75f, connection.Radius);
            Assert.IsTrue(connection.BiDirectional);
        }

        [TestMethod()]
        public void GraphConnectionEnumTypes()
        {
            var connection = new GraphConnection();

            connection.SetAreaType(TestAreaType.Water);
            connection.SetFlagType(TestAreaFlag.Blocked);

            Assert.AreEqual((int)TestAreaType.Water, connection.GetAreaType());
            Assert.AreEqual(TestAreaType.Water, connection.GetAreaType<TestAreaType>());
            Assert.AreEqual((int)TestAreaFlag.Blocked, connection.GetFlagType());
            Assert.AreEqual(TestAreaFlag.Blocked, connection.GetFlagType<TestAreaFlag>());
        }

        [TestMethod()]
        public void GraphConnectionIdsIncrement()
        {
            var c1 = new GraphConnection();
            var c2 = new GraphConnection();

            Assert.IsGreaterThan(c1.Id, c2.Id);
            Assert.IsGreaterThanOrEqualTo(1000, c1.Id);
        }

        [TestMethod()]
        public void GraphUpdateStatesValues()
        {
            Assert.AreEqual(0, (int)GraphUpdateStates.None);
            Assert.AreEqual(1, (int)GraphUpdateStates.Updating);
            Assert.AreEqual(2, (int)GraphUpdateStates.Updated);
        }
    }
}