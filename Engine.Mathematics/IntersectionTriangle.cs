using System;

namespace Engine.Mathematics
{
    /// <summary>
    /// Triangle-Triangle Overlap Test
    /// </summary>
    /// <remarks>
    /// Fast and Robust Triangle-Triangle Overlap Test
    /// Using Orientation Predicates"  P. Guigue - O. Devillers
    /// Journal of Graphics Tools, 8(1), 2003
    ///
    /// Other information are available from the Web page http://www.acm.org/jgt/papers/GuigueDevillers03/
    ///
    /// Ported code from https://github.com/benardp/contours/blob/master/freestyle/view_map/triangle_triangle_intersection.c
    /// </remarks>
    static class IntersectionTriangle
    {
        /// <summary>
        /// Gets whether the specified triangles intersects or not
        /// </summary>
        /// <param name="t1">Triangle 1</param>
        /// <param name="t2">Triangle 2</param>
        public static bool Intersection(in Triangle t1, in Triangle t2)
        {
            var res = Intersection(in t1, in t2, out var coplanar, out var test1, out var test2, out var distances);
            if (!res)
            {
                return false;
            }

            if (coplanar)
            {
                var n = t1.Normal;
                return Coplanar3D(in t1, in t2, in n);
            }

            var intRes = DetectIntersection3D(in test1, in test2, in distances, out var inTest1, out var inTest2);
            if (!intRes)
            {
                var n = t1.Normal;
                return Coplanar3D(in test1, in test2, in n);
            }

            return CheckMinMax(in inTest1, in inTest2);
        }

        /// <summary>
        /// Gets whether the specified triangles intersects or not
        /// </summary>
        /// <param name="t1">Triangle 1</param>
        /// <param name="t2">Triangle 2</param>
        /// <param name="segment">If the triangles are not coplanar and there was intersection, returns de intersections segment</param>
        public static bool Intersection(in Triangle t1, in Triangle t2, out Segment? segment)
        {
            var res = Intersection(in t1, in t2, out var coplanar, out var test1, out var test2, out var distances);
            if (!res)
            {
                segment = null;
                return false;
            }

            if (coplanar)
            {
                segment = null;
                var n = t1.Normal;
                return Coplanar3D(in t1, in t2, in n);
            }

            var intRes = DetectIntersection3D(in test1, in test2, in distances, out var inTest1, out var inTest2);
            if (!intRes)
            {
                segment = null;
                var n = t1.Normal;
                return Coplanar3D(in test1, in test2, in n);
            }

            var n1 = t1.Normal;
            var n2 = t2.Normal;
            return ConstructIntersection3D(in inTest1, in inTest2, in n1, in n2, out segment);
        }

        private static bool Intersection(in Triangle t1, in Triangle t2, out bool coplanar, out Triangle test1, out Triangle test2, out Vector3 distances)
        {
            coplanar = false;

            // Compute distance signs of p1, q1 and r1 to the plane of triangle(p2,q2,r2)
            ComputeDistances(in t1, in t2, out var dist1, out var dp1, out var dq1, out var dr1);
            if (!dist1)
            {
                test1 = default;
                test2 = default;
                distances = default;

                return false;
            }

            // Compute distance signs of p2, q2 and r2 to the plane of triangle(p1,q1,r1)
            ComputeDistances(in t2, in t1, out var dist2, out var dp2, out var dq2, out var dr2);
            if (!dist2)
            {
                test1 = default;
                test2 = default;
                distances = default;

                return false;
            }

            // Permutation in a canonical form of T1's vertices
            if (dp1 > 0f)
            {
                TestIntersectionDp1Major(in t1, in t2, dq1, dr1, dp2, dq2, dr2, out test1, out test2, out distances);
            }
            else if (dp1 < 0f)
            {
                TestIntersectionDp1Minor(in t1, in t2, dq1, dr1, dp2, dq2, dr2, out test1, out test2, out distances);
            }
            else
            {
                TestIntersectionDp1Zero(in t1, in t2, dq1, dr1, dp2, dq2, dr2, out test1, out test2, out distances, out coplanar);
            }

            return true;
        }

