using Engine;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace EngineTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class Line3DTests
    {
        const float Tolerance = 1e-3f;

        public TestContext TestContext { get; set; }

        static void AssertLine(Line3D line, Vector3 p1, Vector3 p2)
        {
            Assert.AreEqual(p1.X, line.Point1.X, Tolerance);
            Assert.AreEqual(p1.Y, line.Point1.Y, Tolerance);
            Assert.AreEqual(p1.Z, line.Point1.Z, Tolerance);
            Assert.AreEqual(p2.X, line.Point2.X, Tolerance);
            Assert.AreEqual(p2.Y, line.Point2.Y, Tolerance);
            Assert.AreEqual(p2.Z, line.Point2.Z, Tolerance);
        }

        #region Core members

        [TestMethod]
        public void Constructor_Floats_SetsPoints()
        {
            var line = new Line3D(1, 2, 3, 4, 5, 6);

            AssertLine(line, new Vector3(1, 2, 3), new Vector3(4, 5, 6));
        }

        [TestMethod]
        public void Constructor_Vectors_SetsPoints()
        {
            var line = new Line3D(new Vector3(1, 2, 3), new Vector3(-1, -2, -3));

            AssertLine(line, new Vector3(1, 2, 3), new Vector3(-1, -2, -3));
        }

        [TestMethod]
        public void Constructor_Ray_EndpointIsPositionPlusDirection()
        {
            var ray = new Ray(new Vector3(1, 2, 3), new Vector3(0, 0, 1));
            var line = new Line3D(ray);

            AssertLine(line, new Vector3(1, 2, 3), new Vector3(1, 2, 4));
        }

        [TestMethod]
        public void Length_ComputesDistance()
        {
            var line = new Line3D(new Vector3(0, 0, 0), new Vector3(3, 4, 0));

            Assert.AreEqual(5f, line.Length, Tolerance);
        }

        [TestMethod]
        public void GetVertices_ReturnsBothPoints()
        {
            var line = new Line3D(1, 2, 3, 4, 5, 6);
            var vertices = line.GetVertices();

            Assert.HasCount(2, vertices);
            Assert.AreEqual(1f, vertices[0].X, Tolerance);
            Assert.AreEqual(4f, vertices[1].X, Tolerance);
        }

        [TestMethod]
        public void GetVertex_ZeroAndOne_ReturnPoints()
        {
            var line = new Line3D(1, 2, 3, 4, 5, 6);

            Assert.AreEqual(1f, line.GetVertex(0).X, Tolerance);
            Assert.AreEqual(4f, line.GetVertex(1).X, Tolerance);
        }

        [TestMethod]
        public void GetVertex_OutOfRange_Throws()
        {
            var line = new Line3D(0, 0, 0, 1, 1, 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => line.GetVertex(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => line.GetVertex(-1));
        }

        [TestMethod]
        public void GetStride_IsTwo()
        {
            Assert.AreEqual(2u, new Line3D(0, 0, 0, 1, 1, 1).GetStride());
        }

        [TestMethod]
        public void ToString_ContainsPointLabels()
        {
            var line = new Line3D(0, 0, 0, 1, 1, 1);
            var text = line.ToString();

            Assert.Contains("P1(", text);
            Assert.Contains("-> P2(", text);
            Assert.EndsWith(";", text);
        }

        #endregion

        #region Transform

        [TestMethod]
        public void Transform_Identity_ReturnsSameLine()
        {
            var line = new Line3D(1, 2, 3, 4, 5, 6);
            var result = Line3D.Transform(line, Matrix4x4.Identity);

            AssertLine(result, line.Point1, line.Point2);
        }

        [TestMethod]
        public void Transform_Translation_MovesPoints()
        {
            var line = new Line3D(0, 0, 0, 1, 1, 1);
            var result = Line3D.Transform(line, Matrix4x4.Translation(new Vector3(1, 2, 3)));

            AssertLine(result, new Vector3(1, 2, 3), new Vector3(2, 3, 4));
        }

        [TestMethod]
        public void TransformList_NullOrEmpty_ReturnsEmpty()
        {
            Assert.IsEmpty(Line3D.Transform(null!, Matrix4x4.Identity));
            Assert.IsEmpty(Line3D.Transform([], Matrix4x4.Identity));
        }

        [TestMethod]
        public void TransformList_Identity_ReturnsSameSequence()
        {
            var lines = new List<Line3D> { new(1, 2, 3, 4, 5, 6), new(7, 8, 9, 10, 11, 12) };
            var result = Line3D.Transform(lines, Matrix4x4.Identity).ToList();

            Assert.HasCount(lines.Count, result);
            AssertLine(result[0], lines[0].Point1, lines[0].Point2);
            AssertLine(result[1], lines[1].Point1, lines[1].Point2);
        }

        [TestMethod]
        public void TransformList_NonIdentity_TransformsAll()
        {
            var lines = new List<Line3D> { new(0, 0, 0, 1, 1, 1), new(2, 2, 2, 3, 3, 3) };
            var result = Line3D.Transform(lines, Matrix4x4.Translation(new Vector3(1, 2, 3))).ToList();

            Assert.HasCount(2, result);
            AssertLine(result[0], new Vector3(1, 2, 3), new Vector3(2, 3, 4));
            AssertLine(result[1], new Vector3(3, 4, 5), new Vector3(4, 5, 6));
        }

        #endregion

        #region Path / triangle / square / rectangle

        [TestMethod]
        public void CreateLineList_ConsecutivePairs()
        {
            var lines = Line3D.CreateLineList([
                new Vector3(0, 0, 0),
                new Vector3(1, 0, 0),
                new Vector3(1, 1, 0),
            ]).ToList();

            Assert.HasCount(2, lines);
            AssertLine(lines[0], new Vector3(0, 0, 0), new Vector3(1, 0, 0));
            AssertLine(lines[1], new Vector3(1, 0, 0), new Vector3(1, 1, 0));
        }

        [TestMethod]
        public void CreateLineList_SinglePoint_ReturnsEmpty()
        {
            Assert.IsEmpty(Line3D.CreateLineList([new Vector3(1, 2, 3)]));
        }

        [TestMethod]
        public void CreateLineList_EmptyPath_ReturnsEmpty()
        {
            Assert.IsEmpty(Line3D.CreateLineList([]));
        }

        [TestMethod]
        public void CreateTriangle_ThreeEdges()
        {
            var v0 = new Vector3(0, 0, 0);
            var v1 = new Vector3(1, 0, 0);
            var v2 = new Vector3(0, 1, 0);
            var lines = Line3D.CreateTriangle(v0, v1, v2).ToList();

            Assert.HasCount(3, lines);
            AssertLine(lines[0], v0, v1);
            AssertLine(lines[1], v1, v2);
            AssertLine(lines[2], v2, v0);
        }

        [TestMethod]
        public void CreateTriangle_FromTriangleStruct()
        {
            var triangle = new Triangle(
                new Vector3(0, 0, 0),
                new Vector3(1, 0, 0),
                new Vector3(0, 1, 0));
            var lines = Line3D.CreateTriangle(triangle).ToList();

            Assert.HasCount(3, lines);
            AssertLine(lines[0], triangle.Point1, triangle.Point2);
        }

        [TestMethod]
        public void CreateTriangleList_EmptyAndMultiple()
        {
            Assert.IsEmpty(Line3D.CreateTriangle([]));

            var t1 = new Triangle(new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0));
            var t2 = new Triangle(new Vector3(2, 0, 0), new Vector3(3, 0, 0), new Vector3(2, 1, 0));
            var lines = Line3D.CreateTriangle([t1, t2]).ToList();

            Assert.HasCount(6, lines);
            AssertLine(lines[0], t1.Point1, t1.Point2);
            AssertLine(lines[3], t2.Point1, t2.Point2);
        }

        [TestMethod]
        public void CreateSquare_FourEdges()
        {
            var corners = new List<Vector3>
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(1, 1, 0),
                new(0, 1, 0),
            };
            var lines = Line3D.CreateSquare(corners).ToList();

            Assert.HasCount(4, lines);
            AssertLine(lines[0], corners[0], corners[1]);
            AssertLine(lines[1], corners[1], corners[2]);
            AssertLine(lines[2], corners[2], corners[3]);
            AssertLine(lines[3], corners[3], corners[0]);
        }

        [TestMethod]
        public void CreateRectangle_FourExactEdges()
        {
            var v0 = new Vector3(0, 0, 0);
            var v1 = new Vector3(2, 0, 0);
            var v2 = new Vector3(2, 1, 0);
            var v3 = new Vector3(0, 1, 0);
            var lines = Line3D.CreateRectangle(v0, v1, v2, v3).ToList();

            Assert.HasCount(4, lines);
            AssertLine(lines[0], v0, v1);
            AssertLine(lines[1], v1, v2);
            AssertLine(lines[2], v2, v3);
            AssertLine(lines[3], v3, v0);
        }

        #endregion

        #region Geometry wrappers

        [TestMethod]
        public void CreatePyramid_NonEmptyWireframeWithinBounds()
        {
            var center = new Vector3(1, 2, 3);
            var lines = Line3D.CreatePyramid(center, 2, 4, 2).ToList();

            Assert.IsNotEmpty(lines);
            foreach (var line in lines)
            {
                AssertInBounds(line, center, 4);
            }
        }

        [TestMethod]
        public void CreateBox_TwelveEdges()
        {
            var lines = Line3D.CreateBox(new Vector3(1, 2, 3), 2, 2, 2).ToList();

            Assert.HasCount(12, lines);
            foreach (var line in lines)
            {
                AssertInBounds(line, new Vector3(1, 2, 3), 2);
            }
        }

        [TestMethod]
        public void CreateBox_FromBoundingBox_TwelveEdges()
        {
            var bbox = new BoundingBox(new Vector3(0, 0, 0), new Vector3(2, 2, 2));
            var lines = Line3D.CreateBox(bbox).ToList();

            Assert.HasCount(12, lines);
            foreach (var line in lines)
            {
                AssertInBounds(line, new Vector3(1, 1, 1), 2);
            }
        }

        [TestMethod]
        public void CreateBox_FromOrientedBoundingBox_Transformed()
        {
            var obb = new OrientedBoundingBox(new Vector3(1, 1, 1), new Vector3(3, 3, 3));
            var lines = Line3D.CreateBox(obb).ToList();

            Assert.HasCount(12, lines);
            foreach (var line in lines)
            {
                AssertInBounds(line, new Vector3(2, 2, 2), 2);
            }
        }

        [TestMethod]
        public void CreateBoxes_BoundingBoxList_MergesEdges()
        {
            var boxes = new List<BoundingBox>
            {
                new(new Vector3(0, 0, 0), new Vector3(2, 2, 2)),
                new(new Vector3(4, 0, 0), new Vector3(6, 2, 2)),
            };
            var lines = Line3D.CreateBoxes(boxes).ToList();

            Assert.HasCount(24, lines);
        }

        [TestMethod]
        public void CreateBoxes_ObbList_MergesEdges()
        {
            var obbs = new List<OrientedBoundingBox>
            {
                new(new Vector3(0, 0, 0), new Vector3(2, 2, 2)),
            };
            var lines = Line3D.CreateBoxes(obbs).ToList();

            Assert.HasCount(12, lines);
        }

        [TestMethod]
        public void CreateSphere_FromBoundingSphere_EndpointsOnSphere()
        {
            var center = new Vector3(1, 2, 3);
            var sphere = new BoundingSphere(center, 2);
            var lines = Line3D.CreateSphere(sphere, 4, 4).ToList();

            Assert.IsNotEmpty(lines);
            foreach (var line in lines)
            {
                Assert.AreEqual(2f, Vector3.Distance(line.Point1, center), Tolerance);
                Assert.AreEqual(2f, Vector3.Distance(line.Point2, center), Tolerance);
            }
        }

        [TestMethod]
        public void CreateSphere_FromCenterRadius_EndpointsOnSphere()
        {
            var lines = Line3D.CreateSphere(new Vector3(0, 0, 0), 1, 6, 4).ToList();

            Assert.IsNotEmpty(lines);
            foreach (var line in lines)
            {
                Assert.AreEqual(1f, Vector3.Distance(line.Point1, Vector3.Zero), Tolerance);
                Assert.AreEqual(1f, Vector3.Distance(line.Point2, Vector3.Zero), Tolerance);
            }
        }

        [TestMethod]
        public void CreateSpheres_List_EndpointsOnSpheres()
        {
            var spheres = new List<BoundingSphere>
            {
                new(new Vector3(0, 0, 0), 1),
                new(new Vector3(5, 0, 0), 2),
            };
            var lines = Line3D.CreateSpheres(spheres, 4, 4).ToList();

            Assert.IsNotEmpty(lines);
            foreach (var line in lines)
            {
                bool onFirst = Math.Abs(Vector3.Distance(line.Point1, Vector3.Zero) - 1) < 0.1;
                bool onSecond = Math.Abs(Vector3.Distance(line.Point1, new Vector3(5, 0, 0)) - 2) < 0.1;
                Assert.IsTrue(onFirst || onSecond);
            }
        }

        [TestMethod]
        public void CreateFrustum_EndpointsAreFrustumCorners()
        {
            var frustum = new BoundingFrustum(Matrix4x4.Translation(new Vector3(0, 0, -5)));
            var corners = frustum.GetCorners();
            var lines = Line3D.CreateFrustum(frustum).ToList();

            Assert.IsNotEmpty(lines);
            foreach (var line in lines)
            {
                AssertNearCorner(line.Point1, corners);
                AssertNearCorner(line.Point2, corners);
            }
        }

        [TestMethod]
        public void CreateCones_NonEmptyWireframes()
        {
            var cup = Line3D.CreateConeCupAngle(0.5f, 2, 6).ToList();
            var baseCone = Line3D.CreateConeBaseRadius(1, 2, 6).ToList();

            Assert.IsNotEmpty(cup);
            Assert.IsNotEmpty(baseCone);
            Assert.IsTrue(cup.All(l => l.Length > 0));
            Assert.IsTrue(baseCone.All(l => l.Length > 0));
        }

        [TestMethod]
        public void CreatePolygon_ClosedLoopOverInputPoints()
        {
            var points = new List<Vector3>
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(1, 1, 0),
                new(0, 1, 0),
            };
            var lines = Line3D.CreatePolygon(points).ToList();

            Assert.HasCount(4, lines);
            foreach (var line in lines)
            {
                Assert.Contains(line.Point1, points);
                Assert.Contains(line.Point2, points);
            }
        }

        [TestMethod]
        public void CreateCylinder_FromStruct_EndpointsWithinRadiusOfAxis()
        {
            var center = new Vector3(1, 2, 3);
            var cylinder = new BoundingCylinder(center, 1, 4);
            var lines = Line3D.CreateCylinder(cylinder, 6).ToList();

            Assert.IsNotEmpty(lines);
            foreach (var line in lines)
            {
                AssertWithinCylinderAxis(line.Point1, center, 1);
                AssertWithinCylinderAxis(line.Point2, center, 1);
            }
        }

        [TestMethod]
        public void CreateCylinder_FromCenterRadius_EndpointsWithinRadiusOfAxis()
        {
            var lines = Line3D.CreateCylinder(new Vector3(0, 0, 0), 1, 2, 6).ToList();

            Assert.IsNotEmpty(lines);
            foreach (var line in lines)
            {
                AssertWithinCylinderAxis(line.Point1, Vector3.Zero, 1);
                AssertWithinCylinderAxis(line.Point2, Vector3.Zero, 1);
            }
        }

        [TestMethod]
        public void CreateCapsule_NonEmptyWithinBounds()
        {
            var center = new Vector3(0, 0, 0);
            var lines = Line3D.CreateCapsule(center, 1, 2, 6, 4).ToList();
            float maxDistance = 1 + 2 / 2 + Tolerance;

            Assert.IsNotEmpty(lines);
            foreach (var line in lines)
            {
                Assert.IsLessThanOrEqualTo(maxDistance, Vector3.Distance(line.Point1, center));
                Assert.IsLessThanOrEqualTo(maxDistance, Vector3.Distance(line.Point2, center));
            }
        }

        [TestMethod]
        public void Polyhedra_CreateNonEmptyWireframes()
        {
            var center = new Vector3(1, 1, 1);

            Assert.IsNotEmpty(Line3D.CreateTetrahedron(center, 2, 2, 2));
            Assert.IsNotEmpty(Line3D.CreateOctahedron(center, 2, 2, 2));
            Assert.IsNotEmpty(Line3D.CreateIcosahedron(center, 2, 2, 2));
            Assert.IsNotEmpty(Line3D.CreateDodecahedron(center, 2, 2, 2));
        }

        static void AssertInBounds(Line3D line, Vector3 center, float maxExtent)
        {
            foreach (var p in line.GetVertices())
            {
                Assert.IsLessThanOrEqualTo(maxExtent + Tolerance, Math.Abs(p.X - center.X));
                Assert.IsLessThanOrEqualTo(maxExtent + Tolerance, Math.Abs(p.Y - center.Y));
                Assert.IsLessThanOrEqualTo(maxExtent + Tolerance, Math.Abs(p.Z - center.Z));
            }
        }

        static void AssertNearCorner(Vector3 point, Vector3[] corners)
        {
            Assert.Contains(c => Vector3.Distance(point, c) < 0.1, corners);
        }

        static void AssertWithinCylinderAxis(Vector3 point, Vector3 center, float radius)
        {
            float dx = point.X - center.X;
            float dz = point.Z - center.Z;
            Assert.IsLessThanOrEqualTo(radius + Tolerance, MathF.Sqrt(dx * dx + dz * dz));
        }

        #endregion

        #region Circle

        [TestMethod]
        public void CreateCircle_FourSegments_ExactFirstLine()
        {
            var lines = Line3D.CreateCircle(new Vector3(0, 0, 0), 1, 4).ToList();

            Assert.HasCount(4, lines);
            AssertLine(lines[0], new Vector3(0, 0, -1), new Vector3(1, 0, 0));
            foreach (var line in lines)
            {
                Assert.AreEqual(1f, Vector3.Distance(line.Point1, Vector3.Zero), Tolerance);
                Assert.AreEqual(0f, line.Point1.Y, Tolerance);
            }
        }

        [TestMethod]
        public void CreateCircle_List_EmptyAndMultiple()
        {
            Assert.IsEmpty(Line3D.CreateCircle([], 4));

            var circles = new List<(Vector3 center, float r)>
            {
                (new Vector3(0, 0, 0), 1),
                (new Vector3(3, 0, 0), 1),
            };
            var lines = Line3D.CreateCircle(circles, 4).ToList();

            Assert.HasCount(8, lines);
            Assert.AreEqual(1f, Vector3.Distance(lines[0].Point1, Vector3.Zero), Tolerance);
            Assert.AreEqual(1f, Vector3.Distance(lines[4].Point1, new Vector3(3, 0, 0)), Tolerance);
        }

        [TestMethod]
        public void AddCircle_AppendsToExistingBuffer()
        {
            var lines = new List<Line3D> { new(9, 9, 9, 8, 8, 8) };

            Line3D.AddCircle(lines, new Vector3(0, 0, 0), 1, 4);

            Assert.HasCount(5, lines);
            AssertLine(lines[1], new Vector3(0, 0, -1), new Vector3(1, 0, 0));
        }

        #endregion

        #region Axis / cross

        [TestMethod]
        public void CreateAxis_FiveLinesUsingMatrixAxes()
        {
            var transform = Matrix4x4.Translation(new Vector3(1, 2, 3));
            var lines = Line3D.CreateAxis(transform, 10).ToList();
            var p = transform.TranslationVector;

            Assert.HasCount(5, lines);
            AssertLine(lines[0], p, p + transform.Up * 10);
            AssertLine(lines[1], p, p + transform.Forward * 10);
            AssertLine(lines[2], p, p + transform.Left * 10);
            Assert.AreEqual(p.X + transform.Forward.X * 10, lines[3].Point1.X, Tolerance);
            Assert.AreEqual(p.X + transform.Forward.X * 10, lines[4].Point1.X, Tolerance);
        }

        [TestMethod]
        public void CreateAxis_List_EmptyAndSingle()
        {
            Assert.IsEmpty(Line3D.CreateAxis([], 1));

            var lines = Line3D.CreateAxis([Matrix4x4.Identity], 1).ToList();

            Assert.HasCount(5, lines);
        }

        [TestMethod]
        public void CreateCross_FourDiagonals()
        {
            var lines = Line3D.CreateCross(new Vector3(0, 0, 0), 2).ToList();

            Assert.HasCount(4, lines);
            AssertLine(lines[0], new Vector3(1, 1, 1), new Vector3(-1, -1, -1));
            AssertLine(lines[1], new Vector3(1, 1, -1), new Vector3(-1, -1, 1));
        }

        [TestMethod]
        public void CreateCross_List_EmptyAndSingle()
        {
            Assert.IsEmpty(Line3D.CreateCross([], 1));

            var lines = Line3D.CreateCross([new Vector3(0, 0, 0)], 2).ToList();

            Assert.HasCount(4, lines);
            AssertLine(lines[0], new Vector3(1, 1, 1), new Vector3(-1, -1, -1));
        }

        #endregion

        #region Arc

        [TestMethod]
        public void CreateArc_SixLinesWithEndpointsAndPeak()
        {
            var from = new Vector3(0, 0, 0);
            var to = new Vector3(2, 0, 0);
            var lines = Line3D.CreateArc(from, to, 1, 4).ToList();

            Assert.HasCount(6, lines);
            Assert.AreEqual(from.X, lines[0].Point1.X, Tolerance);
            Assert.AreEqual(from.Y, lines[0].Point1.Y, Tolerance);
            Assert.AreEqual(from.Z, lines[0].Point1.Z, Tolerance);
            Assert.AreEqual(to.X, lines[5].Point2.X, Tolerance);
            Assert.AreEqual(to.Y, lines[5].Point2.Y, Tolerance);
            Assert.AreEqual(to.Z, lines[5].Point2.Z, Tolerance);

            // Midpoint of the arc (u = 0.5) peaks at (1, 2, 0)
            Assert.AreEqual(1f, lines[2].Point2.X, Tolerance);
            Assert.AreEqual(2f, lines[2].Point2.Y, Tolerance);
            Assert.AreEqual(0f, lines[2].Point2.Z, Tolerance);

            for (int i = 0; i < lines.Count - 1; i++)
            {
                Assert.AreEqual(lines[i].Point2.X, lines[i + 1].Point1.X, Tolerance);
                Assert.AreEqual(lines[i].Point2.Y, lines[i + 1].Point1.Y, Tolerance);
                Assert.AreEqual(lines[i].Point2.Z, lines[i + 1].Point1.Z, Tolerance);
            }
        }

        [TestMethod]
        public void CreateArc_List_EmptyAndSingle()
        {
            Assert.IsEmpty(Line3D.CreateArc([], 1, 4));

            var lines = Line3D.CreateArc([(new Vector3(0, 0, 0), new Vector3(2, 0, 0))], 1, 4).ToList();

            Assert.HasCount(6, lines);
            Assert.AreEqual(2f, lines[2].Point2.Y, Tolerance);
        }

        #endregion

        #region Arrow

        [TestMethod]
        public void CreateArrow_TwoLinesWithExactEndpoints()
        {
            var lines = Line3D.CreateArrow(new Vector3(0, 0, 0), new Vector3(0, 0, 1), 3).ToList();

            Assert.HasCount(2, lines);
            AssertLine(lines[0], new Vector3(0, 0, 0), new Vector3(1, 0, -3));
            AssertLine(lines[1], new Vector3(0, 0, 0), new Vector3(-1, 0, -3));
        }

        [TestMethod]
        public void CreateArrow_ExplicitUp_ComputesSideVectors()
        {
            var lines = Line3D.CreateArrow(new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0), 3).ToList();

            Assert.HasCount(2, lines);
            AssertLine(lines[0], new Vector3(0, 0, 0), new Vector3(0, -1, -3));
            AssertLine(lines[1], new Vector3(0, 0, 0), new Vector3(0, 1, -3));
        }

        [TestMethod]
        public void CreateArrow_List_UsesTuplePointAsPositionAndDirection()
        {
            Assert.IsEmpty(Line3D.CreateArrow([], 1));

            // Documented quirk: direction is the tuple's point, position is ignored
            var arrows = new List<(Vector3 position, Vector3 point)>
            {
                (new Vector3(9, 9, 9), new Vector3(0, 0, 1)),
            };
            var lines = Line3D.CreateArrow(arrows, 3).ToList();

            Assert.HasCount(2, lines);
            AssertLine(lines[0], new Vector3(0, 0, 1), new Vector3(1, 0, -2));
            AssertLine(lines[1], new Vector3(0, 0, 1), new Vector3(-1, 0, -2));
        }

        #endregion

        #region CreateFromVertices

        [TestMethod]
        public void CreateFromVertices_GeometryDescriptor_PairsByIndices()
        {
            var geometry = new GeometryDescriptor
            {
                Vertices = [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0), new Vector3(3, 0, 0)],
                Indices = [0u, 1u, 2u, 3u],
            };
            var lines = Line3D.CreateFromVertices(geometry).ToList();

            Assert.HasCount(2, lines);
            AssertLine(lines[0], new Vector3(0, 0, 0), new Vector3(1, 0, 0));
            AssertLine(lines[1], new Vector3(2, 0, 0), new Vector3(3, 0, 0));
        }

        [TestMethod]
        public void CreateFromVertices_UintIndices_PairsByIndices()
        {
            var vertices = new List<Vector3>
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(2, 0, 0),
                new(3, 0, 0),
            };
            var lines = Line3D.CreateFromVertices(vertices, new List<uint> { 0, 2, 1, 3 }).ToList();

            Assert.HasCount(2, lines);
            AssertLine(lines[0], vertices[0], vertices[2]);
            AssertLine(lines[1], vertices[1], vertices[3]);
        }

        [TestMethod]
        public void CreateFromVertices_EmptyVertices_ReturnsEmpty()
        {
            Assert.IsEmpty(Line3D.CreateFromVertices([], [0, 1]));
            Assert.IsEmpty(Line3D.CreateFromVertices(null, [0, 1]));
        }

        [TestMethod]
        public void CreateFromVertices_NoIndices_StridePairs()
        {
            var vertices = new List<Vector3>
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(2, 0, 0),
                new(3, 0, 0),
            };
            var lines = Line3D.CreateFromVertices(vertices, new List<int>()).ToList();

            Assert.HasCount(2, lines);
            AssertLine(lines[0], vertices[0], vertices[1]);
            AssertLine(lines[1], vertices[2], vertices[3]);
        }

        [TestMethod]
        public void CreateFromVertices_IntIndices_PairsByIndices()
        {
            var vertices = new List<Vector3>
            {
                new(0, 0, 0),
                new(1, 0, 0),
                new(2, 0, 0),
                new(3, 0, 0),
            };
            var lines = Line3D.CreateFromVertices(vertices, [0, 1, 2, 2]).ToList();

            Assert.HasCount(2, lines);
            AssertLine(lines[0], vertices[0], vertices[1]);
            AssertLine(lines[1], vertices[2], vertices[2]);
        }

        #endregion
    }
}