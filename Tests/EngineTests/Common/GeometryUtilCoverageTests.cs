using Engine;
using Engine.Common;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EngineTests.Common
{
    /// <summary>
    /// Coverage-oriented tests for the GeometryUtil geometry generation API
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class GeometryUtilCoverageTests
    {
        public TestContext TestContext { get; set; }

        private const float Tolerance = 1e-3f;

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        private static void AssertVec(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual((double)expected.X, (double)actual.X, (double)Tolerance, "X component mismatch");
            Assert.AreEqual((double)expected.Y, (double)actual.Y, (double)Tolerance, "Y component mismatch");
            Assert.AreEqual((double)expected.Z, (double)actual.Z, (double)Tolerance, "Z component mismatch");
        }

        private static void AssertIndices(uint[] expected, uint[] actual)
        {
            Assert.HasCount(expected.Length, actual, "Index count mismatch");
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], actual[i], $"Index mismatch at position {i}");
            }
        }

        private static BoundingFrustum CreateTestFrustum()
        {
            return new BoundingFrustum(Matrix4x4.PerspectiveFovLH(1.0f, 2.0f, 1.0f, 5.0f));
        }

        #region GenerateIndices

        [TestMethod]
        [DataRow(IndexBufferShapes.SideBottom, 96, 207)]
        [DataRow(IndexBufferShapes.SideRight, 96, 207)]
        [DataRow(IndexBufferShapes.CornerBottomRight, 96, 198)]
        public void GenerateIndices_EdgeShapes_LargerGrid_CoversBoundaryBranches(IndexBufferShapes shape, int triangles, int expectedCount)
        {
            var result = GeometryUtil.GenerateIndices(LevelOfDetail.High, shape, triangles).ToArray();

            Assert.IsNotNull(result);
            Assert.HasCount(expectedCount, result, $"Shape {shape} with {triangles} triangles expected {expectedCount} indices");
            foreach (var index in result)
            {
                Assert.IsLessThan(64u, index, $"Index {index} outside generated range");
            }
        }

        #endregion

        #region Sphere

        [TestMethod]
        public void CreateSphere_TriangleList_CountsAndPolePositions()
        {
            var center = new Vector3(1f, 2f, 3f);
            var result = GeometryUtil.CreateSphere(Topology.TriangleList, center, 5f, 8, 6, true);

            Assert.HasCount(50, result.Vertices, "8 slices and 6 stacks produce 50 vertices");
            Assert.HasCount(252, result.Indices, "Sphere triangle list has 252 indices");
            Assert.HasCount(50, result.Normals);
            Assert.HasCount(50, result.Tangents);
            Assert.HasCount(50, result.Binormals);
            Assert.HasCount(50, result.Uvs);
            AssertVec(center + new Vector3(0f, 5f, 0f), result.Vertices[0]);
            AssertVec(center + new Vector3(0f, -5f, 0f), result.Vertices[49]);
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(2u, result.Indices[1]);
            Assert.AreEqual(1u, result.Indices[2]);
            Assert.IsFalse(result.IsEmpty);
        }

        [TestMethod]
        public void CreateSphere_TriangleList_ClockwiseWindingFlipsFirstTriangle()
        {
            var result = GeometryUtil.CreateSphere(Topology.TriangleList, 5f, 8, 6, false);

            Assert.HasCount(50, result.Vertices);
            Assert.HasCount(252, result.Indices);
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(1u, result.Indices[1]);
            Assert.AreEqual(2u, result.Indices[2]);
        }

        [TestMethod]
        public void CreateSphere_LineList_CountsAndPolePositions()
        {
            var result = GeometryUtil.CreateSphere(Topology.LineList, 5f, 8, 6);

            Assert.HasCount(56, result.Vertices, "Line list sphere has 56 vertices");
            Assert.HasCount(108, result.Indices, "Line list sphere has 108 indices");
            AssertVec(new Vector3(0f, 5f, 0f), result.Vertices[0]);
            AssertVec(new Vector3(0f, -5f, 0f), result.Vertices[55]);
            Assert.IsFalse(result.ContainsNormalData);
        }

        [TestMethod]
        public void CreateSphere_SmallSliceStack_Counts()
        {
            var result = GeometryUtil.CreateSphere(Topology.TriangleList, 2f, 4, 3);

            Assert.HasCount(14, result.Vertices, "4 slices and 3 stacks produce 14 vertices");
            Assert.HasCount(54, result.Indices, "4 slices and 3 stacks produce 54 indices");
        }

        [TestMethod]
        public void CreateSphere_BoundingSphere_OverloadMatchesCenterOverload()
        {
            var sphere = new BoundingSphere(new Vector3(1f, 2f, 3f), 5f);
            var result = GeometryUtil.CreateSphere(Topology.TriangleList, sphere, 8, 6);

            Assert.HasCount(50, result.Vertices);
            Assert.HasCount(252, result.Indices);
            AssertVec(new Vector3(1f, 7f, 3f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateSpheres_MergesAllSpheresIntoOneDescriptor()
        {
            var spheres = new List<BoundingSphere>
            {
                new(Vector3.Zero, 5f),
                new(new Vector3(10f, 0f, 0f), 2f),
            };

            var result = GeometryUtil.CreateSpheres(Topology.TriangleList, spheres, 8, 6);

            Assert.HasCount(100, result.Vertices, "Two 8/6 spheres merge to 100 vertices");
            Assert.HasCount(504, result.Indices, "Two 8/6 spheres merge to 504 indices");
            Assert.IsFalse(result.IsEmpty);
        }

        #endregion

        #region Hemispheric

        [TestMethod]
        public void CreateHemispheric_TriangleList_CountsAndTopVertex()
        {
            var result = GeometryUtil.CreateHemispheric(Topology.TriangleList, 5f, 8, 6);

            Assert.HasCount(64, result.Vertices, "8 slices and 6 stacks produce 64 vertices");
            Assert.HasCount(273, result.Indices, "Hemispheric triangle list has 273 indices");
            Assert.HasCount(64, result.Normals);
            Assert.HasCount(64, result.Uvs);
            AssertVec(new Vector3(0f, 5f, 0f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateHemispheric_LineList_Counts()
        {
            var result = GeometryUtil.CreateHemispheric(Topology.LineList, 5f, 8, 6);

            Assert.HasCount(64, result.Vertices);
            Assert.HasCount(128, result.Indices, "Hemispheric line list has 128 indices");
            AssertVec(new Vector3(0f, 5f, 0f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateHemispheric_Center_OverloadTranslatesVertices()
        {
            var result = GeometryUtil.CreateHemispheric(Topology.TriangleList, new Vector3(1f, 2f, 3f), 5f, 8, 6);

            Assert.HasCount(64, result.Vertices);
            AssertVec(new Vector3(1f, 7f, 3f), result.Vertices[0]);
        }

        #endregion
        #region Box

        [TestMethod]
        public void CreateBox_TriangleList_CountsAndFirstCorner()
        {
            var result = GeometryUtil.CreateBox(Topology.TriangleList, 2f, 3f, 4f);

            Assert.HasCount(24, result.Vertices, "Box uses 24 face-separated vertices");
            Assert.HasCount(36, result.Indices, "Box triangle list has 36 indices");
            Assert.HasCount(24, result.Normals);
            AssertVec(new Vector3(-1f, -1.5f, -2f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateBox_LineList_Counts()
        {
            var result = GeometryUtil.CreateBox(Topology.LineList, 2f, 3f, 4f);

            Assert.HasCount(24, result.Vertices);
            Assert.HasCount(24, result.Indices, "Box line list has 24 indices");
            Assert.IsFalse(result.ContainsNormalData);
        }

        [TestMethod]
        public void CreateBox_Center_OverloadTranslatesBox()
        {
            var result = GeometryUtil.CreateBox(Topology.TriangleList, new Vector3(1f, 2f, 3f), 2f, 3f, 4f);

            Assert.HasCount(24, result.Vertices);
            AssertVec(new Vector3(0f, 0.5f, 1f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateBox_BoundingBox_OverloadUsesBoxDimensions()
        {
            var bbox = new BoundingBox(new Vector3(-1f, -2f, -3f), new Vector3(1f, 2f, 3f));
            var result = GeometryUtil.CreateBox(Topology.TriangleList, bbox);

            Assert.HasCount(24, result.Vertices);
            Assert.HasCount(36, result.Indices);
            AssertVec(new Vector3(-1f, -2f, -3f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateBox_OrientedBoundingBox_TransformsWithObbTranslation()
        {
            var points = new Vector3[]
            {
                new(4f, 4f, 4f), new(6f, 4f, 4f), new(4f, 6f, 4f), new(6f, 6f, 4f),
                new(4f, 4f, 6f), new(6f, 4f, 6f), new(4f, 6f, 6f), new(6f, 6f, 6f),
            };

            var result = GeometryUtil.CreateBox(Topology.TriangleList, new OrientedBoundingBox(points));

            Assert.HasCount(24, result.Vertices);
            Assert.HasCount(36, result.Indices);
            AssertVec(new Vector3(4f, 4f, 4f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateBoxes_BoundingBoxList_MergesBoxes()
        {
            var boxes = new List<BoundingBox>
            {
                new(new Vector3(-1f, -1f, -1f), Vector3.Zero),
                new(Vector3.Zero, new Vector3(1f, 1f, 1f)),
            };

            var result = GeometryUtil.CreateBoxes(Topology.TriangleList, boxes);

            Assert.HasCount(48, result.Vertices);
            Assert.HasCount(72, result.Indices);
        }

        [TestMethod]
        public void CreateBoxes_OrientedBoundingBoxList_MergesBoxes()
        {
            var obbs = new List<OrientedBoundingBox>
            {
                new(new Vector3(-1f, -1f, -1f), Vector3.Zero),
                new(Vector3.Zero, new Vector3(1f, 1f, 1f)),
            };

            var result = GeometryUtil.CreateBoxes(Topology.TriangleList, obbs);

            Assert.HasCount(48, result.Vertices);
            Assert.HasCount(72, result.Indices);
        }

        #endregion

        #region Cone

        [TestMethod]
        public void CreateConeCupAngle_TriangleList_GeneratesApexAndBaseRing()
        {
            var result = GeometryUtil.CreateConeCupAngle(Topology.TriangleList, MathF.PI / 4f, 4f, 8);

            Assert.HasCount(10, result.Vertices, "Cone has apex, base center and 8 base vertices");
            Assert.HasCount(48, result.Indices, "Cone triangle list has 48 indices");
            Assert.HasCount(10, result.Normals);
            AssertVec(Vector3.Zero, result.Vertices[0]);
            AssertVec(new Vector3(0f, -4f, 0f), result.Vertices[1]);
            AssertVec(new Vector3(4f, -4f, 0f), result.Vertices[2]);
        }

        [TestMethod]
        public void CreateConeBaseRadius_LineList_Counts()
        {
            var result = GeometryUtil.CreateConeBaseRadius(Topology.LineList, 3f, 4f, 8);

            Assert.HasCount(10, result.Vertices);
            Assert.HasCount(48, result.Indices, "Cone line list has 48 indices");
            AssertVec(new Vector3(3f, -4f, 0f), result.Vertices[2]);
            Assert.IsFalse(result.ContainsNormalData);
        }

        #endregion

        #region Frustum

        [TestMethod]
        public void CreateFrustum_TriangleList_UsesFrustumCorners()
        {
            var frustum = CreateTestFrustum();
            var result = GeometryUtil.CreateFrustum(Topology.TriangleList, frustum);

            Assert.HasCount(8, result.Vertices);
            Assert.HasCount(36, result.Indices, "Frustum triangle list has 36 indices");
            Assert.HasCount(8, result.Normals);
            Assert.AreSequenceEqual(frustum.GetCorners(), result.Vertices);
        }

        [TestMethod]
        public void CreateFrustum_LineList_Counts()
        {
            var frustum = CreateTestFrustum();
            var result = GeometryUtil.CreateFrustum(Topology.LineList, frustum);

            Assert.HasCount(8, result.Vertices);
            Assert.HasCount(24, result.Indices, "Frustum line list has 24 indices");
        }

        #endregion

        #region Polyhedra

        [TestMethod]
        public void CreateTetrahedron_TriangleList_CountsAndScaledCorners()
        {
            var center = new Vector3(1f, 2f, 3f);
            var result = GeometryUtil.CreateTetrahedron(Topology.TriangleList, center, 2f, 4f, 6f);

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(12, result.Indices);
            Assert.HasCount(4, result.Normals);

            double expectedDistance = MathF.Sqrt(4f + 16f + 36f);
            foreach (var vertex in result.Vertices)
            {
                Assert.AreEqual(expectedDistance, (double)Vector3.Distance(center, vertex), 1e-2, "Tetrahedron corner distance from center");
            }
        }

        [TestMethod]
        public void CreateTetrahedron_LineList_Counts()
        {
            var result = GeometryUtil.CreateTetrahedron(Topology.LineList, Vector3.Zero, 1f, 1f, 1f);

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(12, result.Indices, "Tetrahedron line list has 12 indices");
        }

        [TestMethod]
        public void CreateOctahedron_TriangleList_CountsAndAxisOffsets()
        {
            var result = GeometryUtil.CreateOctahedron(Topology.TriangleList, Vector3.Zero, 1f, 2f, 3f);

            Assert.HasCount(6, result.Vertices);
            Assert.HasCount(24, result.Indices);
            Assert.HasCount(6, result.Normals);

            int onX = 0;
            int onY = 0;
            int onZ = 0;
            foreach (var vertex in result.Vertices)
            {
                if (MathF.Abs(vertex.X) > 0.5f && MathF.Abs(vertex.Y) < Tolerance && MathF.Abs(vertex.Z) < Tolerance) onX++;
                else if (MathF.Abs(vertex.Y) > 1.5f && MathF.Abs(vertex.X) < Tolerance && MathF.Abs(vertex.Z) < Tolerance) onY++;
                else if (MathF.Abs(vertex.Z) > 2.5f) onZ++;
            }

            Assert.AreEqual(2, onX, "Two vertices on the X axis");
            Assert.AreEqual(2, onY, "Two vertices on the Y axis");
            Assert.AreEqual(2, onZ, "Two vertices on the Z axis");
        }

        [TestMethod]
        public void CreateOctahedron_LineList_Counts()
        {
            var result = GeometryUtil.CreateOctahedron(Topology.LineList, Vector3.Zero, 1f, 1f, 1f);

            Assert.HasCount(6, result.Vertices);
            Assert.HasCount(24, result.Indices, "Octahedron line list has 24 indices");
        }

        [TestMethod]
        public void CreateIcosahedron_TriangleList_Counts()
        {
            var result = GeometryUtil.CreateIcosahedron(Topology.TriangleList, new Vector3(1f, 1f, 1f), 2f, 2f, 2f);

            Assert.HasCount(12, result.Vertices, "Icosahedron has 12 vertices");
            Assert.HasCount(60, result.Indices, "Icosahedron triangle list has 60 indices");
            Assert.HasCount(12, result.Normals);
        }

        [TestMethod]
        public void CreateIcosahedron_LineList_Counts()
        {
            var result = GeometryUtil.CreateIcosahedron(Topology.LineList, Vector3.Zero, 1f, 1f, 1f);

            Assert.HasCount(12, result.Vertices);
            Assert.HasCount(64, result.Indices, "Icosahedron line list has 64 indices");
        }

        [TestMethod]
        public void CreateDodecahedron_TriangleList_Counts()
        {
            var result = GeometryUtil.CreateDodecahedron(Topology.TriangleList, Vector3.Zero, 1f, 1f, 1f);

            Assert.HasCount(20, result.Vertices, "Dodecahedron has 20 vertices");
            Assert.HasCount(108, result.Indices, "Dodecahedron triangle list has 108 indices");
            Assert.HasCount(20, result.Normals);
        }

        [TestMethod]
        public void CreateDodecahedron_LineList_Counts()
        {
            var result = GeometryUtil.CreateDodecahedron(Topology.LineList, Vector3.Zero, 1f, 1f, 1f);

            Assert.HasCount(20, result.Vertices);
            Assert.HasCount(64, result.Indices, "Dodecahedron line list has 64 indices");
        }

        [TestMethod]
        public void CreatePyramid_TriangleList_Counts()
        {
            var result = GeometryUtil.CreatePyramid(Topology.TriangleList, Vector3.Zero, 2f, 4f, 2f);

            Assert.HasCount(5, result.Vertices, "Pyramid has 5 vertices");
            Assert.HasCount(18, result.Indices, "Pyramid triangle list has 18 indices");
            Assert.HasCount(5, result.Normals);
        }

        [TestMethod]
        public void CreatePyramid_LineList_Counts()
        {
            var result = GeometryUtil.CreatePyramid(Topology.LineList, Vector3.Zero, 1f, 1f, 1f);

            Assert.HasCount(5, result.Vertices);
            Assert.HasCount(16, result.Indices, "Pyramid line list has 16 indices");
        }

        #endregion

        #region Cylinder

        [TestMethod]
        public void CreateCylinder_TriangleList_CountsAndCenterVertices()
        {
            var result = GeometryUtil.CreateCylinder(Topology.TriangleList, 2f, 4f, 8);

            Assert.HasCount(18, result.Vertices, "Cylinder has 2 ring rows plus 2 center vertices");
            Assert.HasCount(96, result.Indices, "Cylinder triangle list has 96 indices");
            Assert.HasCount(18, result.Normals);
            AssertVec(new Vector3(0f, -2f, 2f), result.Vertices[0]);
            AssertVec(new Vector3(0f, 2f, 2f), result.Vertices[8]);
            AssertVec(new Vector3(0f, -2f, 0f), result.Vertices[16]);
            AssertVec(new Vector3(0f, 2f, 0f), result.Vertices[17]);
        }

        [TestMethod]
        public void CreateCylinder_LineList_CountsAndFirstPair()
        {
            var result = GeometryUtil.CreateCylinder(Topology.LineList, 2f, 4f, 8);

            Assert.HasCount(18, result.Vertices);
            Assert.HasCount(48, result.Indices, "Cylinder line list has 48 indices");
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(1u, result.Indices[1]);
        }

        [TestMethod]
        public void CreateCylinder_TiltedAxis_KeepsBaseAndTopCenters()
        {
            var result = GeometryUtil.CreateCylinder(Topology.TriangleList, Vector3.Zero, new Vector3(0f, 4f, 4f), 2f, 8);

            Assert.HasCount(18, result.Vertices);
            Assert.HasCount(96, result.Indices);
            AssertVec(Vector3.Zero, result.Vertices[16]);
            AssertVec(new Vector3(0f, 4f, 4f), result.Vertices[17]);
        }

        [TestMethod]
        public void CreateCylinder_BoundingCylinder_Overload()
        {
            var cylinder = new BoundingCylinder(new Vector3(0f, 1f, 0f), 2f, 4f);
            var result = GeometryUtil.CreateCylinder(Topology.TriangleList, cylinder, 8);

            Assert.HasCount(18, result.Vertices);
            Assert.HasCount(96, result.Indices);
            AssertVec(new Vector3(0f, -1f, 2f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateCylinder_BaseTop_HorizontalAxis()
        {
            var result = GeometryUtil.CreateCylinder(Topology.TriangleList, Vector3.Zero, new Vector3(2f, 0f, 0f), 1f, 4);

            Assert.HasCount(10, result.Vertices);
            Assert.HasCount(48, result.Indices);
            AssertVec(Vector3.Zero, result.Vertices[8]);
            AssertVec(new Vector3(2f, 0f, 0f), result.Vertices[9]);
        }

        #endregion

        #region Capsule

        [TestMethod]
        public void CreateCapsule_TriangleList_CountsAndCapVertex()
        {
            var result = GeometryUtil.CreateCapsule(Topology.TriangleList, 2f, 8f, 8, 6);

            Assert.HasCount(128, result.Vertices, "Capsule merges two 64-vertex hemispherics");
            Assert.HasCount(594, result.Indices, "Capsule triangle list has 594 indices");
            Assert.HasCount(128, result.Normals);
            AssertVec(new Vector3(0f, 4f, 0f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateCapsule_LineList_Counts()
        {
            var result = GeometryUtil.CreateCapsule(Topology.LineList, 2f, 8f, 8, 6);

            Assert.HasCount(128, result.Vertices);
            Assert.HasCount(256, result.Indices, "Capsule line list has 256 indices");
        }

        [TestMethod]
        public void CreateCapsule_BoundingCapsule_Overload()
        {
            var capsule = new BoundingCapsule(Vector3.Zero, 2f, 8f);
            var result = GeometryUtil.CreateCapsule(Topology.TriangleList, capsule, 8, 6);

            Assert.HasCount(128, result.Vertices);
            Assert.HasCount(594, result.Indices);
        }

        #endregion
        #region Circle

        private static Vector3[] Pentagon() =>
        [
            new(0f, 0f, 0f),
            new(1f, 0f, 0f),
            new(1f, 1f, 0f),
            new(0f, 1f, 0f),
            new(0.5f, 0.5f, 0f),
        ];

        private static void AssertVec2(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual((double)expected.X, (double)actual.X, (double)Tolerance, "U component mismatch");
            Assert.AreEqual((double)expected.Y, (double)actual.Y, (double)Tolerance, "V component mismatch");
        }

        [TestMethod]
        public void CreateCircle_TriangleList_FanCountsAndFirstVertex()
        {
            var result = GeometryUtil.CreateCircle(Topology.TriangleList, 3f, 6);

            Assert.HasCount(6, result.Vertices, "Circle has one vertex per stack");
            Assert.HasCount(12, result.Indices, "Circle fan has stackCount-2 triangles");
            AssertVec(new Vector3(3f, 0f, 0f), result.Vertices[0]);
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(2u, result.Indices[1]);
            Assert.AreEqual(1u, result.Indices[2]);
            Assert.HasCount(6, result.Normals);
        }

        [TestMethod]
        public void CreateCircle_LineList_WrapPairs()
        {
            var result = GeometryUtil.CreateCircle(Topology.LineList, 3f, 6);

            Assert.HasCount(6, result.Vertices);
            Assert.HasCount(12, result.Indices);
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(5u, result.Indices[1]);
            Assert.AreEqual(1u, result.Indices[2]);
            Assert.AreEqual(0u, result.Indices[3]);
            Assert.IsFalse(result.ContainsNormalData);
        }

        [TestMethod]
        public void CreateCircle_UpVectorRight_RotatesIntoYZPlane()
        {
            var result = GeometryUtil.CreateCircle(Topology.TriangleList, 3f, 6, Vector3.Right);

            foreach (var vertex in result.Vertices)
            {
                Assert.AreEqual(0d, (double)vertex.X, (double)Tolerance, "Rotated circle vertices keep X at zero");
            }

            Assert.AreEqual(3d, Math.Abs((double)result.Vertices[0].Y), (double)Tolerance, "First rotated vertex stays at radius distance");
        }

        [TestMethod]
        public void CreateCircle_Center_Overload()
        {
            var result = GeometryUtil.CreateCircle(Topology.TriangleList, new Vector3(1f, 0f, 2f), 3f, 6);

            Assert.HasCount(6, result.Vertices);
            AssertVec(new Vector3(4f, 0f, 2f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateCircle_StackCountBelowThree_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GeometryUtil.CreateCircle(Topology.TriangleList, 3f, 2));
        }

        #endregion

        #region Polygon

        [TestMethod]
        public void CreatePolygon_TriangleList_CcwTrue()
        {
            var result = GeometryUtil.CreatePolygon(Topology.TriangleList, Pentagon(), true);

            Assert.HasCount(5, result.Vertices);
            Assert.HasCount(9, result.Indices, "Pentagon fan has 3 triangles");
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(2u, result.Indices[1]);
            Assert.AreEqual(1u, result.Indices[2]);
            Assert.HasCount(5, result.Normals);
        }

        [TestMethod]
        public void CreatePolygon_TriangleList_CcwFalse()
        {
            var result = GeometryUtil.CreatePolygon(Topology.TriangleList, Pentagon(), false);

            Assert.HasCount(9, result.Indices);
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(1u, result.Indices[1]);
            Assert.AreEqual(2u, result.Indices[2]);
            Assert.AreEqual(0u, result.Indices[3]);
            Assert.AreEqual(2u, result.Indices[4]);
            Assert.AreEqual(3u, result.Indices[5]);
        }

        [TestMethod]
        public void CreatePolygon_LineList_WrapsClosedRing()
        {
            var result = GeometryUtil.CreatePolygon(Topology.LineList, Pentagon());

            Assert.HasCount(5, result.Vertices);
            Assert.HasCount(10, result.Indices, "Closed ring has 5 segments");
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(1u, result.Indices[1]);
            Assert.AreEqual(4u, result.Indices[8]);
            Assert.AreEqual(0u, result.Indices[9]);
        }

        [TestMethod]
        public void CreatePolygon_Center_Overload()
        {
            var result = GeometryUtil.CreatePolygon(Topology.TriangleList, new Vector3(1f, 0f, 0f), Pentagon(), true);

            Assert.HasCount(5, result.Vertices);
            Assert.HasCount(9, result.Indices);
            AssertVec(new Vector3(1f, 0f, 0f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreatePolygon_TwoVertices_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GeometryUtil.CreatePolygon(Topology.TriangleList, [new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f)]));
        }

        #endregion

        #region Index helpers

        [TestMethod]
        public void CreateIndexesForTriangleList_CcwTrue_ReversedFan()
        {
            var indices = GeometryUtil.CreateIndexesForTriangleList(6, true);

            Assert.HasCount(12, indices);
            AssertIndices([0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 5, 4], indices);
        }

        [TestMethod]
        public void CreateIndexesForTriangleList_CcwFalse_NormalFan()
        {
            var indices = GeometryUtil.CreateIndexesForTriangleList(6, false);

            Assert.HasCount(12, indices);
            AssertIndices([0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5], indices);
        }

        [TestMethod]
        public void CreateIndexesForLineList_Wraps()
        {
            var indices = GeometryUtil.CreateIndexesForLineList(4);

            Assert.HasCount(8, indices);
            AssertIndices([0, 1, 1, 2, 2, 3, 3, 0], indices);
        }

        #endregion

        #region Line2D

        [TestMethod]
        public void CreateLine2D_TriangleList_Rectangle()
        {
            var result = GeometryUtil.CreateLine2D(Topology.TriangleList, new Vector2(0f, 0f), new Vector2(4f, 0f), 1f, 2f);

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(6, result.Indices);
            AssertVec(new Vector3(0f, 2f, -1f), result.Vertices[0]);

            foreach (var vertex in result.Vertices)
            {
                Assert.AreEqual(2d, (double)vertex.Y, (double)Tolerance, "Line2D keeps requested height");
            }
        }

        [TestMethod]
        public void CreateLine2D_LineList_Counts()
        {
            var result = GeometryUtil.CreateLine2D(Topology.LineList, new Vector2(0f, 0f), new Vector2(4f, 0f), 1f);

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(8, result.Indices);
            Assert.IsFalse(result.ContainsNormalData);
        }

        [TestMethod]
        public void CreateLine2D_VerticalAxis_OffsetsAlongX()
        {
            var result = GeometryUtil.CreateLine2D(Topology.TriangleList, new Vector2(0f, 0f), new Vector2(0f, 4f), 1f);

            Assert.HasCount(4, result.Vertices);
            AssertVec(new Vector3(1f, 0f, 0f), result.Vertices[0]);
        }

        #endregion

        #region UV map

        [TestMethod]
        public void CreateUVMap_SubRectangle()
        {
            var uv = GeometryUtil.CreateUVMap(2f, 2f, 1f, 1f, 10f, 10f);

            Assert.AreEqual(0.1d, (double)uv.X, (double)Tolerance);
            Assert.AreEqual(0.1d, (double)uv.Y, (double)Tolerance);
            Assert.AreEqual(0.3d, (double)uv.Z, (double)Tolerance);
            Assert.AreEqual(0.3d, (double)uv.W, (double)Tolerance);
        }

        [TestMethod]
        public void CreateUVMap_ZeroTextureSize_FallsBackToFullMap()
        {
            var uv = GeometryUtil.CreateUVMap(2f, 2f, 1f, 1f, 0f, 0f);

            Assert.AreEqual(0d, (double)uv.X, (double)Tolerance);
            Assert.AreEqual(0d, (double)uv.Y, (double)Tolerance);
            Assert.AreEqual(1d, (double)uv.Z, (double)Tolerance);
            Assert.AreEqual(1d, (double)uv.W, (double)Tolerance);
        }

        #endregion

        #region Screen and sprites

        [TestMethod]
        public void CreateScreen_CornersAndUvs()
        {
            var result = GeometryUtil.CreateScreen(800u, 600u);

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(6, result.Indices);
            Assert.HasCount(4, result.Uvs);
            AssertVec(new Vector3(-400f, 300f, 0f), result.Vertices[0]);
            AssertVec(new Vector3(400f, -300f, 0f), result.Vertices[1]);
            AssertVec(new Vector3(-400f, -300f, 0f), result.Vertices[2]);
            AssertVec(new Vector3(400f, 300f, 0f), result.Vertices[3]);
            AssertVec2(new Vector2(0f, 0f), result.Uvs[0]);
            AssertVec2(new Vector2(1f, 1f), result.Uvs[1]);
            AssertVec2(new Vector2(0f, 1f), result.Uvs[2]);
            AssertVec2(new Vector2(1f, 0f), result.Uvs[3]);
        }

        [TestMethod]
        public void CreateUnitSprite_Corners()
        {
            var result = GeometryUtil.CreateUnitSprite();

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(6, result.Indices);
            AssertVec(new Vector3(-0.5f, 0.5f, 0f), result.Vertices[0]);
            AssertVec(new Vector3(0.5f, -0.5f, 0f), result.Vertices[1]);
        }

        [TestMethod]
        public void CreateUnitSprite_UvMapPropagates()
        {
            var result = GeometryUtil.CreateUnitSprite(new Vector4(0.2f, 0.3f, 0.6f, 0.8f));

            Assert.HasCount(4, result.Uvs);
            AssertVec2(new Vector2(0.2f, 0.3f), result.Uvs[0]);
            AssertVec2(new Vector2(0.6f, 0.8f), result.Uvs[1]);
            AssertVec2(new Vector2(0.2f, 0.8f), result.Uvs[2]);
            AssertVec2(new Vector2(0.6f, 0.3f), result.Uvs[3]);
        }

        [TestMethod]
        public void CreateSprite_FormAndUvMap()
        {
            var result = GeometryUtil.CreateSprite(new Vector2(2f, 3f), 4f, 2f, 10f, 10f, new Vector4(0f, 0f, 1f, 1f));

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(6, result.Indices);
            AssertVec(new Vector3(-3f, 8f, 0f), result.Vertices[0]);
            AssertVec(new Vector3(1f, 6f, 0f), result.Vertices[1]);
            AssertVec2(new Vector2(0f, 1f), result.Uvs[2]);
            AssertVec2(new Vector2(1f, 0f), result.Uvs[3]);
        }

        [TestMethod]
        public void CreateSprite_DefaultForm()
        {
            var result = GeometryUtil.CreateSprite(new Vector2(1f, 1f), 2f, 2f);

            Assert.HasCount(4, result.Vertices);
            AssertVec(new Vector3(1f, 1f, 0f), result.Vertices[0]);
            AssertVec(new Vector3(3f, -1f, 0f), result.Vertices[1]);
        }

        #endregion
        #region Planes

        [TestMethod]
        public void CreateXZPlane_CornersNormalsAndUvs()
        {
            var result = GeometryUtil.CreateXZPlane(4f, 2f, 5f);

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(6, result.Indices);
            Assert.HasCount(4, result.Normals);
            Assert.HasCount(4, result.Uvs);
            AssertVec(new Vector3(-2f, 5f, -1f), result.Vertices[0]);
            AssertVec(new Vector3(2f, 5f, 1f), result.Vertices[3]);
            AssertVec(Vector3.Up, result.Normals[0]);
            AssertVec2(new Vector2(1f, 1f), result.Uvs[3]);
            AssertIndices([0, 1, 2, 1, 3, 2], result.Indices);
        }

        [TestMethod]
        public void CreateXZPlane_Center_Overload()
        {
            var result = GeometryUtil.CreateXZPlane(new Vector3(1f, 0f, 2f), 4f, 2f);

            Assert.HasCount(4, result.Vertices);
            AssertVec(new Vector3(-1f, 0f, 1f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreatePlane_UpNormal_SkipsTransform()
        {
            var result = GeometryUtil.CreatePlane(4f, 0f, Vector3.Up);

            Assert.HasCount(4, result.Vertices);
            Assert.HasCount(6, result.Indices);
            AssertVec(new Vector3(-2f, 0f, -2f), result.Vertices[0]);
            AssertVec(Vector3.Up, result.Normals[0]);
        }

        [TestMethod]
        public void CreatePlane_ZNormal_RotatesNormals()
        {
            var result = GeometryUtil.CreatePlane(4f, 0f, new Vector3(0f, 0f, 1f));

            Assert.HasCount(4, result.Vertices);
            Assert.AreEqual(0d, (double)result.Normals[0].Y, (double)Tolerance, "Rotated normal leaves the Y axis");
            Assert.AreEqual(1d, Math.Abs((double)result.Normals[0].Z), (double)Tolerance, "Rotated normal points along Z");
        }

        [TestMethod]
        public void CreatePlane_DownNormal_UsesLeftAxisBranch()
        {
            var result = GeometryUtil.CreatePlane(4f, 0f, Vector3.Down);

            Assert.HasCount(4, result.Vertices);
            AssertVec(new Vector3(0f, -1f, 0f), result.Normals[0]);
        }

        [TestMethod]
        public void CreateCurvePlane_CountsAndCurvedCorners()
        {
            var result = GeometryUtil.CreateCurvePlane(4u, 2, 8f, 10f, 0f);

            Assert.HasCount(25, result.Vertices, "Curve plane has (size+1)^2 vertices");
            Assert.HasCount(96, result.Indices, "Curve plane has size^2 * 6 indices");
            Assert.HasCount(25, result.Uvs);
            AssertVec(new Vector3(-4f, -10f, -4f), result.Vertices[0]);
            AssertVec2(new Vector2(2f, 2f), result.Uvs[24]);
        }

        [TestMethod]
        public void CreateCurvePlane_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GeometryUtil.CreateCurvePlane(0u, 1, 8f, 10f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => GeometryUtil.CreateCurvePlane(4u, 1, 0f, 10f, 0f));
            Assert.Throws<ArgumentException>(() => GeometryUtil.CreateCurvePlane(4u, 1, 8f, 0f, 0f));
            Assert.Throws<ArgumentException>(() => GeometryUtil.CreateCurvePlane(4u, 1, 8f, -1f, 0f));
        }

        #endregion

        #region Grid

        [TestMethod]
        public void CreateXZGrid_CountsFirstIndicesAndUvs()
        {
            var result = GeometryUtil.CreateXZGrid(4f, 2f, 2, 1, 0f, 1f);

            Assert.HasCount(8, result.Vertices, "Grid adds 4 vertices per cell");
            Assert.HasCount(12, result.Indices, "Grid adds 6 indices per cell");
            Assert.HasCount(8, result.Uvs);
            AssertVec(new Vector3(-2f, 0f, -1f), result.Vertices[0]);
            AssertVec2(new Vector2(1f, 1f), result.Uvs[7]);
            AssertIndices([0, 2, 1, 3, 1, 2], [.. result.Indices.Take(6)]);
        }

        [TestMethod]
        public void CreateXZGrid_CenterAndUvScale()
        {
            var result = GeometryUtil.CreateXZGrid(new Vector3(1f, 0f, 2f), 4f, 2f, 2, 1, 2f);

            Assert.HasCount(8, result.Vertices);
            AssertVec(new Vector3(-1f, 0f, 1f), result.Vertices[0]);
            AssertVec2(new Vector2(2f, 2f), result.Uvs[7]);
        }

        #endregion

        #region Normals

        [TestMethod]
        public void ComputeNormal_PerpendicularEdges()
        {
            var descriptor = GeometryUtil.ComputeNormal(Vector3.Zero, new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f));

            AssertVec(new Vector3(0f, -1f, 0f), descriptor.Normal);
            AssertVec(Vector3.Zero, descriptor.Tangent);
            AssertVec(Vector3.Zero, descriptor.Binormal);
        }

        [TestMethod]
        public void ComputeNormals_BuildsTangentFrame()
        {
            var descriptor = GeometryUtil.ComputeNormals(
                Vector3.Zero,
                new Vector3(1f, 0f, 0f),
                new Vector3(0f, 0f, 1f),
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f));

            AssertVec(new Vector3(0f, -1f, 0f), descriptor.Normal);
            AssertVec(new Vector3(1f, 0f, 0f), descriptor.Tangent);
            AssertVec(new Vector3(0f, 0f, 1f), descriptor.Binormal);
        }

        #endregion

        #region Bounding volumes

        [TestMethod]
        public void CreateBoundingBox_TriangleList_MinMax()
        {
            var triangles = new Triangle[]
            {
                new(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f)),
                new(new Vector3(1f, 1f, 1f), new Vector3(0f, 1f, 1f), new Vector3(1f, 0f, 1f)),
            };

            var box = GeometryUtil.CreateBoundingBox(triangles);

            AssertVec(Vector3.Zero, box.Minimum);
            AssertVec(new Vector3(1f, 1f, 1f), box.Maximum);
        }

        [TestMethod]
        public void CreateBoundingBox_Empty_ReturnsZeroBox()
        {
            var box = GeometryUtil.CreateBoundingBox(Array.Empty<Triangle>());

            AssertVec(Vector3.Zero, box.Minimum);
            AssertVec(Vector3.Zero, box.Maximum);
        }

        [TestMethod]
        public void CreateBoundingSphere_ContainsPoints()
        {
            var triangles = new Triangle[]
            {
                new(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f)),
                new(new Vector3(1f, 1f, 1f), new Vector3(0f, 1f, 1f), new Vector3(1f, 0f, 1f)),
            };

            var sphere = GeometryUtil.CreateBoundingSphere(triangles);

            Assert.IsGreaterThan(0f, sphere.Radius, "Bounding sphere has positive radius");
            Assert.IsLessThanOrEqualTo(sphere.Radius + 0.5f, Vector3.Distance(sphere.Center, Vector3.Zero), "Origin contained");
            Assert.IsLessThanOrEqualTo(sphere.Radius + 0.5f, Vector3.Distance(sphere.Center, new Vector3(1f, 1f, 1f)), "Far corner contained");
        }

        [TestMethod]
        public void CreateBoundingSphere_Empty_IsZero()
        {
            var sphere = GeometryUtil.CreateBoundingSphere(Array.Empty<Triangle>());

            Assert.AreEqual(0d, (double)sphere.Radius, (double)Tolerance);
            AssertVec(Vector3.Zero, sphere.Center);
        }

        [TestMethod]
        public void CreateBoundingCylinder_HasPositiveDimensions()
        {
            var triangles = new Triangle[]
            {
                new(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f)),
            };

            var cylinder = GeometryUtil.CreateBoundingCylinder(triangles);

            Assert.IsGreaterThan(0f, cylinder.Radius, "Bounding cylinder has positive radius");
            Assert.IsGreaterThan(0f, cylinder.Height, "Bounding cylinder has positive height");
        }

        [TestMethod]
        public void CreateBoundingCapsule_HasPositiveDimensions()
        {
            var triangles = new Triangle[]
            {
                new(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f)),
            };

            var capsule = GeometryUtil.CreateBoundingCapsule(triangles);

            Assert.IsGreaterThan(0f, capsule.Radius, "Bounding capsule has positive radius");
            Assert.IsGreaterThan(0f, capsule.Height, "Bounding capsule has positive height");
        }

        #endregion

        #region Constraints

        private static VertexData Vertex(Vector3 position) => new() { Position = position };

        [TestMethod]
        public void ConstraintVertices_KeepsTouchingTriangles()
        {
            var constraint = new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One);
            var vertices = new VertexData[]
            {
                Vertex(new Vector3(0f, 0f, 0f)),
                Vertex(new Vector3(0.5f, 0f, 0f)),
                Vertex(new Vector3(0f, 0.5f, 0f)),
                Vertex(new Vector3(5f, 0f, 0f)),
                Vertex(new Vector3(5.5f, 0f, 0f)),
                Vertex(new Vector3(5f, 0.5f, 0f)),
                Vertex(new Vector3(0.2f, 0f, 0f)),
                Vertex(new Vector3(5f, 0f, 0f)),
                Vertex(new Vector3(5.5f, 0f, 0f)),
            };

            GeometryUtil.ConstraintVertices(constraint, vertices, out var result);

            Assert.HasCount(6, result, "Fully disjoint triangle is dropped");
            AssertVec(new Vector3(0f, 0f, 0f), result[0].Position.Value);
            AssertVec(new Vector3(0.2f, 0f, 0f), result[3].Position.Value);
        }

        [TestMethod]
        public async Task ConstraintVerticesAsync_MatchesSync()
        {
            var constraint = new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One);
            var vertices = new VertexData[]
            {
                Vertex(new Vector3(0f, 0f, 0f)),
                Vertex(new Vector3(0.5f, 0f, 0f)),
                Vertex(new Vector3(0f, 0.5f, 0f)),
                Vertex(new Vector3(5f, 0f, 0f)),
                Vertex(new Vector3(5.5f, 0f, 0f)),
                Vertex(new Vector3(5f, 0.5f, 0f)),
            };

            var asyncResult = await GeometryUtil.ConstraintVerticesAsync(constraint, vertices);

            Assert.HasCount(3, asyncResult, "Async constraint keeps the touching triangle");
            AssertVec(new Vector3(0f, 0f, 0f), asyncResult[0].Position.Value);
        }

        [TestMethod]
        public void ConstraintIndices_RemapsKeptTriangles()
        {
            var constraint = new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One);
            var vertices = new VertexData[]
            {
                Vertex(new Vector3(5f, 0f, 0f)),
                Vertex(new Vector3(5.5f, 0f, 0f)),
                Vertex(new Vector3(0f, 0f, 0f)),
                Vertex(new Vector3(0.5f, 0f, 0f)),
                Vertex(new Vector3(0f, 0.5f, 0f)),
                Vertex(new Vector3(10f, 0f, 0f)),
                Vertex(new Vector3(10.5f, 0f, 0f)),
                Vertex(new Vector3(10f, 0.5f, 0f)),
            };
            var indices = new uint[] { 3, 4, 0, 1, 2, 0, 5, 6, 7 };

            GeometryUtil.ConstraintIndices(constraint, vertices, indices, out var resVertices, out var resIndices);

            Assert.HasCount(6, resIndices, "Two touching triangles kept, disjoint one dropped");
            AssertIndices([0, 1, 2, 3, 4, 2], resIndices);
            Assert.HasCount(5, resVertices);
            AssertVec(new Vector3(0.5f, 0f, 0f), resVertices[0].Position.Value);
            AssertVec(new Vector3(5f, 0f, 0f), resVertices[2].Position.Value);
            AssertVec(new Vector3(0f, 0f, 0f), resVertices[4].Position.Value);
        }

        [TestMethod]
        public async Task ConstraintIndicesAsync_MatchesSync()
        {
            var constraint = new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One);
            var vertices = new VertexData[]
            {
                Vertex(new Vector3(5f, 0f, 0f)),
                Vertex(new Vector3(5.5f, 0f, 0f)),
                Vertex(new Vector3(0f, 0f, 0f)),
            };
            var indices = new uint[] { 0, 1, 2 };

            var (asyncVertices, asyncIndices) = await GeometryUtil.ConstraintIndicesAsync(constraint, vertices, indices);

            Assert.HasCount(3, asyncVertices);
            AssertIndices([0, 1, 2], asyncIndices);
        }

        [TestMethod]
        public void ConstraintVertices_KeepsTrianglesWithAPositionlessVertex()
        {
            var constraint = new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One);
            var vertices = new VertexData[]
            {
                new(),
                new(),
                Vertex(new Vector3(0.5f, 0f, 0f)),
            };

            GeometryUtil.ConstraintVertices(constraint, vertices, out var result);

            Assert.HasCount(3, result, "A triangle with a contained vertex must be kept");
            AssertVec(new Vector3(0.5f, 0f, 0f), result[2].Position.Value);
        }

        [TestMethod]
        public void ConstraintVertices_DropsTrianglesWithoutPosition()
        {
            var constraint = new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One);
            var vertices = new VertexData[] { new(), new(), new() };

            GeometryUtil.ConstraintVertices(constraint, vertices, out var result);

            Assert.IsEmpty(result, "A triangle without any contained vertex must be dropped");
        }

        [TestMethod]
        public void ConstraintIndices_ToleratesVerticesWithoutPosition()
        {
            var constraint = new BoundingBox(new Vector3(-1f, -1f, -1f), Vector3.One);
            var vertices = new VertexData[]
            {
                new(),
                Vertex(new Vector3(0.5f, 0f, 0f)),
                new(),
                new(),
                new(),
                new(),
            };
            var indices = new uint[] { 0, 1, 2, 3, 4, 5 };

            GeometryUtil.ConstraintIndices(constraint, vertices, indices, out var resVertices, out var resIndices);

            Assert.HasCount(3, resIndices, "Only the triangle with the contained vertex must be kept");
            AssertIndices([0, 1, 2], resIndices);
            Assert.HasCount(3, resVertices);
            AssertVec(new Vector3(0.5f, 0f, 0f), resVertices[1].Position.Value);
        }

        #endregion

        #region Triangle lists

        [TestMethod]
        public void ComputeTriangleList_BoxGeometry_ProducesBoxTriangles()
        {
            var box = new BoundingBox(new Vector3(-1f, -2f, -3f), new Vector3(1f, 2f, 3f));
            var triangles = GeometryUtil.ComputeTriangleList(box);

            Assert.HasCount(12, triangles, "Box has 12 triangles");
            AssertVec(new Vector3(-1f, -2f, -3f), triangles[0].Point1);
        }

        [TestMethod]
        public void ComputeTriangleList_NullGeometry_ReturnsEmpty()
        {
            var triangles = GeometryUtil.ComputeTriangleList((GeometryDescriptor)null);

            Assert.IsEmpty(triangles);
        }

        [TestMethod]
        public void ComputeTriangleList_Vertices_CountsAndValidation()
        {
            var triangles = GeometryUtil.ComputeTriangleList([
                Vector3.Zero,
                new Vector3(1f, 0f, 0f),
                new Vector3(0f, 1f, 0f),
                new Vector3(1f, 1f, 0f),
                Vector3.One,
                new Vector3(0f, 0f, 1f),
            ]);

            Assert.HasCount(2, triangles);
            AssertVec(Vector3.Zero, triangles[0].Point1);
            AssertVec(new Vector3(1f, 1f, 1f), triangles[1].Point2);

            Assert.IsEmpty(GeometryUtil.ComputeTriangleList([]));
            Assert.Throws<ArgumentNullException>(() => GeometryUtil.ComputeTriangleList((Vector3[])null));
            Assert.Throws<ArgumentException>(() => GeometryUtil.ComputeTriangleList(new Vector3[4]));
        }

        [TestMethod]
        public void ComputeTriangleList_VerticesAndIndices_CountsAndValidation()
        {
            var vertices = new Vector3[]
            {
                new(0f, 0f, 0f),
                new(1f, 0f, 0f),
                new(0f, 1f, 0f),
                new(1f, 1f, 0f),
            };
            var indices = new uint[] { 0, 1, 2, 1, 3, 2 };

            var triangles = GeometryUtil.ComputeTriangleList(vertices, indices);

            Assert.HasCount(2, triangles);
            AssertVec(new Vector3(0f, 0f, 0f), triangles[0].Point1);
            AssertVec(new Vector3(1f, 1f, 0f), triangles[1].Point2);

            Assert.IsEmpty(GeometryUtil.ComputeTriangleList(vertices, []));
            Assert.Throws<ArgumentNullException>(() => GeometryUtil.ComputeTriangleList(null, indices));
            Assert.Throws<ArgumentNullException>(() => GeometryUtil.ComputeTriangleList(vertices, null));
            Assert.Throws<ArgumentException>(() => GeometryUtil.ComputeTriangleList(vertices, [0, 1, 2, 0]));
        }

        [TestMethod]
        public void ComputeTriangleList_VolumeShapes_ProduceExpectedCounts()
        {
            Assert.HasCount(12, GeometryUtil.ComputeTriangleList(new OrientedBoundingBox(new Vector3(-1f, -2f, -3f), new Vector3(1f, 2f, 3f))));
            Assert.HasCount(84, GeometryUtil.ComputeTriangleList(new BoundingSphere(Vector3.Zero, 5f), 8, 6));
            Assert.HasCount(32, GeometryUtil.ComputeTriangleList(new BoundingCylinder(Vector3.Zero, 2f, 4f), 8));
            Assert.HasCount(198, GeometryUtil.ComputeTriangleList(new BoundingCapsule(Vector3.Zero, 2f, 8f), 8, 6));
        }

        [TestMethod]
        public void GetVertices_CylinderAndCapsule()
        {
            var cylinderVertices = GeometryUtil.GetVertices(new BoundingCylinder(Vector3.Zero, 2f, 4f), 8);
            Assert.HasCount(18, cylinderVertices);
            AssertVec(new Vector3(0f, -2f, 2f), cylinderVertices[0]);

            var capsuleVertices = GeometryUtil.GetVertices(new BoundingCapsule(Vector3.Zero, 2f, 8f), 8, 6);
            Assert.HasCount(128, capsuleVertices);
        }

        #endregion

        #region Unsupported topologies

        [TestMethod]
        public void UnsupportedTopologies_ThrowNotImplementedException()
        {
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateSphere(Topology.PointList, 5f, 8, 6));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateHemispheric(Topology.PointList, 5f, 8, 6));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateBox(Topology.PointList, 1f, 1f, 1f));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateCylinder(Topology.PointList, 1f, 2f, 8));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateCapsule(Topology.PointList, 1f, 2f, 8, 6));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateConeBaseRadius(Topology.PointList, 1f, 2f, 8));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateFrustum(Topology.PointList, CreateTestFrustum()));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateTetrahedron(Topology.PointList, Vector3.Zero, 1f, 1f, 1f));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateOctahedron(Topology.PointList, Vector3.Zero, 1f, 1f, 1f));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateIcosahedron(Topology.PointList, Vector3.Zero, 1f, 1f, 1f));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateDodecahedron(Topology.PointList, Vector3.Zero, 1f, 1f, 1f));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreatePyramid(Topology.PointList, Vector3.Zero, 1f, 1f, 1f));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateCircle(Topology.PointList, 3f, 6));
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreatePolygon(Topology.PointList, Pentagon()));
        }

        #endregion
        [TestMethod]
        public void CreateCylinder_BaseTop_LineList_Counts()
        {
            var result = GeometryUtil.CreateCylinder(Topology.LineList, Vector3.Zero, new Vector3(2f, 0f, 0f), 1f, 4);

            Assert.HasCount(10, result.Vertices);
            Assert.HasCount(24, result.Indices, "Cylinder line list has 6 indices per slice");
            Assert.AreEqual(0u, result.Indices[0]);
            Assert.AreEqual(1u, result.Indices[1]);
        }

        [TestMethod]
        public void CreateCylinder_BaseTop_UnsupportedTopology_Throws()
        {
            Assert.Throws<NotImplementedException>(() => GeometryUtil.CreateCylinder(Topology.PointList, Vector3.Zero, new Vector3(0f, 2f, 0f), 1f, 4));
        }

        [TestMethod]
        public void CreateCapsule_OffsetCenter_TranslatesVertices()
        {
            var result = GeometryUtil.CreateCapsule(Topology.TriangleList, new Vector3(1f, 2f, 3f), 2f, 8f, 8, 6);

            Assert.HasCount(128, result.Vertices);
            Assert.HasCount(594, result.Indices);
            AssertVec(new Vector3(1f, 6f, 3f), result.Vertices[0]);
        }

        [TestMethod]
        public void CreateBoundingCylinder_Empty_ReturnsDefault()
        {
            var cylinder = GeometryUtil.CreateBoundingCylinder(Array.Empty<Triangle>());

            Assert.AreEqual(0f, cylinder.Radius);
            Assert.AreEqual(0f, cylinder.Height);
        }

        [TestMethod]
        public void CreateBoundingCapsule_Empty_ReturnsDefault()
        {
            var capsule = GeometryUtil.CreateBoundingCapsule(Array.Empty<Triangle>());

            Assert.AreEqual(0f, capsule.Radius);
            Assert.AreEqual(0f, capsule.Height);
        }

        [TestMethod]
        public void ComputeTriangleList_GeometryDescriptor_Converts()
        {
            var descriptor = new GeometryDescriptor
            {
                Vertices =
                [
                    new(0f, 0f, 0f),
                    new(1f, 0f, 0f),
                    new(0f, 1f, 0f),
                    new(1f, 1f, 0f),
                ],
                Indices = [0, 1, 2, 1, 3, 2],
            };

            var triangles = GeometryUtil.ComputeTriangleList(descriptor);

            Assert.HasCount(2, triangles);
            AssertVec(Vector3.Zero, triangles[0].Point1);
            AssertVec(new Vector3(1f, 1f, 0f), triangles[1].Point2);
        }
        [TestMethod]
        public void CreateCapsule_LineList_OffsetCenter_TranslatesVertices()
        {
            var result = GeometryUtil.CreateCapsule(Topology.LineList, new Vector3(1f, 2f, 3f), 2f, 8f, 8, 6);

            Assert.HasCount(128, result.Vertices);
            Assert.HasCount(256, result.Indices);
            AssertVec(new Vector3(1f, 6f, 3f), result.Vertices[0]);
        }
    }
}