        private static void ComputeDistances(in Triangle a, in Triangle b, out bool dist, out float dp, out float dq, out float dr)
        {
            Vector3.Subtract(in a.Point1, in b.Point3, out var s1);
            Vector3.Subtract(in a.Point2, in b.Point3, out var s2);
            Vector3.Subtract(in a.Point3, in b.Point3, out var s3);

            var n = b.Normal;
            Vector3.Dot(in s1, in n, out dp);
            Vector3.Dot(in s2, in n, out dq);
            Vector3.Dot(in s3, in n, out dr);

            dist = !((dp * dq) > 0f && (dp * dr) > 0f);
        }

        private static void TestIntersectionDp1Major(in Triangle a, in Triangle b, float dq1, float dr1, float dp2, float dq2, float dr2, out Triangle test1, out Triangle test2, out Vector3 distances)
        {
            if (dq1 > 0f)
            {
                test1 = new(a.Point3, a.Point1, a.Point2);
                test2 = new(b.Point1, b.Point3, b.Point2);
                distances = new(dp2, dr2, dq2);
            }
            else if (dr1 > 0f)
            {
                test1 = new(a.Point2, a.Point3, a.Point1);
                test2 = new(b.Point1, b.Point3, b.Point2);
                distances = new(dp2, dr2, dq2);
            }
            else
            {
                test1 = new(a.Point1, a.Point2, a.Point3);
                test2 = new(b.Point1, b.Point2, b.Point3);
                distances = new(dp2, dq2, dr2);
            }
        }

        private static void TestIntersectionDp1Minor(in Triangle a, in Triangle b, float dq1, float dr1, float dp2, float dq2, float dr2, out Triangle test1, out Triangle test2, out Vector3 distances)
        {
            if (dq1 < 0f)
            {
                test1 = new(a.Point3, a.Point1, a.Point2);
                test2 = new(b.Point1, b.Point2, b.Point3);
                distances = new(dp2, dq2, dr2);
            }
            else if (dr1 < 0f)
            {
                test1 = new(a.Point2, a.Point3, a.Point1);
                test2 = new(b.Point1, b.Point2, b.Point3);
                distances = new(dp2, dq2, dr2);
            }
            else
            {
                test1 = new(a.Point1, a.Point2, a.Point3);
                test2 = new(b.Point1, b.Point3, b.Point2);
                distances = new(dp2, dr2, dq2);
            }
        }

        private static void TestIntersectionDp1Zero(in Triangle a, in Triangle b, float dq1, float dr1, float dp2, float dq2, float dr2, out Triangle test1, out Triangle test2, out Vector3 distances, out bool coplanar)
        {
            coplanar = false;

            if (dq1 < 0f)
            {
                if (dr1 >= 0f)
                {
                    test1 = new(a.Point2, a.Point3, a.Point1);
                    test2 = new(b.Point1, b.Point3, b.Point2);
                    distances = new(dp2, dr2, dq2);
                }
                else
                {
                    test1 = new(a.Point1, a.Point2, a.Point3);
                    test2 = new(b.Point1, b.Point2, b.Point3);
                    distances = new(dp2, dq2, dr2);
                }
            }
            else if (dq1 > 0f)
            {
                if (dr1 > 0f)
                {
                    test1 = new(a.Point1, a.Point2, a.Point3);
                    test2 = new(b.Point1, b.Point3, b.Point2);
                    distances = new(dp2, dr2, dq2);
                }
                else
                {
                    test1 = new(a.Point2, a.Point3, a.Point1);
                    test2 = new(b.Point1, b.Point2, b.Point3);
                    distances = new(dp2, dq2, dr2);
                }
            }
            else
            {
                if (dr1 > 0f)
                {
                    test1 = new(a.Point3, a.Point1, a.Point2);
                    test2 = new(b.Point1, b.Point2, b.Point3);
                    distances = new(dp2, dq2, dr2);
                }
                else if (dr1 < 0f)
                {
                    test1 = new(a.Point3, a.Point1, a.Point2);
                    test2 = new(b.Point1, b.Point3, b.Point2);
                    distances = new(dp2, dr2, dq2);
                }
                else
                {
                    coplanar = true;
                    test1 = default;
                    test2 = default;
                    distances = default;
                }
            }
        }

