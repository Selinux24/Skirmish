using Engine.Common;
using Engine.Mathematics;
using Engine.Physics;
using Engine.Physics.Colliders;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.PhysicsTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class ContactDetectorTests
    {
        public struct HalfSpaceAndSphereData
        {
            public Matrix4x4 Transform { get; set; }
            public bool IntersectionExpected { get; set; }
            public HalfSpaceAndSphereContactData Contact { get; set; }
        }
        public struct HalfSpaceAndSphereContactData
        {
            public Vector3 Point { get; set; }
            public float Penetration { get; set; }
        }
        public struct HalfSpaceAndCapsuleData
        {
            public Matrix4x4 CapsuleTransform { get; set; }
            public bool IntersectionExpected { get; set; }
            public HalfSpaceAndCapsuleContactData[] Contacts { get; set; }
        }
        public struct HalfSpaceAndCapsuleContactData
        {
            public Vector3 Point { get; set; }
            public float Penetration { get; set; }
        }
        public struct SphereAndSphereData
        {
            public Matrix4x4 OneTransform { get; set; }
            public Matrix4x4 TwoTransform { get; set; }
            public bool IntersectionExpected { get; set; }
            public SphereAndSphereContactData Contact { get; set; }
        }
        public struct SphereAndSphereContactData
        {
            public Vector3 Point { get; set; }
            public Vector3 Normal { get; set; }
            public float Penetration { get; set; }
        }
        public struct HalfSpaceAndBoxData
        {
            public Matrix4x4 BoxTransform { get; set; }
            public bool IntersectioExpected { get; set; }
            public HalfSpaceAndBoxContactData[] Contacts { get; set; }
            public readonly int ContactCount
            {
                get { return Contacts?.Length ?? 0; }
            }
        }
        public struct HalfSpaceAndBoxContactData
        {
            public BoxVertices Corner { get; set; }
            public float Penetration { get; set; }
        }
        public struct HalfSpaceAndCylinderData
        {
            public string Description { get; set; }
            public Matrix4x4 PlaneTransform { get; set; } = Matrix4x4.Identity;
            public Matrix4x4 CylinderTransform { get; set; } = Matrix4x4.Identity;
            public bool IntersectionExpected { get; set; } = false;
            public HalfSpaceAndCylinderContactData[] Contacts { get; set; }

            public HalfSpaceAndCylinderData()
            {

            }
        }
        public struct HalfSpaceAndCylinderContactData
        {
            public Vector3 Point { get; set; }
            public Vector3 Normal { get; set; }
            public float Penetration { get; set; }
        }
        public class BoxAndTriangleSoupData
        {
            public string CaseName { get; set; }
            public Matrix4x4 BoxTransform { get; set; }
            public bool IntersectioExpected { get; set; }
            public BoxAndTriangleSoupContactData[] Contacts { get; set; }
            public int ContactCount { get; set; }
        }
        public class BoxAndTriangleSoupContactData
        {
            public BoxVertices Corner { get; set; }
            public float Penetration { get; set; }
        }

        public TestContext TestContext { get; set; }

        const float SphereEpsilon = 0.0005f;
        const float Epsilon = MathUtils.ZeroTolerance;
        const float PiOverFourDisplacement = 0.41421354f;
        const float PiOverFourNormal = 0.7071067f;
        private static readonly Vector3 PiOverFourPlaneNormal = Vector3.TransformNormal(Vector3.Up, Matrix4x4.RotationX(MathUtils.PiOver4));

        static TriangleCollider FromTriangleCollider(Triangle tri, Matrix4x4 transform)
        {
            var c = new TriangleCollider(tri);
            var rb = new RigidBody(new() { Mass = float.PositiveInfinity, InitialTransform = transform });
            c.Attach(rb);

            return c;
        }
        static ConvexMeshCollider FromTriangles(Triangle[] tris, Matrix4x4 transform)
        {
            var c = new ConvexMeshCollider(tris);
            var rb = new RigidBody(new() { Mass = float.PositiveInfinity, InitialTransform = transform });
            c.Attach(rb);

            return c;
        }
        static SphereCollider FromRadius(float radius, Matrix4x4 transform)
        {
            var c = new SphereCollider(radius);
            var rb = new RigidBody(new() { Mass = 1, InitialTransform = transform });
            c.Attach(rb);

            return c;
        }
        static CapsuleCollider FromCapsule(float radius, float height, Matrix4x4 transform)
        {
            var c = new CapsuleCollider(radius, height);
            var rb = new RigidBody(new() { Mass = 1, InitialTransform = transform });
            c.Attach(rb);

            return c;
        }
        static CylinderCollider FromRadius(float radius, float height, Matrix4x4 transform)
        {
            var cylinder = new CylinderCollider(radius, height);
            var boxBody = new RigidBody(new() { Mass = 1, InitialTransform = transform });
            cylinder.Attach(boxBody);

            return cylinder;
        }
        static BoxCollider FromAABB(Vector3 extents, Matrix4x4 transform)
        {
            var box = new BoxCollider(extents);
            var boxBody = new RigidBody(new() { Mass = 1f, InitialTransform = transform });
            box.Attach(boxBody);

            return box;
        }
        static ConvexMeshCollider FromBox(Vector3 extents, Matrix4x4 transform)
        {
            var tris = GeometryUtil.ComputeTriangleList(new BoundingBox(-extents, extents));
            var box = new ConvexMeshCollider(tris);
            var boxBody = new RigidBody(new() { Mass = 1f, InitialTransform = transform });
            box.Attach(boxBody);

            return box;
        }
        static HalfSpaceCollider FromPlane(Plane plane, Matrix4x4 transform)
        {
            var p = new HalfSpaceCollider(plane);
            var triBody = new RigidBody(new() { Mass = 2f, InitialTransform = transform });
            p.Attach(triBody);

            return p;
        }
        static HalfSpaceCollider FromPlane(Vector3 normal, float d, Matrix4x4 transform)
        {
            var p = new Plane(normal, d);
            var plane = new HalfSpaceCollider(p);
            var planeBody = new RigidBody(new() { Mass = float.PositiveInfinity, InitialTransform = transform });
            plane.Attach(planeBody);

            return plane;
        }
        static HalfSpaceCollider FromPlane(Vector3 point, Vector3 normal, Matrix4x4 transform)
        {
            var p = new Plane(point, normal);
            var plane = new HalfSpaceCollider(p);
            var planeBody = new RigidBody(new() { Mass = float.PositiveInfinity, InitialTransform = transform });
            plane.Attach(planeBody);

            return plane;
        }
        static ConvexMeshCollider FromTriangle(Triangle tri, Matrix4x4 transform)
        {
            var ctri = new ConvexMeshCollider([tri]);
            var triBody = new RigidBody(new() { Mass = 2f, InitialTransform = transform });
            ctri.Attach(triBody);

            return ctri;
        }
        static ConvexMeshCollider FromRectangle(Rect rect, float d, Matrix4x4 transform)
        {
            var p1 = new Vector3(rect.BottomLeft.X, d, rect.BottomLeft.Y);
            var p2 = new Vector3(rect.BottomRight.X, d, rect.BottomRight.Y);
            var p3 = new Vector3(rect.TopLeft.X, d, rect.TopLeft.Y);
            var p4 = new Vector3(rect.TopRight.X, d, rect.TopRight.Y);

            var tri1 = new Triangle(p1, p2, p3);
            var tri2 = new Triangle(p3, p2, p4);

            var ctri = new ConvexMeshCollider([tri1, tri2]);
            var triBody = new RigidBody(new() { Mass = 2, InitialTransform = transform });
            ctri.Attach(triBody);

            return ctri;
        }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod()]
        public void ContactDetectorSphereTest()
        {
            var data1 = new ContactResolver();
            var data2 = new ContactResolver();
            var data3 = new ContactResolver();

            float ah = 0;
            var trnA = Matrix4x4.Translation(0, 0, 0);

            var t = new Triangle(new Vector3(-10, ah, -10), new Vector3(0, ah, 10), new Vector3(10, ah, -10));
            var t1 = new Triangle(new Vector3(-10, ah, -10), new Vector3(-10, ah, 10), new Vector3(10, ah, -10));
            var t2 = new Triangle(new Vector3(-10, ah, 10), new Vector3(10, ah, 10), new Vector3(10, ah, -10));

            var c1 = FromPlane(new Vector3(0, ah, 0), Vector3.Up, trnA);
            var c2 = FromTriangleCollider(t, trnA);
            var c3 = FromTriangles([t1, t2], trnA);

            float bh = -0.5f;
            Matrix4x4 trnB = Matrix4x4.Translation(0, bh, 0);
            float r = 1f;

            var b = FromRadius(r, trnB);

            float penetration = r - (ah - bh);
            float penetrationHf = penetration + r;

            bool intersection1 = ContactDetector.BetweenObjects(c1, b, data1);
            bool intersection2 = ContactDetector.BetweenObjects(c2, b, data2);
            bool intersection3 = ContactDetector.BetweenObjects(c3, b, data3);

            Assert.IsTrue(intersection1, "Intersection expected.");
            Assert.IsTrue(intersection2, "Intersection expected.");
            Assert.IsTrue(intersection3, "Intersection expected.");

            Assert.AreEqual(1, data1.ContactCount, "One contact expected");
            Assert.AreEqual(1, data2.ContactCount, "One contact expected");
            Assert.AreEqual(1, data3.ContactCount, "One contact expected");

            var contact1 = data1.GetContact(0);
            var contact2 = data2.GetContact(0);
            var contact3 = data3.GetContact(0);

            Assert.AreEqual(penetrationHf, contact1.Penetration, SphereEpsilon); //It's a half space calculation
            Assert.AreEqual(penetrationHf, contact2.Penetration, SphereEpsilon); //It's a half space calculation
            Assert.AreEqual(penetration, contact3.Penetration, SphereEpsilon); //Not's a half space

            Assert.IsTrue(Vector3.NearEqual(Vector3.Up, contact1.Normal, SphereEpsilon), $"Expected normal {Vector3.Up} != {contact1.Normal}"); //Engine reverses the colliders order when half spaces colliders
            Assert.IsTrue(Vector3.NearEqual(Vector3.Down, contact2.Normal, SphereEpsilon), $"Expected normal {Vector3.Down} != {contact2.Normal}");
            Assert.IsTrue(Vector3.NearEqual(Vector3.Down, contact3.Normal, SphereEpsilon), $"Expected normal {Vector3.Down} != {contact3.Normal}");

            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, contact1.PositionFirst, SphereEpsilon), $"Expected position {Vector3.Zero} != {contact1.PositionFirst}");
            Assert.IsTrue(Vector3.NearEqual(new Vector3(0, -r, 0), contact2.PositionFirst, SphereEpsilon), $"Expected position {new Vector3(0, -r, 0)} != {contact2.PositionFirst}");
            Assert.IsTrue(Vector3.NearEqual(Vector3.Zero, contact3.PositionFirst, SphereEpsilon), $"Expected position {Vector3.Zero} != {contact3.PositionFirst}");
        }

        [TestMethod()]
        public void ContactDetectorBoxAndBoxTest()
        {
            var data2 = new ContactResolver();
            var data3 = new ContactResolver();

            var boxTrn1 = Matrix4x4.Translation(new Vector3(0, 0, 0));
            var boxTrn2 = Matrix4x4.Translation(new Vector3(2, 0, 0));

            var box1 = FromAABB(Vector3.One, boxTrn1);
            var box2 = FromAABB(Vector3.One, boxTrn2);
            var box3 = FromBox(Vector3.One, boxTrn2);

            bool intersectionWith2 = ContactDetector.BetweenObjects(box1, box2, data2);
            Assert.IsTrue(intersectionWith2);
            bool intersectionWith3 = ContactDetector.BetweenObjects(box1, box3, data3);
            Assert.IsTrue(intersectionWith3);

            var contactsWith2 = data2.GetContacts().Select(c => (c.PositionFirst, c.Normal, c.Penetration)).ToArray();
            Assert.IsNotEmpty(contactsWith2);

            var contactsWith3 = data3.GetContacts().Select(c => (c.PositionFirst, c.Normal, c.Penetration)).ToArray();
            Assert.IsNotEmpty(contactsWith3);

            var obb = box1.OrientedBoundingBox;

            Collision.ClosestPointInBox(in contactsWith2[0].PositionFirst, in obb, out var pointInBox2);
            Assert.AreEqual(contactsWith2[0].PositionFirst, pointInBox2);

            Collision.ClosestPointInBox(in contactsWith3[0].PositionFirst, in obb, out var pointInBox3);
            Assert.AreEqual(contactsWith3[0].PositionFirst, pointInBox3);
        }

        [TestMethod()]
        public void ContactDetectorBoxAndTriangleTest()
        {
            var dataTri = new ContactResolver();

            var box = FromAABB(Vector3.One, Matrix4x4.Translation(Vector3.Up * 0.99f));

            var p1 = new Vector3(0f, 0f, 100f);
            var p2 = new Vector3(100f, 0f, -100f);
            var p3 = new Vector3(-100f, 0f, -100f);
            var tri = new Triangle(p1, p2, p3);

            var triSoup = FromTriangle(tri, Matrix4x4.Identity);

            bool intersectionTri = ContactDetector.BetweenObjects(box, triSoup, dataTri);
            Assert.IsTrue(intersectionTri);

            var contactsTri = dataTri.GetContacts().Select(c => (c.PositionFirst, c.Normal, c.Penetration)).ToArray();
            Assert.HasCount(1, contactsTri);
        }

        [TestMethod()]
        public void ContactDetectorBoxAndTriangleTest2()
        {
            var dataPln = new ContactResolver();
            var dataTri = new ContactResolver();

            var box = FromAABB(Vector3.One, Matrix4x4.Translation(Vector3.Down));
            var plane = FromPlane(new Plane(Vector3.Up, 0), Matrix4x4.Identity);

            var p1 = new Vector3(0f, -0.1f, 0f);
            var p2 = new Vector3(5f, 5f, 0f);
            var p3 = new Vector3(-5f, 5f, 0f);
            var tri = new Triangle(p1, p2, p3);
            var triSoup = FromTriangle(tri, Matrix4x4.Identity);

            bool intersectionPln = ContactDetector.BetweenObjects(triSoup, plane, dataPln);
            Assert.IsTrue(intersectionPln);

            bool intersectionTri = ContactDetector.BetweenObjects(box, triSoup, dataTri);
            Assert.IsTrue(intersectionTri);

            var contactsPln = dataPln.GetContacts();
            var contactsTri = dataTri.GetContacts();

            for (int i = 0; i < contactsPln.Length; i++)
            {
                var contact = contactsPln[i];

                var expectedContact = Array.Find(contactsTri, c => c.PositionFirst == contact.PositionFirst);
                if (expectedContact == null)
                {
                    continue;
                }

                var expectedPenetration = expectedContact.Penetration;
                var expectedPosition = expectedContact.PositionFirst;
                var expectedNormal = Vector3.Up;

                Assert.IsTrue(MathUtils.NearEqual(expectedPenetration, contact.Penetration), $"Contact {i}. Expected penetration {expectedPenetration} != {contact.Penetration}");
                Assert.IsTrue(Vector3.NearEqual(expectedPosition, contact.PositionFirst, Epsilon), $"Contact {i}. Expected position {expectedPosition} != {contact.PositionFirst}");
                Assert.IsTrue(Vector3.NearEqual(expectedNormal, contact.Normal, Epsilon), $"Contact {i}. Expected normal {expectedNormal} != {contact.Normal}");
            }
        }

        public static IEnumerable<object[]> HalfSpaceAndSphereTestData
        {
            get
            {
                return
                [
                    [
                        new HalfSpaceAndSphereData
                        {
                            Transform = Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectionExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndSphereData
                        {
                            Transform = Matrix4x4.Translation(Vector3.Up),
                            IntersectionExpected = true,
                            Contact = new HalfSpaceAndSphereContactData{ Point = Vector3.Zero, Penetration = 0 },
                        }
                    ],
                    [
                        new HalfSpaceAndSphereData
                        {
                            Transform = Matrix4x4.Identity,
                            IntersectionExpected = true,
                            Contact = new HalfSpaceAndSphereContactData{ Point = Vector3.Zero, Penetration = 1 },
                        }
                    ],
                    [
                        new HalfSpaceAndSphereData
                        {
                            Transform = Matrix4x4.Translation(Vector3.Down),
                            IntersectionExpected = true,
                            Contact = new HalfSpaceAndSphereContactData{ Point = Vector3.Zero, Penetration = 2 },
                        }
                    ],
                    [
                        new HalfSpaceAndSphereData
                        {
                            Transform = Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectionExpected = true,
                            Contact = new HalfSpaceAndSphereContactData{ Point = Vector3.Zero, Penetration = 3 },
                        }
                    ],
                    [
                        new HalfSpaceAndSphereData
                        {
                            Transform = Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectionExpected = true,
                            Contact = new HalfSpaceAndSphereContactData{ Point = Vector3.Zero, Penetration = 6 },
                        }
                    ],
                ];
            }
        }
        [TestMethod()]
        [DynamicData(nameof(HalfSpaceAndSphereTestData))]
        public void ContactDetectorHalfSpaceAndSphereTest(HalfSpaceAndSphereData testData)
        {
            var data = new ContactResolver();

            var plane = FromPlane(Vector3.Up, 0, Matrix4x4.Identity);

            var sphere = FromRadius(1f, testData.Transform);
            bool intersection = ContactDetector.BetweenObjects(sphere, plane, data);

            Assert.AreEqual(testData.IntersectionExpected, intersection, testData.IntersectionExpected ? "Intersection expected" : "No intersection expected");

            if (!intersection)
            {
                Assert.AreEqual(0, data.ContactCount, "Zero contacts expected");

                return;
            }

            Assert.AreEqual(1f, data.ContactCount, $"One contact expected");

            var contact = data.GetContact(0);

            var expectedContact = testData.Contact;
            var expectedPenetration = expectedContact.Penetration;
            var expectedPosition = expectedContact.Point;
            var expectedNormal = plane.Normal;

            Assert.IsTrue(MathUtils.NearEqual(expectedPenetration, contact.Penetration), $"Expected penetration {expectedPenetration} != {contact.Penetration}");
            Assert.IsTrue(Vector3.NearEqual(expectedPosition, contact.PositionFirst, Epsilon), $"Expected position {expectedPosition} != {contact.PositionFirst}");
            Assert.IsTrue(Vector3.NearEqual(expectedNormal, contact.Normal, Epsilon), $"Expected normal {expectedNormal} != {contact.Normal}");
        }

        public static IEnumerable<object[]> HalfSpaceAndBoxTestData
        {
            get
            {
                return
                [
                    //Un-rotated box - Bottom face to plane
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.Identity,
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 3 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 3 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 6 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 6 },
                            ]
                        }
                    ],

                    //X-axis 90º - Front face to plane
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 3 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 3 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 6 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 6 },
                            ]
                        }
                    ],

                    //X-axis 180º - Top face to plane
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightTop , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftTop  , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightTop , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftTop  , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 4 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 4 },
                            ]
                        }
                    ],

                    //X-axis 270º - Back face to plane
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 4 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 4 },
                            ]
                        }
                    ],

                    //Z-axis 90º - Left face to plane
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom, Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom, Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 3 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 3 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 4 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 4 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 6 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 6 },
                            ]
                        }
                    ],

                    //Z-axis -90º - Right face to plane
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 3 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 3 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndBoxData
                        {
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = true,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 6 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 6 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 4 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 4 },
                            ]
                        }
                    ],
                ];
            }
        }
        [TestMethod()]
        [DynamicData(nameof(HalfSpaceAndBoxTestData))]
        public void ContactDetectorHalfSpaceAndBoxTest(HalfSpaceAndBoxData testData)
        {
            var data = new ContactResolver();

            var plane = FromPlane(Vector3.Up, 0, Matrix4x4.Identity);
            var box = FromAABB(Vector3.One, testData.BoxTransform);

            bool intersection = ContactDetector.BetweenObjects(box, plane, data);

            Assert.AreEqual(testData.IntersectioExpected, intersection, testData.IntersectioExpected ? "Intersection expected" : "No intersection expected");
            Assert.AreEqual(testData.ContactCount, data.ContactCount, $"{testData.ContactCount} contacts expected");

            if (!intersection)
            {
                return;
            }

            for (int i = 0; i < testData.ContactCount; i++)
            {
                var contact = data.GetContact(i);

                var expectedContact = testData.Contacts[i];
                var expectedPenetration = expectedContact.Penetration;
                var expectedPosition = box.OrientedBoundingBox.GetVertex(expectedContact.Corner);
                var expectedNormal = plane.Normal;

                Assert.IsTrue(MathUtils.NearEqual(expectedPenetration, contact.Penetration), $"Contact {i}. Expected penetration {expectedPenetration} != {contact.Penetration}");
                Assert.IsTrue(Vector3.NearEqual(expectedPosition, contact.PositionFirst, Epsilon), $"Contact {i}. Expected position {expectedPosition} != {contact.PositionFirst}");
                Assert.IsTrue(Vector3.NearEqual(expectedNormal, contact.Normal, Epsilon), $"Contact {i}. Expected normal {expectedNormal} != {contact.Normal}");
            }
        }

        public static IEnumerable<object[]> HalfSpaceAndCylinderTestData
        {
            get
            {
                return
                [
                    // Axis Aligned Cylinder
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis Aligned Cylinder over the plane with no intersection.",
                            CylinderTransform = Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectionExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis Aligned Cylinder over the plane with perfect base intersection.",
                            CylinderTransform = Matrix4x4.Translation(Vector3.Up),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = Vector3.Zero, Normal = Vector3.Up, Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis Aligned Cylinder over the plane with intersection and penetration of 1.",
                            CylinderTransform = Matrix4x4.Translation(Vector3.Zero),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = Vector3.Down, Normal = Vector3.Up, Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis Aligned Cylinder below the plane with perfect cap intersection and penetration of 2.",
                            CylinderTransform = Matrix4x4.Translation(Vector3.Down),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -2, 0), Normal = Vector3.Up, Penetration = 2 },
                                new (){ Point = new Vector3(0, 0, 0), Normal = Vector3.Up, Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis Aligned Cylinder below the plane with intersection and penetration of 3.",
                            CylinderTransform = Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -3, 0), Normal = Vector3.Up, Penetration = 3 },
                                new (){ Point = new Vector3(0, -1, 0), Normal = Vector3.Up, Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis Aligned Cylinder below the plane with intersection and penetration of 6.",
                            CylinderTransform = Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -6, 0), Normal = Vector3.Up, Penetration = 6 },
                                new (){ Point = new Vector3(0, -4, 0), Normal = Vector3.Up, Penetration = 4 },
                            ]
                        }
                    ],

                    // 90º rotated Cylinder
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "90º rotated Cylinder over the plane with no intersection.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectionExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "90º rotated Cylinder over the plane with perfect side intersection.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 1f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, 0, -1), Normal = Vector3.Up, Penetration = 0f },
                                new (){ Point = new Vector3(0, 0, 1), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "90º rotated Cylinder over the plane with intersection and penetration of 1.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Zero),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -1, -1), Normal = Vector3.Up, Penetration = 1f },
                                new (){ Point = new Vector3(0, -1, 1), Normal = Vector3.Up, Penetration = 1f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "90º rotated Cylinder below the plane with perfect side intersection and penetration of 2.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 1f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -2, -1), Normal = Vector3.Up, Penetration = 2f },
                                new (){ Point = new Vector3(0, 0, -1), Normal = Vector3.Up, Penetration = 0f },
                                new (){ Point = new Vector3(0, -2, 1), Normal = Vector3.Up, Penetration = 2f },
                                new (){ Point = new Vector3(0, 0, 1), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "90º rotated Cylinder below the plane with intersection and penetration of 3.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -3, -1), Normal = Vector3.Up, Penetration = 3f },
                                new (){ Point = new Vector3(0, -1, -1), Normal = Vector3.Up, Penetration = 1f },
                                new (){ Point = new Vector3(0, -3, 1), Normal = Vector3.Up, Penetration = 3f },
                                new (){ Point = new Vector3(0, -1, 1), Normal = Vector3.Up, Penetration = 1f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "90º rotated Cylinder below the plane with intersection and penetration of 6.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -6, -1), Normal = Vector3.Up, Penetration = 6f },
                                new (){ Point = new Vector3(0, -4, -1), Normal = Vector3.Up, Penetration = 4f },
                                new (){ Point = new Vector3(0, -6, 1), Normal = Vector3.Up, Penetration = 6f },
                                new (){ Point = new Vector3(0, -4, 1), Normal = Vector3.Up, Penetration = 4f },
                            ]
                        }
                    ],

                    // -90º rotated Cylinder
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "-90º rotated Cylinder over the plane with no intersection.",
                            CylinderTransform = Matrix4x4.RotationX(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectionExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "-90º rotated Cylinder over the plane with perfect side intersection.",
                            CylinderTransform = Matrix4x4.RotationX(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 1f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, 0, 1), Normal = Vector3.Up, Penetration = 0f },
                                new (){ Point = new Vector3(0, 0, -1), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "-90º rotated Cylinder over the plane with intersection and penetration of 1.",
                            CylinderTransform = Matrix4x4.RotationX(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Zero),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -1, 1), Normal = Vector3.Up, Penetration = 1f },
                                new (){ Point = new Vector3(0, -1, -1), Normal = Vector3.Up, Penetration = 1f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "-90º rotated Cylinder below the plane with perfect side intersection and penetration of 2.",
                            CylinderTransform = Matrix4x4.RotationX(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 1f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -2, 1), Normal = Vector3.Up, Penetration = 2f },
                                new (){ Point = new Vector3(0, 0, 1), Normal = Vector3.Up, Penetration = 0f },
                                new (){ Point = new Vector3(0, -2, -1), Normal = Vector3.Up, Penetration = 2f },
                                new (){ Point = new Vector3(0, 0, -1), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "-90º rotated Cylinder below the plane with intersection and penetration of 3.",
                            CylinderTransform = Matrix4x4.RotationX(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -3, 1), Normal = Vector3.Up, Penetration = 3f },
                                new (){ Point = new Vector3(0, -1, 1), Normal = Vector3.Up, Penetration = 1f },
                                new (){ Point = new Vector3(0, -3, -1), Normal = Vector3.Up, Penetration = 3f },
                                new (){ Point = new Vector3(0, -1, -1), Normal = Vector3.Up, Penetration = 1f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "-90º rotated Cylinder below the plane with intersection and penetration of 6.",
                            CylinderTransform = Matrix4x4.RotationX(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -6, 1), Normal = Vector3.Up, Penetration = 6f },
                                new (){ Point = new Vector3(0, -4, 1), Normal = Vector3.Up, Penetration = 4f },
                                new (){ Point = new Vector3(0, -6, -1), Normal = Vector3.Up, Penetration = 6f },
                                new (){ Point = new Vector3(0, -4, -1), Normal = Vector3.Up, Penetration = 4f },
                            ]
                        }
                    ],
         
                    // 180º rotated Cylinder
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "180º rotated Cylinder over the plane with no intersection.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectionExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "180º rotated Cylinder over the plane with perfect cap intersection.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Up * 1f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, 0, 0), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "180º rotated Cylinder over the plane with intersection and penetration of 1.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Zero),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -1, 0), Normal = Vector3.Up, Penetration = 1f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "180º rotated Cylinder below the plane with perfect base intersection and penetration of 2.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down * 1f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, 0, 0), Normal = Vector3.Up, Penetration = 0f },
                                new (){ Point = new Vector3(0, -2, 0), Normal = Vector3.Up, Penetration = 2f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "180º rotated Cylinder below the plane with intersection and penetration of 3.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -1, 0), Normal = Vector3.Up, Penetration = 1f },
                                new (){ Point = new Vector3(0, -3, 0), Normal = Vector3.Up, Penetration = 3f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "180º rotated Cylinder below the plane with intersection and penetration of 6.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -4, 0), Normal = Vector3.Up, Penetration = 4f },
                                new (){ Point = new Vector3(0, -6, 0), Normal = Vector3.Up, Penetration = 6f },
                            ]
                        }
                    ],

                    // 45º rotated Cylinder
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "45º rotated Cylinder over the plane with no intersection.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectionExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "45º rotated Cylinder over the plane with perfect point intersection.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4) * Matrix4x4.Translation(Vector3.Up * (1 + PiOverFourDisplacement)),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, 0, 0), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = $"45º rotated Cylinder over the plane with intersection and penetration of {1 + PiOverFourDisplacement}.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4) * Matrix4x4.Translation(Vector3.Zero),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -(1 + PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 1 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, 0, -(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 0f },
                                new (){ Point = new Vector3(0, 0, 1 + PiOverFourDisplacement), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = $"45º rotated Cylinder below the plane with perfect side intersection and penetration of {(1 + PiOverFourDisplacement) * 2f}.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4) * Matrix4x4.Translation(Vector3.Down * (1 + PiOverFourDisplacement)),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -(1 + PiOverFourDisplacement) * 2f, 0), Normal = Vector3.Up, Penetration = (1 + PiOverFourDisplacement) * 2f },
                                new (){ Point = new Vector3(0, -(1 + PiOverFourDisplacement), -(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 1 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, -(1 + PiOverFourDisplacement), +(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 1 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, 0, 0), Normal = Vector3.Up, Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = $"45º rotated Cylinder below the plane with intersection and penetration of {3 + PiOverFourDisplacement}.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -(3 + PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 3 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, -2f, -(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 2f },
                                new (){ Point = new Vector3(0, -2f, +(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 2f },
                                new (){ Point = new Vector3(0, -(1 - PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 1 - PiOverFourDisplacement },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = $"45º rotated Cylinder below the plane with intersection and penetration of {6 + PiOverFourDisplacement}.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -(6 + PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 6 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, -5f, -(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 5f },
                                new (){ Point = new Vector3(0, -5f, +(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 5f },
                                new (){ Point = new Vector3(0, -(4 - PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 4 - PiOverFourDisplacement },
                            ]
                        }
                    ],

                    // 135º rotated Cylinder
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "135º rotated Cylinder over the plane with no intersection.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4 + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectionExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "135º rotated Cylinder over the plane with perfect point intersection.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4 + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * (1 + PiOverFourDisplacement)),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, 0, 0), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = $"135º rotated Cylinder over the plane with intersection and penetration of {1 + PiOverFourDisplacement}.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4 + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Zero),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, 0, -(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 0f },
                                new (){ Point = new Vector3(0, -(1 + PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 1 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, 0, 1 + PiOverFourDisplacement), Normal = Vector3.Up, Penetration = 0f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = $"135º rotated Cylinder below the plane with perfect side intersection and penetration of {(1 + PiOverFourDisplacement) * 2f}.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4 + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * (1 + PiOverFourDisplacement)),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -(1 + PiOverFourDisplacement), -(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 1 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, 0, 0), Normal = Vector3.Up, Penetration = 0 },
                                new (){ Point = new Vector3(0, -(1 + PiOverFourDisplacement) * 2f, 0), Normal = Vector3.Up, Penetration = (1 + PiOverFourDisplacement) * 2f },
                                new (){ Point = new Vector3(0, -(1 + PiOverFourDisplacement), +(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 1 + PiOverFourDisplacement },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = $"135º rotated Cylinder below the plane with intersection and penetration of {3 + PiOverFourDisplacement}.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4 + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -2f, -(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 2f },
                                new (){ Point = new Vector3(0, -(1 - PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 1 - PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, -(3 + PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 3 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, -2f, +(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 2f },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = $"135º rotated Cylinder below the plane with intersection and penetration of {6 + PiOverFourDisplacement}.",
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4 + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -5f, -(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 5f },
                                new (){ Point = new Vector3(0, -(4 - PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 4 - PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, -(6 + PiOverFourDisplacement), 0), Normal = Vector3.Up, Penetration = 6 + PiOverFourDisplacement },
                                new (){ Point = new Vector3(0, -5f, +(1 + PiOverFourDisplacement)), Normal = Vector3.Up, Penetration = 5f },
                            ]
                        }
                    ],
             
                    // Axis aligned cylinder's cap to 45º rotated plane - To test when both rigid body has transforms
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis aligned cylinder's cap to 45º rotated plane over the plane with no intersection.",
                            PlaneTransform = Matrix4x4.RotationX(MathUtils.PiOver4) * Matrix4x4.Translation(Vector3.Up * -PiOverFourDisplacement),
                            CylinderTransform = Matrix4x4.RotationX(MathUtils.PiOver4) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectionExpected = false,
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis aligned cylinder's cap to 45º rotated plane over the plane with perfect base intersection.",
                            PlaneTransform = Matrix4x4.RotationX(MathUtils.PiOver4),
                            CylinderTransform = Matrix4x4.Translation(Vector3.Up) * Matrix4x4.RotationX(MathUtils.PiOver4),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, 0, 0), Normal = PiOverFourPlaneNormal, Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis aligned cylinder's cap to 45º rotated plane over the plane with intersection and penetration of 1.",
                            PlaneTransform = Matrix4x4.RotationX(MathUtils.PiOver4),
                            CylinderTransform = Matrix4x4.Translation(Vector3.Zero) * Matrix4x4.RotationX(MathUtils.PiOver4),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -PiOverFourNormal, -PiOverFourNormal), Normal = PiOverFourPlaneNormal, Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis aligned cylinder's cap to 45º rotated plane below the plane with perfect cap intersection and penetration of 2.",
                            PlaneTransform = Matrix4x4.RotationX(MathUtils.PiOver4),
                            CylinderTransform =  Matrix4x4.Translation(Vector3.Down) * Matrix4x4.RotationX(MathUtils.PiOver4),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -PiOverFourNormal * 2, -PiOverFourNormal * 2), Normal = PiOverFourPlaneNormal, Penetration = 2 },
                                new (){ Point = new Vector3(0, 0, 0), Normal = PiOverFourPlaneNormal, Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis aligned cylinder's cap to 45º rotated plane below the plane with intersection and penetration of 3.",
                            PlaneTransform = Matrix4x4.RotationX(MathUtils.PiOver4),
                            CylinderTransform = Matrix4x4.Translation(Vector3.Down * 2) * Matrix4x4.RotationX(MathUtils.PiOver4),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -PiOverFourNormal * 3, -PiOverFourNormal * 3), Normal = PiOverFourPlaneNormal, Penetration = 3 },
                                new (){ Point = new Vector3(0, -PiOverFourNormal, -PiOverFourNormal), Normal = PiOverFourPlaneNormal, Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new HalfSpaceAndCylinderData
                        {
                            Description = "Axis aligned cylinder's cap to 45º rotated plane below the plane with intersection and penetration of 6.",
                            PlaneTransform = Matrix4x4.RotationX(MathUtils.PiOver4),
                            CylinderTransform = Matrix4x4.Translation(Vector3.Down * 5) * Matrix4x4.RotationX(MathUtils.PiOver4),
                            IntersectionExpected = true,
                            Contacts =
                            [
                                new (){ Point = new Vector3(0, -PiOverFourNormal * 6, -PiOverFourNormal * 6), Normal = PiOverFourPlaneNormal, Penetration = 6 },
                                new (){ Point = new Vector3(0, -PiOverFourNormal * 4, -PiOverFourNormal * 4), Normal = PiOverFourPlaneNormal, Penetration = 4 },
                            ]
                        }
                    ],
                ];
            }
        }
        [TestMethod()]
        [DynamicData(nameof(HalfSpaceAndCylinderTestData))]
        public void ContactDetectorHalfSpaceAndCylinderTest(HalfSpaceAndCylinderData testData)
        {
            Console.WriteLine(testData.Description);

            var data = new ContactResolver();

            var plane = FromPlane(Vector3.Zero, Vector3.Up, testData.PlaneTransform);

            var cylinder = FromRadius(1f, 2f, testData.CylinderTransform);
            bool intersection = ContactDetector.BetweenObjects(cylinder, plane, data);

            Assert.AreEqual(testData.IntersectionExpected, intersection, testData.IntersectionExpected ? "Intersection expected" : "No intersection expected");

            if (!intersection)
            {
                Assert.AreEqual(0, data.ContactCount, "Zero contacts expected");

                return;
            }

            int expectedCount = testData.Contacts.Length;

            Assert.AreEqual(expectedCount, data.ContactCount, $"{expectedCount} contacts expected");

            for (int i = 0; i < expectedCount; i++)
            {
                var contact = data.GetContact(i);

                var expectedContact = testData.Contacts[i];
                var expectedPenetration = expectedContact.Penetration;
                var expectedPosition = expectedContact.Point;
                var expectedNormal = expectedContact.Normal;

                Assert.IsTrue(MathUtils.NearEqual(expectedPenetration, contact.Penetration), $"Expected penetration {expectedPenetration} != {contact.Penetration}");
                Assert.IsTrue(Vector3.NearEqual(expectedPosition, contact.PositionFirst, Epsilon), $"Expected position {expectedPosition} != {contact.PositionFirst}");
                Assert.IsTrue(Vector3.NearEqual(expectedNormal, contact.Normal, Epsilon), $"Expected normal {expectedNormal} != {contact.Normal}");
            }
        }

        public static IEnumerable<object[]> BoxAndTriangleSoupTestData
        {
            get
            {
                return
                [
                    //Un-rotated box - Bottom face to plane
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Un-rotated box - Bottom face to plane. Over the plane",
                            BoxTransform = Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Un-rotated box - Bottom face to plane. Bottom face perfect contact",
                            BoxTransform = Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Un-rotated box - Bottom face to plane. Bottom face 0.1 penetration",
                            BoxTransform = Matrix4x4.Translation(Vector3.Up * 0.9f),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0.1f },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Un-rotated box - Bottom face to plane. Plane cuts in the middle",
                            BoxTransform = Matrix4x4.Identity,
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Un-rotated box - Bottom face to plane. Top face perfect contact. Bottom face below the plane",
                            BoxTransform = Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Un-rotated box - Bottom face to plane. Below the plane",
                            BoxTransform = Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = false
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Un-rotated box - Bottom face to plane. Far below the plane",
                            BoxTransform = Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = false
                        }
                    ],

                    //X-axis 90º - Front face to plane
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 90º - Front face to plane. Over the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 90º - Front face to plane. Front face perfect contact",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 90º - Front face to plane. Front face 0.1 penetration",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 90º - Front face to plane. Plane cuts in the middle",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 90º - Front face to plane. Back face perfect contact. Front face below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 90º - Front face to plane. Below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = false
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 90º - Front face to plane. Far below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = false
                        }
                    ],

                    //X-axis 180º - Top face to plane
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 180º - Top face to plane. Over the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 180º - Top face to plane. Top face perfect contact",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightTop , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftTop  , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 90º - Top face to plane. Top face 0.1 penetration",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Up * 0.9f),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop, Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackRightTop , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackLeftTop  , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.FrontLeftTop , Penetration = 0.1f },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 180º - Top face to plane. Plane cuts in the middle",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightTop , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftTop  , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 180º - Top face to plane. Bottom face perfect contact. Top face below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 180º - Top face to plane. Below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = false
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 180º - Top face to plane. Far below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = false
                        }
                    ],

                    //X-axis 270º - Back face to plane
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 270º - Back face to plane. Over the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 270º - Back face to plane. Back face perfect contact",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 270º - Back face to plane. Back face 0.1 penetration",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 0.9f),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackRightTop   , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackRightBottom, Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 0.1f },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 270º - Back face to plane. Plane cuts in the middle",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 270º - Back face to plane. Front face perfect contact. Back face below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 270º - Back face to plane. Below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = false
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "X-axis 270º - Back face to plane. Far below the plane",
                            BoxTransform = Matrix4x4.RotationX(MathUtils.Pi + MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = false
                        }
                    ],

                    //Z-axis 90º - Left face to plane
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis 90º - Left face to plane. Over the plane",
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis 90º - Left face to plane. Left face perfect contact",
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontLeftBottom, Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis 90º - Left face to plane. Left face 0.1 penetration",
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 0.9f),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.FrontLeftTop   , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.FrontLeftBottom, Penetration = 0.1f },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis 90º - Left face to plane. Plane cuts in the middle",
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackLeftTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackLeftBottom , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontLeftBottom, Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis 90º - Left face to plane. Right face perfect contact. Left face below the plane",
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.BackLeftTop     , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackLeftBottom  , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontLeftBottom , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis 90º - Left face to plane. Below the plane",
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = false
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis 90º - Left face to plane. Far below the plane",
                            BoxTransform = Matrix4x4.RotationZ(MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = false
                        }
                    ],

                    //Z-axis -90º - Right face to plane
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis -90º - Right face to plane. Over the plane",
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 5f),
                            IntersectioExpected = false,
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis -90º - Right face to plane. Right face perfect contact",
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 0 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis -90º - Right face to plane. Right face 0.1 penetration",
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Up * 0.9f),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 0.1f },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 0.1f },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 0.1f },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis -90º - Right face to plane. Plane cuts in the middle",
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 1 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 1 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 1 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis -90º - Right face to plane. Left face perfect contact. Right face below the plane",
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down),
                            IntersectioExpected = true,
                            ContactCount = 1,
                            Contacts =
                            [
                                new (){ Corner = BoxVertices.FrontRightTop   , Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightTop    , Penetration = 2 },
                                new (){ Corner = BoxVertices.FrontRightBottom, Penetration = 2 },
                                new (){ Corner = BoxVertices.BackRightBottom , Penetration = 2 },
                            ]
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis -90º - Right face to plane. Below the plane",
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 2f),
                            IntersectioExpected = false
                        }
                    ],
                    [
                        new BoxAndTriangleSoupData
                        {
                            CaseName = "Z-axis -90º - Right face to plane. Far below the plane",
                            BoxTransform = Matrix4x4.RotationZ(-MathUtils.PiOver2) * Matrix4x4.Translation(Vector3.Down * 5f),
                            IntersectioExpected = false
                        }
                    ],
                ];
            }
        }
        [TestMethod()]
        [DynamicData(nameof(BoxAndTriangleSoupTestData))]
        public void ContactDetectorBoxAndTriangleSoupTest(BoxAndTriangleSoupData testData)
        {
            Console.WriteLine(testData.CaseName);

            var data = new ContactResolver();

            var soup = FromRectangle(new Rect(-100f, -100f, 200f, 200f), 0, Matrix4x4.Identity);

            var box = FromAABB(Vector3.One, testData.BoxTransform);

            bool intersection = ContactDetector.BetweenObjects(box, soup, data);

            Assert.AreEqual(testData.IntersectioExpected, intersection, testData.IntersectioExpected ? "Intersection expected" : "No intersection expected");
            Assert.AreEqual(testData.ContactCount, data.ContactCount, $"{testData.ContactCount} contacts expected");

            if (!intersection)
            {
                return;
            }

            var contacts = data.GetContacts();
            for (int i = 0; i < contacts.Length; i++)
            {
                var contact = contacts[i];

                var expectedContact = Array.Find(testData.Contacts, c => box.OrientedBoundingBox.GetVertex(c.Corner) == contact.PositionFirst);
                if (expectedContact == null)
                {
                    continue;
                }

                var expectedPenetration = expectedContact.Penetration;
                var expectedPosition = box.OrientedBoundingBox.GetVertex(expectedContact.Corner);
                var expectedNormal = Vector3.Up;

                Assert.IsTrue(MathUtils.NearEqual(expectedPenetration, contact.Penetration), $"Contact {i}. Expected penetration {expectedPenetration} != {contact.Penetration}");
                Assert.IsTrue(Vector3.NearEqual(expectedPosition, contact.PositionFirst, Epsilon), $"Contact {i}. Expected position {expectedPosition} != {contact.PositionFirst}");
                Assert.IsTrue(Vector3.NearEqual(expectedNormal, contact.Normal, Epsilon), $"Contact {i}. Expected normal {expectedNormal} != {contact.Normal}");
            }
        }

        [TestMethod()]
        public void ContactResolverCollectionCreationTest()
        {
            var settings = new ContactResolverSettings();
            var resolver = new ContactResolver(settings);

            Assert.AreEqual(0, resolver.ContactCount);
            Assert.IsGreaterThan(0, resolver.ContactsLeft);
            Assert.IsTrue(resolver.HasFreeContacts());
        }

        [TestMethod()]
        public void ContactResolverCollectionAddContactTest()
        {
            var settings = new ContactResolverSettings();
            var resolver = new ContactResolver(settings);
            IRigidBody r1 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            IRigidBody r2 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });

            int count = resolver.ContactCount;
            int left = resolver.ContactsLeft;
            var v0 = Vector3.Zero;
            resolver.AddContact(r1, r2, in v0, in v0, 0);
            Assert.AreEqual(count + 1, resolver.ContactCount);
            Assert.AreEqual(left - 1, resolver.ContactsLeft);
            Assert.IsTrue(resolver.HasFreeContacts());
        }

        [TestMethod()]
        public void ContactResolverCollectionAddResetTest()
        {
            var settings = new ContactResolverSettings();
            var resolver = new ContactResolver(settings);
            IRigidBody r1 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            IRigidBody r2 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });

            int count = resolver.ContactCount;
            int left = resolver.ContactsLeft;
            var v0 = Vector3.Zero;
            resolver.AddContact(r1, r2, in v0, in v0, 0);
            Assert.AreEqual(count + 1, resolver.ContactCount);
            Assert.AreEqual(left - 1, resolver.ContactsLeft);
            Assert.IsTrue(resolver.HasFreeContacts());

            resolver.Reset();
            Assert.AreEqual(0, resolver.ContactCount);
            Assert.IsGreaterThan(0, resolver.ContactsLeft);
            Assert.IsTrue(resolver.HasFreeContacts());
        }

        [TestMethod()]
        public void ContactResolverCollectionOverflowTest()
        {
            var settings = new ContactResolverSettings();
            var resolver = new ContactResolver(settings);
            IRigidBody r1 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            IRigidBody r2 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });

            var v0 = Vector3.Zero;
            int left = resolver.ContactsLeft;
            for (int i = 0; i < left; i++)
            {
                resolver.AddContact(r1, r2, in v0, in v0, 0);
            }
            Assert.AreEqual(left, resolver.ContactCount);
            Assert.AreEqual(0, resolver.ContactsLeft);
            Assert.IsFalse(resolver.HasFreeContacts());

            resolver.Reset();
            Assert.AreEqual(0, resolver.ContactCount);
            Assert.IsGreaterThan(0, resolver.ContactsLeft);
            Assert.IsTrue(resolver.HasFreeContacts());
        }

        [TestMethod()]
        public void ContactResolverCollectionGetContactTest()
        {
            var settings = new ContactResolverSettings();
            var resolver = new ContactResolver(settings);

            var curr = resolver.CurrentContact;
            IRigidBody r1 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            IRigidBody r2 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            var pos = new Vector3(1, 2, 3);
            var norm = new Vector3(4, 5, 6);
            float pen = 7;

            resolver.AddContact(r1, r2, in pos, in norm, pen);
            Assert.AreEqual(curr.GetBody(0), r1);
            Assert.AreEqual(curr.GetBody(1), r2);
            Assert.AreEqual(curr.PositionFirst, pos);
            Assert.AreEqual(curr.Normal, norm);
            Assert.AreEqual(curr.Penetration, pen);

            Assert.AreNotSame(resolver.CurrentContact, curr);
        }

        [TestMethod()]
        public void ContactResolverResolveTest()
        {
            var settings = new ContactResolverSettings();
            var resolver = new ContactResolver(settings);
            float time = 1f / 60f;

            RigidBody r1 = new(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });

            RigidBody r2 = new(new() { Mass = 1f, InitialTransform = Matrix4x4.Translation(0, 1, 0) });
            r2.AddLinearVelocity(new Vector3(0, -1, 0));

            var pos = new Vector3(0, 0, 0);
            var norm = new Vector3(0, -1, 0);
            float pen = 0.5f;

            resolver.AddContact(r1, r2, in pos, in norm, pen);
            resolver.Resolve(time);

            Assert.IsLessThan(0, r1.Position.Y);
            Assert.IsGreaterThan(1, r2.Position.Y);
        }

        [TestMethod()]
        public void ContactResolverDampingDefaultTest()
        {
            var resolver = new ContactResolver(new ContactResolverSettings());
            IRigidBody r1 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            IRigidBody r2 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });

            var v0 = Vector3.Zero;
            var norm = new Vector3(0, -1, 0);
            resolver.AddContact(r1, r2, in v0, in v0, in norm, 0.5f, 0f, 0f);

            // Contacts added without explicit damping keep the zero-damping default
            Assert.AreEqual(0f, resolver.GetContact(0).Damping);
        }

        [TestMethod()]
        public void ContactResolverDampingClampedTest()
        {
            var resolver = new ContactResolver(new ContactResolverSettings());
            IRigidBody r1 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            IRigidBody r2 = new RigidBody(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });

            var v0 = Vector3.Zero;
            var norm = new Vector3(0, -1, 0);
            resolver.AddContact(r1, r2, in v0, in v0, in norm, 0.5f, 0f, 0f, 2f);
            resolver.AddContact(r1, r2, in v0, in v0, in norm, 0.5f, 0f, 0f, -1f);

            // Damping values are clamped to the [0, 1] range
            Assert.AreEqual(1f, resolver.GetContact(0).Damping);
            Assert.AreEqual(0f, resolver.GetContact(1).Damping);
        }

        [TestMethod()]
        public void ContactResolverDampingPreservesFractionOfAxialVelocityTest()
        {
            float time = 1f / 60f;
            var pos = Vector3.Zero;
            var norm = new Vector3(0, 1, 0);

            var rigidResolver = new ContactResolver(new ContactResolverSettings());
            RigidBody rigid1 = new(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            RigidBody rigid2 = new(new() { Mass = 1f, InitialTransform = Matrix4x4.Translation(0, 1, 0) });
            rigid2.AddLinearVelocity(new Vector3(0, -1, 0));
            rigidResolver.AddContact(rigid1, rigid2, in pos, in pos, in norm, 0.5f, 0f, 0f);

            var dampedResolver = new ContactResolver(new ContactResolverSettings());
            RigidBody damped1 = new(new() { Mass = 1f, InitialTransform = Matrix4x4.Identity });
            RigidBody damped2 = new(new() { Mass = 1f, InitialTransform = Matrix4x4.Translation(0, 1, 0) });
            damped2.AddLinearVelocity(new Vector3(0, -1, 0));
            dampedResolver.AddContact(damped1, damped2, in pos, in pos, in norm, 0.5f, 0f, 0f, 0.5f);

            // CalculateInternals (not Resolve) is used because resolution itself adjusts the contact
            // internal velocity field, erasing the pre-solve delta that this test verifies
            var rigidContact = rigidResolver.GetContact(0);
            var dampedContact = dampedResolver.GetContact(0);
            rigidContact.CalculateInternals(time);
            dampedContact.CalculateInternals(time);

            // With zero damping, the whole axial relative velocity is killed (original behavior)
            Assert.AreEqual(-1f, rigidContact.DesiredDeltaVelocity, 1e-3f);
            // With damping 0.5, half of the axial relative velocity is preserved
            Assert.AreEqual(-0.5f, dampedContact.DesiredDeltaVelocity, 1e-3f);
        }

        public static IEnumerable<object[]> HalfSpaceAndCapsuleTestData =>
        [
            // Capsule endpoints (local (0,±1,0)) at y=4 and y=6, both farther than the radius from the plane y=0
            [ new HalfSpaceAndCapsuleData
                {
                    CapsuleTransform = Matrix4x4.Translation(0, 5, 0),
                    IntersectionExpected = false,
                }
            ],
            // Base endpoint exactly one radius above the plane: distance equals radius, zero-penetration contact
            [ new HalfSpaceAndCapsuleData
                {
                    CapsuleTransform = Matrix4x4.Translation(0, 2, 0),
                    IntersectionExpected = true,
                    Contacts = [ new HalfSpaceAndCapsuleContactData { Point = new Vector3(0, 0, 0), Penetration = 0 } ]
                }
            ],
            // Capsule straddling the plane: base endpoint 1 below (penetration 2) plus cap endpoint touching
            [ new HalfSpaceAndCapsuleData
                {
                    CapsuleTransform = Matrix4x4.Identity,
                    IntersectionExpected = true,
                    Contacts =
                    [
                        new HalfSpaceAndCapsuleContactData { Point = new Vector3(0, -2, 0), Penetration = 2 },
                        new HalfSpaceAndCapsuleContactData { Point = new Vector3(0, 0, 0), Penetration = 0 }
                    ]
                }
            ],
            // Both endpoints below the plane: penetrations 4 and 2, contacts ordered base first
            [ new HalfSpaceAndCapsuleData
                {
                    CapsuleTransform = Matrix4x4.Translation(0, -2, 0),
                    IntersectionExpected = true,
                    Contacts =
                    [
                        new HalfSpaceAndCapsuleContactData { Point = new Vector3(0, -4, 0), Penetration = 4 },
                        new HalfSpaceAndCapsuleContactData { Point = new Vector3(0, -2, 0), Penetration = 2 }
                    ]
                }
            ],
        ];
        [TestMethod()]
        [DynamicData(nameof(HalfSpaceAndCapsuleTestData))]
        public void ContactDetectorHalfSpaceAndCapsuleTest(HalfSpaceAndCapsuleData testData)
        {
            var data = new ContactResolver();

            var plane = FromPlane(Vector3.Up, 0, Matrix4x4.Identity);
            var capsule = FromCapsule(1f, 4f, testData.CapsuleTransform);

            bool intersection = ContactDetector.BetweenObjects(capsule, plane, data);

            Assert.AreEqual(testData.IntersectionExpected, intersection, "Unexpected intersection state");

            if (!testData.IntersectionExpected)
            {
                Assert.AreEqual(0, data.ContactCount, "No contacts expected");
                return;
            }

            Assert.AreEqual(testData.Contacts.Length, data.ContactCount, "Unexpected contact count");

            for (int i = 0; i < data.ContactCount; i++)
            {
                var contact = data.GetContact(i);
                var expected = testData.Contacts[i];

                Assert.IsTrue(MathUtils.NearEqual(expected.Penetration, contact.Penetration), $"Contact {i}: expected penetration {expected.Penetration} != {contact.Penetration}");
                Assert.IsTrue(Vector3.NearEqual(expected.Point, contact.PositionFirst, Epsilon), $"Contact {i}: expected position {expected.Point} != {contact.PositionFirst}");
                Assert.IsTrue(Vector3.NearEqual(Vector3.Up, contact.Normal, Epsilon), $"Contact {i}: expected normal {Vector3.Up} != {contact.Normal}");
            }
        }

        public static IEnumerable<object[]> SphereAndSphereTestData =>
        [
            // Separated: center distance 4 >= sum of radii 3
            [ new SphereAndSphereData
                {
                    OneTransform = Matrix4x4.Translation(4, 0, 0),
                    TwoTransform = Matrix4x4.Identity,
                    IntersectionExpected = false,
                }
            ],
            // Just touching: center distance exactly equal to the sum of radii does not intersect
            [ new SphereAndSphereData
                {
                    OneTransform = Matrix4x4.Translation(3, 0, 0),
                    TwoTransform = Matrix4x4.Identity,
                    IntersectionExpected = false,
                }
            ],
            // Partial overlap: penetration 1, contact on the surface of the first sphere
            [ new SphereAndSphereData
                {
                    OneTransform = Matrix4x4.Translation(2, 0, 0),
                    TwoTransform = Matrix4x4.Identity,
                    IntersectionExpected = true,
                    Contact = new SphereAndSphereContactData
                    {
                        Point = new Vector3(1, 0, 0),
                        Normal = new Vector3(1, 0, 0),
                        Penetration = 1
                    }
                }
            ],
            // Deep overlap: center distance 0.5, penetration 2.5, contact behind the first sphere's center
            [ new SphereAndSphereData
                {
                    OneTransform = Matrix4x4.Translation(0.5f, 0, 0),
                    TwoTransform = Matrix4x4.Identity,
                    IntersectionExpected = true,
                    Contact = new SphereAndSphereContactData
                    {
                        Point = new Vector3(-0.5f, 0, 0),
                        Normal = new Vector3(1, 0, 0),
                        Penetration = 2.5f
                    }
                }
            ],
            // Concentric spheres: center distance zero is degenerate and reports no intersection
            [ new SphereAndSphereData
                {
                    OneTransform = Matrix4x4.Identity,
                    TwoTransform = Matrix4x4.Identity,
                    IntersectionExpected = false,
                }
            ],
            // Normal and contact point follow the actual separation direction (negative Z)
            [ new SphereAndSphereData
                {
                    OneTransform = Matrix4x4.Translation(0, 0, -2),
                    TwoTransform = Matrix4x4.Identity,
                    IntersectionExpected = true,
                    Contact = new SphereAndSphereContactData
                    {
                        Point = new Vector3(0, 0, -1),
                        Normal = new Vector3(0, 0, -1),
                        Penetration = 1
                    }
                }
            ],
        ];
        [TestMethod()]
        [DynamicData(nameof(SphereAndSphereTestData))]
        public void ContactDetectorSphereAndSphereTest(SphereAndSphereData testData)
        {
            var data = new ContactResolver();

            var one = FromRadius(1f, testData.OneTransform);
            var two = FromRadius(2f, testData.TwoTransform);

            bool intersection = ContactDetector.BetweenObjects(one, two, data);

            Assert.AreEqual(testData.IntersectionExpected, intersection, "Unexpected intersection state");

            if (!testData.IntersectionExpected)
            {
                Assert.AreEqual(0, data.ContactCount, "No contacts expected");
                return;
            }

            Assert.AreEqual(1, data.ContactCount, "A single contact is expected");

            var contact = data.GetContact(0);
            var expected = testData.Contact;

            Assert.IsTrue(Vector3.NearEqual(expected.Point, contact.PositionFirst, Epsilon), $"Expected position {expected.Point} != {contact.PositionFirst}");
            Assert.IsTrue(Vector3.NearEqual(expected.Normal, contact.Normal, Epsilon), $"Expected normal {expected.Normal} != {contact.Normal}");
            Assert.IsTrue(MathUtils.NearEqual(expected.Penetration, contact.Penetration), $"Expected penetration {expected.Penetration} != {contact.Penetration}");
        }
    }
}
