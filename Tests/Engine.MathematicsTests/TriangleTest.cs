using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.MathematicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class TriangleTest
    {
        public TestContext TestContext { get; set; }

        static readonly float third = 1f / 3f;
        static readonly float delta = 0.0001f;

        static Vector3 p1 = new(1, 0, 1);
        static Vector3 p2 = new(-1, 0, -1);
        static Vector3 p3 = new(-1, 0, 1);
        static Vector3 c = Vector3.Multiply(p1 + p2 + p3, third);
        static Plane p = new(0, 1, 0, 0);
        static Vector3 n = new(0, 1, 0);
        static readonly float a = 2;
        static readonly float r = Vector3.Distance(c, p1);
        static readonly float inc0 = 0;

        static Vector3 p1i45 = new(1, 1, 1);
        static Vector3 p2i45 = new(-1, -1, -1);
        static Vector3 p3i45 = new(-1, -1, 1);
        static readonly float inc45 = MathUtils.PiOver4;

        static Vector3 p1i90 = new(0, 1, 1);
        static Vector3 p2i90 = new(0, -1, -1);
        static Vector3 p3i90 = new(0, -1, 1);
        static readonly float inc90 = MathUtils.PiOver2;

        static Vector3 p1r2 = new(2, 0, 1);
        static Vector3 p2r2 = new(-1, 0, -1);
        static Vector3 p3r2 = new(-1, 0, 1);
        static Vector3 c2 = Vector3.Multiply(p1r2 + p2r2 + p3r2, third);
        static readonly float r2 = Vector3.Distance(c2, p1r2);

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void ConstructorTest()
        {
            Triangle t1 = new();
            Triangle t2 = new(p1, p2, p3);
            Triangle t3 = new(p1.X, p1.Y, p1.Z, p2.X, p2.Y, p2.Z, p3.X, p3.Y, p3.Z);
            Triangle t4 = new([p1, p2, p3]);

            Assert.AreEqual(Vector3.Zero, t1.Point1);
            Assert.AreEqual(Vector3.Zero, t1.Point2);
            Assert.AreEqual(Vector3.Zero, t1.Point3);
            Assert.AreEqual(3u, t1.GetStride());

            Assert.AreEqual(p1, t2.Point1);
            Assert.AreEqual(p2, t2.Point2);
            Assert.AreEqual(p3, t2.Point3);
            Assert.AreEqual(n, t2.Normal);

            Assert.AreEqual(p1, t3.Point1);
            Assert.AreEqual(p2, t3.Point2);
            Assert.AreEqual(p3, t3.Point3);
            Assert.AreEqual(n, t2.Normal);

            Assert.AreEqual(p1, t4.Point1);
            Assert.AreEqual(p2, t4.Point2);
            Assert.AreEqual(p3, t4.Point3);
            Assert.AreEqual(n, t2.Normal);
        }
        [TestMethod()]
        public void ComparerTest()
        {
            Triangle t1 = new();
            Triangle t2 = new(p1, p2, p3);
            Triangle t3 = new(p1.X, p1.Y, p1.Z, p2.X, p2.Y, p2.Z, p3.X, p3.Y, p3.Z);

            Assert.IsTrue(t1 != t2);
            Assert.IsFalse(t1 == t2);
            Assert.IsFalse(t1.Equals(t2));
            Assert.IsFalse(t1.Equals((object)t2));
            Assert.IsFalse(t1.Equals(ref t2));

            Assert.IsTrue(t2 == t3);
            Assert.IsFalse(t2 != t3);
            Assert.IsTrue(t2.Equals(t3));
            Assert.IsTrue(t2.Equals((object)t3));
            Assert.IsTrue(t2.Equals(ref t3));
        }
        [TestMethod()]
        public void ReverseNormalTest()
        {
            Triangle t = new(p1, p2, p3);
            Vector3 n = t.Normal;
            Triangle rt = t.Reverse();
            Vector3 rn = rt.Normal;

            Assert.AreEqual(-n, rn);
        }
        [TestMethod()]
        public void ReverseTest()
        {
            Triangle t = new(p1, p2, p3);
            Vector3 n = t.Normal;
            var t2 = t.Reverse();
            Vector3 rn = t2.Normal;

            Assert.AreEqual(-n, rn);
            Assert.AreEqual(p1, t2.Point1);
            Assert.AreEqual(p2, t2.Point3);
            Assert.AreEqual(p3, t2.Point2);
        }
        [TestMethod()]
        public void PlaneTest()
        {
            Triangle t2 = new(p1, p2, p3);

            Assert.AreEqual(p, t2.GetPlane());
        }
        [TestMethod()]
        public void MinMaxTest()
        {
            Triangle t2 = new(p1, p2, p3);

            Assert.AreEqual(p2, t2.GetMinPoint());
            Assert.AreEqual(p1, t2.GetMaxPoint());
        }
        [TestMethod()]
        public void AreaTest()
        {
            Triangle t2 = new(p1, p2, p3);

            Assert.AreEqual(a, t2.GetArea(), delta);
        }
        [TestMethod()]
        public void CenterTest()
        {
            Triangle t2 = new(p1, p2, p3);

            Assert.AreEqual(c, t2.GetCenter());
        }
        [TestMethod()]
        public void BarycenterTest()
        {
            Triangle t2 = new(p1, p2, p3);

            Assert.AreEqual(new Vector3(1, 0, 0), t2.GetBarycenter(p1));
            Assert.AreEqual(new Vector3(0, 1, 0), t2.GetBarycenter(p2));
            Assert.AreEqual(new Vector3(0, 0, 1), t2.GetBarycenter(p3));
            Assert.AreEqual(new Vector3(0.5f, 0.5f, 0), t2.GetBarycenter(Vector3.Zero));
            Assert.AreEqual(new Vector3(5.5f, -4.5f, 0), t2.GetBarycenter(Vector3.One * 10f));
        }
        [TestMethod()]
        public void RadiusTest()
        {
            Triangle tr1 = new(p1, p2, p3);
            Triangle tr2 = new(p1r2, p2r2, p3r2);

            Assert.AreEqual(r, tr1.GetRadius());
            Assert.AreEqual(r2, tr2.GetRadius());
        }
        [TestMethod()]
        public void InclinationTest()
        {
            Triangle t1 = new(p1, p2, p3);
            Triangle t45 = new(p1i45, p2i45, p3i45);
            Triangle t90 = new(p1i90, p2i90, p3i90);

            Assert.AreEqual(inc0, t1.GetInclination());
            Assert.AreEqual(inc45, t45.GetInclination());
            Assert.AreEqual(inc90, t90.GetInclination());
        }
        [TestMethod()]
        public void GetVertexTest()
        {
            var tri = new Triangle(Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitX);
            var v0 = tri.GetVertex(0);
            var v1 = tri.GetVertex(1);
            var v2 = tri.GetVertex(2);
            Assert.AreEqual(Vector3.UnitX, v0);
            Assert.AreEqual(Vector3.UnitZ, v1);
            Assert.AreEqual(-Vector3.UnitX, v2);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => tri.GetVertex(-1));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => tri.GetVertex(3));
        }
        [TestMethod()]
        public void GetBoundsTest()
        {
            var tri = new Triangle(Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitX);
            var b = tri.GetBounds();
            Assert.AreEqual(ContainmentType.Contains, b.Contains(Vector3.UnitX));
            Assert.AreEqual(ContainmentType.Contains, b.Contains(Vector3.UnitZ));
            Assert.AreEqual(ContainmentType.Contains, b.Contains(-Vector3.UnitX));
        }

        [TestMethod()]
        public void PointsTest()
        {
            Triangle t1 = new(p1, p2, p3);

            Assert.AreEqual(p1, t1[0]);
            Assert.AreEqual(p2, t1[1]);
            Assert.AreEqual(p3, t1[2]);

            var points = t1.GetVertices();

            Assert.AreEqual(p1, points[0]);
            Assert.AreEqual(p2, points[1]);
            Assert.AreEqual(p3, points[2]);
        }
        [TestMethod()]
        public void EdgesTest()
        {
            Triangle t1 = new(p1, p2, p3);

            Assert.AreEqual(p2 - p1, t1.GetEdge1());
            Assert.AreEqual(p3 - p2, t1.GetEdge2());
            Assert.AreEqual(p1 - p3, t1.GetEdge3());
        }

        [TestMethod()]
        public void GetEdgeSegmentsTest()
        {
            Triangle t1 = new(p1, p2, p3);
            var segments = t1.GetEdgeSegments();

            Assert.HasCount(3, segments);
            Assert.AreEqual(new Segment(p2, p1), segments[0]);
            Assert.AreEqual(new Segment(p3, p2), segments[1]);
            Assert.AreEqual(new Segment(p1, p3), segments[2]);
        }

        [TestMethod()]
        public void IntersectsTest()
        {
            Triangle t1 = new(p1, p2, p3);

            // Test ray from above (Y=4) pointing toward the triangle plane (Y=0)
            // Normal is +Y, so direction should have negative Y component to face away from normal side
            var ray1 = new PickingRay(new Vector3(0.5f, 4f, 0.5f), new Vector3(0f, -1f, 0f), PickingHullTypes.None, float.MaxValue);
            Assert.IsTrue(t1.Intersects(ref ray1));

            // Test ray positioned behind triangle pointing away from it - should not intersect  
            var ray2 = new PickingRay(c * 10f, Vector3.Zero);
            Assert.IsFalse(t1.Intersects(ref ray2));
        }

        [TestMethod()]
        public void IntersectsWithDistanceTest()
        {
            Triangle t1 = new(p1, p2, p3);

            // Test ray from negative Y pointing toward the triangle plane (Y=0)
            // The normal is +Y, and FacingOnly requires direction to face away from normal side
            // So we need direction with negative Y component to pass VectorFacingTriangle check
            var ray1 = new PickingRay(new Vector3(0f, -2f, 0f), Vector3.UnitY, PickingHullTypes.None, float.MaxValue);
            bool intersects1 = t1.Intersects(ref ray1, out float distance1);
            Assert.IsTrue(intersects1);
            // Distance should be from (0,-2,0) to the triangle plane Y=0, which is 2.0
            Assert.AreEqual(2f, distance1, 0.01f);

            // Test ray from far away in opposite direction - should not intersect
            var ray2 = new PickingRay(c * 10f, Vector3.Zero);
            bool intersects2 = t1.Intersects(ref ray2);
            Assert.IsFalse(intersects2);
        }

        [TestMethod()]
        public void IntersectsWithPointAndDistanceTest()
        {
            Triangle t1 = new(p1, p2, p3);

            // Test ray from negative Y pointing toward the triangle plane (Y=0)
            var ray1 = new PickingRay(new Vector3(0f, -2f, 0f), Vector3.UnitY, PickingHullTypes.None, float.MaxValue);
            bool intersects1 = t1.Intersects(ref ray1, out Vector3 point1, out float distance1);
            Assert.IsTrue(intersects1);
            // Distance should be from (0,-2,0) to the triangle plane Y=0, which is 2.0
            Assert.AreEqual(2f, distance1, 0.01f);
            // Point should be at intersection on Y axis: (0,0,0) since ray starts at (0,-2,0) and goes +Y direction for distance 2
            Assert.AreEqual(0f, point1.X, delta);
            Assert.AreEqual(0f, point1.Y, delta);
            Assert.AreEqual(0f, point1.Z, delta);

            // Test ray from far away in opposite direction - should not intersect
            var ray2 = new PickingRay(c * 10f, Vector3.Zero);
            bool intersects2 = t1.Intersects(ref ray2);
            Assert.IsFalse(intersects2);
        }

        [TestMethod()]
        public void CalculateBarycenterTest()
        {
            // Test with points that form a proper triangle (not collinear)
            var a = new Vector3(0f, 0f, 0f);    // Origin
            var b = new Vector3(1f, 0f, 0f);     // On X axis
            var cPoint = new Vector3(0f, 1f, 0f); // On Y axis  
            var tri = new Triangle(a, b, cPoint);

            // Test with point at vertex a - should give (1, 0, 0)
            var result = Triangle.CalculateBarycenter(a, b, cPoint, a);
            Assert.AreEqual(1.0f, result.X, delta);
            Assert.AreEqual(0f, result.Y, delta);
            Assert.AreEqual(0f, result.Z, delta);
            Triangle.CalculateBarycenter(ref a, ref b, ref cPoint, ref a, out result);
            Assert.AreEqual(1.0f, result.X, delta);
            Assert.AreEqual(0f, result.Y, delta);
            Assert.AreEqual(0f, result.Z, delta);
            result = Triangle.CalculateBarycenter(tri, a);
            Assert.AreEqual(1.0f, result.X, delta);
            Assert.AreEqual(0f, result.Y, delta);
            Assert.AreEqual(0f, result.Z, delta);
            Triangle.CalculateBarycenter(ref tri, ref a, out result);
            Assert.AreEqual(1.0f, result.X, delta);
            Assert.AreEqual(0f, result.Y, delta);
            Assert.AreEqual(0f, result.Z, delta);

            // Test with point at vertex b - should give (0, 1, 0)  
            result = Triangle.CalculateBarycenter(a, b, cPoint, b);
            Assert.AreEqual(0.0f, result.X, delta);
            Assert.AreEqual(1.0f, result.Y, delta); // v=1 for point at vertex b
            Assert.AreEqual(0.0f, result.Z, delta);
            Triangle.CalculateBarycenter(ref a, ref b, ref cPoint, ref b, out result);
            Assert.AreEqual(0.0f, result.X, delta);
            Assert.AreEqual(1.0f, result.Y, delta); // v=1 for point at vertex b
            Assert.AreEqual(0.0f, result.Z, delta);
            result = Triangle.CalculateBarycenter(tri, b);
            Assert.AreEqual(0.0f, result.X, delta);
            Assert.AreEqual(1.0f, result.Y, delta); // v=1 for point at vertex b
            Assert.AreEqual(0.0f, result.Z, delta);
            Triangle.CalculateBarycenter(ref tri, ref b, out result);
            Assert.AreEqual(0.0f, result.X, delta);
            Assert.AreEqual(1.0f, result.Y, delta); // v=1 for point at vertex b
            Assert.AreEqual(0.0f, result.Z, delta);

            // Test with point at vertex c - should give (0, 0, 1)  
            result = Triangle.CalculateBarycenter(a, b, cPoint, cPoint);
            Assert.AreEqual(0.0f, result.X, delta);
            Assert.AreEqual(0.0f, result.Y, delta);
            Assert.AreEqual(1.0f, result.Z, delta);
            Triangle.CalculateBarycenter(ref a, ref b, ref cPoint, ref cPoint, out result);
            Assert.AreEqual(0.0f, result.X, delta);
            Assert.AreEqual(0.0f, result.Y, delta);
            Assert.AreEqual(1.0f, result.Z, delta);
            result = Triangle.CalculateBarycenter(tri, cPoint);
            Assert.AreEqual(0.0f, result.X, delta);
            Assert.AreEqual(0.0f, result.Y, delta);
            Assert.AreEqual(1.0f, result.Z, delta);
            Triangle.CalculateBarycenter(ref tri, ref cPoint, out result);
            Assert.AreEqual(0.0f, result.X, delta);
            Assert.AreEqual(0.0f, result.Y, delta);
            Assert.AreEqual(1.0f, result.Z, delta);

            // Test with point outside the triangle - should return values that may be negative or zero
            var pOutside = new Vector3(-1f, -1f, 0f);
            result = Triangle.CalculateBarycenter(a, b, cPoint, pOutside);
            Assert.AreEqual(3f, result.X, delta);
            Assert.AreEqual(-1f, result.Y, delta);
            Assert.AreEqual(-1f, result.Z, delta);
            Triangle.CalculateBarycenter(ref a, ref b, ref cPoint, ref pOutside, out result);
            Assert.AreEqual(3f, result.X, delta);
            Assert.AreEqual(-1f, result.Y, delta);
            Assert.AreEqual(-1f, result.Z, delta);
            result = Triangle.CalculateBarycenter(tri, pOutside);
            Assert.AreEqual(3f, result.X, delta);
            Assert.AreEqual(-1f, result.Y, delta);
            Assert.AreEqual(-1f, result.Z, delta);
            Triangle.CalculateBarycenter(ref tri, ref pOutside, out result);
            Assert.AreEqual(3f, result.X, delta);
            Assert.AreEqual(-1f, result.Y, delta);
            Assert.AreEqual(-1f, result.Z, delta);
        }

        [TestMethod()]
        public void ProjectToVectorTest()
        {
            Triangle t1 = new(p1, p2, p3);
            Vector3 vx = new(1, 0, 0);
            Vector3 vy = new(0, 1, 0);
            Vector3 vz = new(0, 0, 1);
            Vector3 vOne = Vector3.One;
            float prOne = 2.3094f;

            var dx = t1.ProjectToVector(ref vx);
            var dy = t1.ProjectToVector(ref vy);
            var dz = t1.ProjectToVector(ref vz);
            var dOne = t1.ProjectToVector(ref vOne);
            AssertProjection(dx, dy, dz, dOne, prOne);

            dx = t1.ProjectToVector(vx);
            dy = t1.ProjectToVector(vy);
            dz = t1.ProjectToVector(vz);
            dOne = t1.ProjectToVector(vOne);
            AssertProjection(dx, dy, dz, dOne, prOne);

            vx = -vx;
            vy = -vy;
            vz = -vz;
            vOne = -vOne;

            dx = t1.ProjectToVector(ref vx);
            dy = t1.ProjectToVector(ref vy);
            dz = t1.ProjectToVector(ref vz);
            dOne = t1.ProjectToVector(ref vOne);
            AssertProjection(dx, dy, dz, dOne, prOne);

            dx = t1.ProjectToVector(vx);
            dy = t1.ProjectToVector(vy);
            dz = t1.ProjectToVector(vz);
            dOne = t1.ProjectToVector(vOne);
            AssertProjection(dx, dy, dz, dOne, prOne);
        }
        private static void AssertProjection(Vector3 dx, Vector3 dy, Vector3 dz, Vector3 dOne, float prOne)
        {
            Assert.AreEqual(new Vector3(2, 0, 0), dx);
            Assert.AreEqual(2, dx.Length());

            Assert.AreEqual(new Vector3(0, 0, 0), dy);
            Assert.AreEqual(0, dy.Length());

            Assert.AreEqual(new Vector3(0, 0, 2), dz);
            Assert.AreEqual(2, dz.Length());

            Assert.AreEqual(1.3333f, dOne.X, delta);
            Assert.AreEqual(1.3333f, dOne.Y, delta);
            Assert.AreEqual(1.3333f, dOne.Z, delta);
            Assert.AreEqual(prOne, dOne.Length(), delta);
        }

        [TestMethod()]
        public void TransformTest()
        {
            var trn = Matrix4x4.Translation(Vector3.Up);
            Triangle[] tris =
            [
                new(new(1.0f, 2.0f, 3.0f), new(4.0f, 5.0f, 6.0f), new(7.0f, 8.0f, 9.0f)),
                new(new(1.2f, 2.2f, 3.2f), new(4.2f, 5.2f, 6.2f), new(7.2f, 8.2f, 9.2f)),
                new(new(1.4f, 2.4f, 3.4f), new(4.4f, 5.4f, 6.4f), new(7.4f, 8.4f, 9.4f)),
            ];

            var res = Triangle.Transform(tris, trn);
            Assert.AreSequenceEqual(tris.Select(t => new Triangle(t.Point1 + Vector3.Up, t.Point2 + Vector3.Up, t.Point3 + Vector3.Up)), res);

            res = new Triangle[3];
            Triangle.Transform(tris, trn, res);
            Assert.AreSequenceEqual(tris.Select(t => new Triangle(t.Point1 + Vector3.Up, t.Point2 + Vector3.Up, t.Point3 + Vector3.Up)), res);

            res = Triangle.Transform(tris, ref trn);
            Assert.AreSequenceEqual(tris.Select(t => new Triangle(t.Point1 + Vector3.Up, t.Point2 + Vector3.Up, t.Point3 + Vector3.Up)), res);

            res = new Triangle[3];
            Triangle.Transform(tris, ref trn, res);
            Assert.AreSequenceEqual(tris.Select(t => new Triangle(t.Point1 + Vector3.Up, t.Point2 + Vector3.Up, t.Point3 + Vector3.Up)), res);

            Assert.ThrowsExactly<ArgumentNullException>(() => Triangle.Transform(null, ref trn, res));
            Assert.ThrowsExactly<ArgumentNullException>(() => Triangle.Transform(tris, ref trn, null));

            res = new Triangle[2];
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Triangle.Transform(tris, ref trn, res));

            Triangle.Transform(ref tris[0], ref trn, out var resTri);
            Assert.AreEqual(tris[0].Point1 + Vector3.UnitY, resTri.Point1);
            Assert.AreEqual(tris[0].Point2 + Vector3.UnitY, resTri.Point2);
            Assert.AreEqual(tris[0].Point3 + Vector3.UnitY, resTri.Point3);

            resTri = Triangle.Transform(tris[0], trn);
            Assert.AreEqual(tris[0].Point1 + Vector3.UnitY, resTri.Point1);
            Assert.AreEqual(tris[0].Point2 + Vector3.UnitY, resTri.Point2);
            Assert.AreEqual(tris[0].Point3 + Vector3.UnitY, resTri.Point3);
        }

        [TestMethod()]
        public void ReverseNormalTests()
        {
            Vector3[] triPoints = [new(1, 2, 3), new(3, 4, 5), new(7, 8, 9)];
            var revPoints = Triangle.ReverseNormal(triPoints);
            Assert.AreEqual(triPoints[0], revPoints[0]);
            Assert.AreEqual(triPoints[1], revPoints[2]);
            Assert.AreEqual(triPoints[2], revPoints[1]);

            Triangle tri = new(triPoints);
            var rev = Triangle.ReverseNormal([tri]);
            Assert.AreEqual(tri.Point1, rev[0].Point1);
            Assert.AreEqual(tri.Point2, rev[0].Point3);
            Assert.AreEqual(tri.Point3, rev[0].Point2);

            uint[] triIdx = [0, 1, 2];
            var revIdx = Triangle.ReverseNormal(triIdx);
            Assert.AreEqual(triIdx[0], revIdx[0]);
            Assert.AreEqual(triIdx[1], revIdx[2]);
            Assert.AreEqual(triIdx[2], revIdx[1]);
        }
    }
}