        private static bool DetectIntersection3D(in Triangle a, in Triangle b, in Vector3 distances, out Triangle test1, out Triangle test2)
        {
            float dp2 = distances.X;
            float dq2 = distances.Y;
            float dr2 = distances.Z;

            if (dp2 > 0f)
            {
                TestIntersection3DDp2Major(in a, in b, dq2, dr2, out test1, out test2);
            }
            else if (dp2 < 0f)
            {
                TestIntersection3DDp2Minor(in a, in b, dq2, dr2, out test1, out test2);
            }
            else
            {
                if (!TestIntersection3DDp2Zero(in a, in b, dq2, dr2, out test1, out test2))
                {
                    return false;
                }
            }

            return true;
        }

        private static void TestIntersection3DDp2Major(in Triangle a, in Triangle b, float dq2, float dr2, out Triangle test1, out Triangle test2)
        {
            if (dq2 > 0f)
            {
                test1 = new(a.Point1, a.Point3, a.Point2);
                test2 = new(b.Point3, b.Point1, b.Point2);
            }
            else if (dr2 > 0f)
            {
                test1 = new(a.Point1, a.Point3, a.Point2);
                test2 = new(b.Point2, b.Point3, b.Point1);
            }
            else
            {
                test1 = new(a.Point1, a.Point2, a.Point3);
                test2 = new(b.Point1, b.Point2, b.Point3);
            }
        }

        private static void TestIntersection3DDp2Minor(in Triangle a, in Triangle b, float dq2, float dr2, out Triangle test1, out Triangle test2)
        {
            if (dq2 < 0f)
            {
                test1 = new(a.Point1, a.Point2, a.Point3);
                test2 = new(b.Point3, b.Point1, b.Point2);
            }
            else if (dr2 < 0f)
            {
                test1 = new(a.Point1, a.Point2, a.Point3);
                test2 = new(b.Point2, b.Point3, b.Point1);
            }
            else
            {
                test1 = new(a.Point1, a.Point3, a.Point2);
                test2 = new(b.Point1, b.Point2, b.Point3);
            }
        }

        private static bool TestIntersection3DDp2Zero(in Triangle a, in Triangle b, float dq2, float dr2, out Triangle test1, out Triangle test2)
        {
            if (dq2 < 0f)
            {
                if (dr2 >= 0f)
                {
                    test1 = new(a.Point1, a.Point3, a.Point2);
                    test2 = new(b.Point2, b.Point3, b.Point1);
                }
                else
                {
                    test1 = new(a.Point1, a.Point2, a.Point3);
                    test2 = new(b.Point1, b.Point2, b.Point3);
                }
            }
            else if (dq2 > 0f)
            {
                if (dr2 > 0f)
                {
                    test1 = new(a.Point1, a.Point3, a.Point2);
                    test2 = new(b.Point1, b.Point2, b.Point3);
                }
                else
                {
                    test1 = new(a.Point1, a.Point2, a.Point3);
                    test2 = new(b.Point2, b.Point3, b.Point1);
                }
            }
            else
            {
                if (dr2 > 0f)
                {
                    test1 = new(a.Point1, a.Point2, a.Point3);
                    test2 = new(b.Point3, b.Point1, b.Point2);
                }
                else if (dr2 < 0f)
                {
                    test1 = new(a.Point1, a.Point3, a.Point2);
                    test2 = new(b.Point3, b.Point1, b.Point2);
                }
                else
                {
                    test1 = default;
                    test2 = default;
                    return false;
                }
            }

            return true;
        }

        private static bool ConstructIntersection3D(in Triangle a, in Triangle b, in Vector3 n1, in Vector3 n2, out Segment? segment)
        {
            Vector3.Subtract(in a.Point2, in a.Point1, out var v1);
            Vector3.Subtract(in b.Point3, in a.Point1, out var v2);
            Vector3.Cross(in v1, in v2, out var N);
            Vector3.Subtract(in b.Point1, in a.Point1, out var v);

            if (Vector3.Dot(v, N) > 0f)
            {
                return ConstructAxis0(in a, in b, v, in v2, n1, n2, out segment);
            }
            else
            {
                return ConstructAxis1(in a, in b, v, in v1, n1, n2, out segment);
            }
        }

        private static bool ConstructAxis0(in Triangle a, in Triangle b, Vector3 s1, in Vector3 s2, Vector3 n1, Vector3 n2, out Segment? segment)
        {
            segment = null;

            Vector3.Subtract(in a.Point3, in a.Point1, out var v1);
            Vector3.Cross(in v1, in s2, out var N);
            Vector3.Dot(in s1, in N, out float d);
            if (d > 0f) return false;

            Vector3.Subtract(in b.Point2, in a.Point1, out var v2);
            Vector3.Cross(in v1, in v2, out N);
            Vector3.Dot(in s1, in N, out d);
            if (d > 0.0f)
            {
                Vector3.Subtract(in a.Point1, in b.Point1, out v1);
                Vector3.Subtract(in a.Point1, in a.Point3, out v2);
                float alpha = Vector3.Dot(v1, n2) / Vector3.Dot(v2, n2);
                Vector3.Multiply(in v2, alpha, out v1);
                Vector3.Subtract(in a.Point1, in v1, out var source);

                Vector3.Subtract(in b.Point1, in a.Point1, out v1);
                Vector3.Subtract(in b.Point1, in b.Point3, out v2);
                alpha = Vector3.Dot(v1, n1) / Vector3.Dot(v2, n1);
                Vector3.Multiply(in v2, alpha, out v1);
                Vector3.Subtract(in b.Point1, in v1, out var target);

                segment = new(source, target);
                return true;
            }
            else
            {
                Vector3.Subtract(in b.Point1, in a.Point1, out v1);
                Vector3.Subtract(in b.Point1, in b.Point2, out v2);
                float alpha = Vector3.Dot(v1, n1) / Vector3.Dot(v2, n1);
                Vector3.Multiply(in v2, alpha, out v1);
                Vector3.Subtract(in b.Point1, in v1, out var source);

                Vector3.Subtract(in b.Point1, in a.Point1, out v1);
                Vector3.Subtract(in b.Point1, in b.Point3, out v2);
                alpha = Vector3.Dot(v1, n1) / Vector3.Dot(v2, n1);
                Vector3.Multiply(in v2, alpha, out v1);
                Vector3.Subtract(in b.Point1, in v1, out var target);

                segment = new(source, target);
                return true;
            }
        }

        private static bool ConstructAxis1(in Triangle a, in Triangle b, Vector3 s1, in Vector3 s2, Vector3 n1, Vector3 n2, out Segment? segment)
        {
            segment = null;

            Vector3.Subtract(in b.Point2, in a.Point1, out var v2);
            Vector3.Cross(in s2, in v2, out var N);
            Vector3.Dot(in s1, in N, out var d);
            if (d < 0f) return false;

            Vector3.Subtract(in a.Point3, in a.Point1, out var v1);
            Vector3.Cross(in v1, in v2, out N);
            Vector3.Dot(in s1, in N, out d);
            if (d >= 0f)
            {
                Vector3.Subtract(in a.Point1, in b.Point1, out v1);
                Vector3.Subtract(in a.Point1, in a.Point3, out v2);
                float alpha = Vector3.Dot(v1, n2) / Vector3.Dot(v2, n2);
                Vector3.Multiply(in v2, alpha, out v1);
                Vector3.Subtract(in a.Point1, in v1, out var source);

                Vector3.Subtract(in a.Point1, in b.Point1, out v1);
                Vector3.Subtract(in a.Point1, in a.Point2, out v2);
                alpha = Vector3.Dot(v1, n2) / Vector3.Dot(v2, n2);
                Vector3.Multiply(in v2, alpha, out v1);
                Vector3.Subtract(in a.Point1, in v1, out var target);

                segment = new(source, target);
                return true;
            }
            else
            {
                Vector3.Subtract(in b.Point1, in a.Point1, out v1);
                Vector3.Subtract(in b.Point1, in b.Point2, out v2);
                float alpha = Vector3.Dot(v1, n1) / Vector3.Dot(v2, n1);
                Vector3.Multiply(in v2, alpha, out v1);
                Vector3.Subtract(in b.Point1, in v1, out var source);

                Vector3.Subtract(in a.Point1, in b.Point1, out v1);
                Vector3.Subtract(in a.Point1, in a.Point2, out v2);
                alpha = Vector3.Dot(v1, n2) / Vector3.Dot(v2, n2);
                Vector3.Multiply(in v2, alpha, out v1);
                Vector3.Subtract(in a.Point1, in v1, out var target);

                segment = new(source, target);
                return true;
            }
        }

        private static bool CheckMinMax(in Triangle a, in Triangle b)
        {
            Vector3.Subtract(in b.Point1, in a.Point2, out var b1a2);
            Vector3.Subtract(in a.Point1, in a.Point2, out var a1a2);
            Vector3.Subtract(in b.Point2, in a.Point2, out var b2a2);

            Vector3.Cross(in b1a2, in a1a2, out var n1);
            Vector3.Dot(in b2a2, in n1, out float d);
            if (d > 0f) return false;

            Vector3.Subtract(in b.Point1, in a.Point1, out var b1a3);
            Vector3.Subtract(in a.Point3, in a.Point1, out var a3a1);
            Vector3.Subtract(in b.Point3, in a.Point1, out var b3a1);

            Vector3.Cross(in b1a3, in a3a1, out n1);
            Vector3.Dot(in b3a1, in n1, out d);
            if (d > 0f) return false;

            return true;
        }

        private static bool Coplanar3D(in Triangle a, in Triangle b, in Vector3 n1)
        {
            // Projection of the triangles in 3D onto 2D such that the area of the projection is maximized.
            float nX = MathF.Abs(n1.X);
            float nY = MathF.Abs(n1.Y);
            float nZ = MathF.Abs(n1.Z);

            Vector2 p1, q1, r1, p2, q2, r2;

            if ((nX > nZ) && (nX >= nY))
            {
                // Project onto plane YZ
                p1 = a.Point2.ZY;
                q1 = a.Point1.ZY;
                r1 = a.Point3.ZY;

                p2 = b.Point2.ZY;
                q2 = b.Point1.ZY;
                r2 = b.Point3.ZY;
            }
            else if ((nY > nZ) && (nY >= nX))
            {
                // Project onto plane XZ
                p1 = a.Point2.XZ;
                q1 = a.Point1.XZ;
                r1 = a.Point3.XZ;

                p2 = b.Point2.XZ;
                q2 = b.Point1.XZ;
                r2 = b.Point3.XZ;
            }
            else
            {
                // Project onto plane XY
                p1 = a.Point1.XY;
                q1 = a.Point2.XY;
                r1 = a.Point3.XY;

                p2 = b.Point1.XY;
                q2 = b.Point2.XY;
                r2 = b.Point3.XY;
            }

            return Overlap2D(in p1, in q1, in r1, in p2, in q2, in r2);
        }

        private static bool Overlap2D(
            in Vector2 p1, in Vector2 q1, in Vector2 r1,
            in Vector2 p2, in Vector2 q2, in Vector2 r2)
        {
            if (Orient2D(in p1, in q1, in r1) < 0f)
            {
                if (Orient2D(in p2, in q2, in r2) < 0f)
                {
                    return DetectIntersection2D(in p1, in r1, in q1, in p2, in r2, in q2);
                }
                else
                {
                    return DetectIntersection2D(in p1, in r1, in q1, in p2, in q2, in r2);
                }
            }
            else
            {
                if (Orient2D(in p2, in q2, in r2) < 0f)
                {
                    return DetectIntersection2D(in p1, in q1, in r1, in p2, in r2, in q2);
                }
                else
                {
                    return DetectIntersection2D(in p1, in q1, in r1, in p2, in q2, in r2);
                }
            }
        }

        private static float Orient2D(
            in Vector2 p1, in Vector2 p2, in Vector2 p3)
        {
            return
                (p1.X - p3.X) * (p2.Y - p3.Y) -
                (p1.Y - p3.Y) * (p2.X - p3.X);
        }

        private static bool DetectIntersection2D(
            in Vector2 p1, in Vector2 q1, in Vector2 r1,
            in Vector2 p2, in Vector2 q2, in Vector2 r2)
        {
            if (Orient2D(in p2, in q2, in p1) >= 0f)
            {
                return TestIntersection2DMajor(in p1, in q1, in r1, in p2, in q2, in r2);
            }
            else
            {
                return TestIntersection2DMinor(in p1, in q1, in r1, in p2, in q2, in r2);
            }
        }

        private static bool TestIntersection2DMajor(
            in Vector2 p1, in Vector2 q1, in Vector2 r1,
            in Vector2 p2, in Vector2 q2, in Vector2 r2)
        {
            if (Orient2D(in q2, in r2, in p1) >= 0f)
            {
                if (Orient2D(in r2, in p2, in p1) >= 0f)
                {
                    return true;
                }
                else
                {
                    return IntersectionEdge(in p1, in q1, in r1, in p2, in r2);
                }
            }
            else
            {
                if (Orient2D(in r2, in p2, in p1) >= 0f)
                {
                    return IntersectionEdge(in p1, in q1, in r1, in r2, in q2);
                }
                else
                {
                    return IntersectionVertex(in p1, in q1, in r1, in p2, in q2, in r2);
                }
            }
        }

        private static bool TestIntersection2DMinor(
            in Vector2 p1, in Vector2 q1, in Vector2 r1,
            in Vector2 p2, in Vector2 q2, in Vector2 r2)
        {
            if (Orient2D(in q2, in r2, in p1) >= 0f)
            {
                if (Orient2D(in r2, in p2, in p1) >= 0f)
                {
                    return IntersectionEdge(in p1, in q1, in r1, in q2, in p2);
                }
                else
                {
                    return IntersectionVertex(in p1, in q1, in r1, in q2, in r2, in p2);
                }
            }
            else
            {
                return IntersectionVertex(in p1, in q1, in r1, in r2, in p2, in q2);
            }
        }

        private static bool IntersectionVertex(
            in Vector2 p1, in Vector2 q1, in Vector2 r1,
            in Vector2 p2, in Vector2 q2, in Vector2 r2)
        {
            if (Orient2D(in r2, in p2, in q1) >= 0f)
            {
                if (Orient2D(in r2, in q2, in q1) <= 0f)
                {
                    if (Orient2D(in p1, in p2, in q1) > 0f)
                    {
                        return Orient2D(in p1, in q2, in q1) <= 0f;
                    }
                    else if (Orient2D(in p1, in p2, in r1) >= 0f)
                    {
                        return Orient2D(in q1, in r1, in p2) >= 0f;
                    }
                }
                else if (Orient2D(in p1, in q2, in q1) <= 0f && Orient2D(in r2, in q2, in r1) <= 0f)
                {
                    return Orient2D(in q1, in r1, in q2) >= 0f;
                }
            }
            else if (Orient2D(in r2, in p2, in r1) >= 0f)
            {
                if (Orient2D(in q1, in r1, in r2) >= 0f)
                {
                    return Orient2D(in p1, in p2, in r1) >= 0f;
                }
                else if (Orient2D(in q1, in r1, in q2) >= 0f)
                {
                    return Orient2D(in r2, in r1, in q2) >= 0f;
                }
            }

            return false;
        }

        private static bool IntersectionEdge(
            in Vector2 p1, in Vector2 q1, in Vector2 r1,
            in Vector2 p2, in Vector2 r2)
        {
            if (Orient2D(in r2, in p2, in q1) >= 0f)
            {
                if (Orient2D(in p1, in p2, in q1) >= 0f)
                {
                    return Orient2D(in p1, in q1, in r2) >= 0f;
                }
                else if (Orient2D(in q1, in r1, in p2) >= 0f)
                {
                    return Orient2D(in r1, in p1, in p2) >= 0f;
                }
            }
            else if (Orient2D(in r2, in p2, in r1) >= 0f && Orient2D(in p1, in p2, in r1) >= 0f)
            {
                if (Orient2D(in p1, in r1, in r2) >= 0f)
                {
                    return true;
                }

                return Orient2D(in q1, in r1, in r2) >= 0f;
            }

            return false;
        }
    }
}
