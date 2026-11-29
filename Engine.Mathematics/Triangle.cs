using Newtonsoft.Json;
using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Engine.Mathematics
{
    /// <summary>
    /// Triangle
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="point1">Point 1</param>
    /// <param name="point2">Point 2</param>
    /// <param name="point3">Point 3</param>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    [JsonObject(MemberSerialization.OptIn)]
    public struct Triangle(Vector3 point1, Vector3 point2, Vector3 point3) : IEquatable<Triangle>, IRayIntersectable, IVertexList
    {
        const string TriangleStr = "Vertex1:{0} Vertex2:{1} Vertex3:{2}";
        const string ArrayValidationMessage = "The destination array must be of same length or larger length than the source array.";

        /// <summary>
        /// First point
        /// </summary>
        [JsonProperty]
        public Vector3 Point1 = point1;
        /// <summary>
        /// Second point
        /// </summary>
        [JsonProperty]
        public Vector3 Point2 = point2;
        /// <summary>
        /// Third point
        /// </summary>
        [JsonProperty]
        public Vector3 Point3 = point3;
        /// <summary>
        /// Gets the triangle normal
        /// </summary>
        public readonly Vector3 Normal => Vector3.CalculateNormalLH(Point1, Point2, Point3);

        /// <summary>
        /// Returns the triangle vertex by index
        /// </summary>
        /// <param name="index">Index</param>
        /// <returns>Returns a triangle vertex</returns>
        public readonly Vector3 this[int index]
        {
            get
            {
                return index switch
                {
                    0 => Point1,
                    1 => Point2,
                    2 => Point3,
                    _ => throw new ArgumentOutOfRangeException(nameof(index)),
                };
            }
        }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="v1X">Point 1 X</param>
        /// <param name="v1Y">Point 1 Y</param>
        /// <param name="v1Z">Point 1 Z</param>
        /// <param name="v2X">Point 2 X</param>
        /// <param name="v2Y">Point 2 Y</param>
        /// <param name="v2Z">Point 2 Z</param>
        /// <param name="v3X">Point 3 X</param>
        /// <param name="v3Y">Point 3 Y</param>
        /// <param name="v3Z">Point 3 Z</param>
        public Triangle(float v1X, float v1Y, float v1Z, float v2X, float v2Y, float v2Z, float v3X, float v3Y, float v3Z)
            : this(new Vector3(v1X, v1Y, v1Z), new Vector3(v2X, v2Y, v2Z), new Vector3(v3X, v3Y, v3Z))
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="points">Point array</param>
        public Triangle(Vector3[] points) : this(points[0], points[1], points[2])
        {

        }

        /// <summary>
        /// Transform triangle coordinates
        /// </summary>
        /// <param name="triangle">Triangle</param>
        /// <param name="transform">Transformation</param>
        /// <param name="result">Contains the new triange</param>
        public static void Transform(ref Triangle triangle, ref Matrix4x4 transform, out Triangle result)
        {
            if (transform.IsIdentity)
            {
                result.Point1 = triangle.Point1;
                result.Point2 = triangle.Point2;
                result.Point3 = triangle.Point3;
                return;
            }

            result.Point1 = Vector3.TransformCoordinate(triangle.Point1, transform);
            result.Point2 = Vector3.TransformCoordinate(triangle.Point2, transform);
            result.Point3 = Vector3.TransformCoordinate(triangle.Point3, transform);
        }
        /// <summary>
        /// Transform triangle coordinates
        /// </summary>
        /// <param name="triangle">Triangle</param>
        /// <param name="transform">Transformation</param>
        /// <returns>Returns new triangle</returns>
        public static Triangle Transform(Triangle triangle, Matrix4x4 transform)
        {
            Transform(ref triangle, ref transform, out var res);
            return res;
        }
        /// <summary>
        /// Transform triangle list coordinates
        /// </summary>
        /// <param name="source">Triangle list</param>
        /// <param name="transform">Transformation</param>
        /// <param name="destination">Contains the new triangle list</param>
        public static void Transform(Triangle[] source, ref Matrix4x4 transform, Triangle[] destination)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(destination);
            if (destination.Length < source.Length) throw new ArgumentOutOfRangeException(nameof(destination), ArrayValidationMessage);

            if (source.Length == 0) return;

            for (int i = 0; i < source.Length; i++)
            {
                Transform(ref source[i], ref transform, out destination[i]);
            }
        }
        /// <summary>
        /// Transform triangle list coordinates
        /// </summary>
        /// <param name="source">Triangle list</param>
        /// <param name="transform">Transformation</param>
        /// <param name="destination">Contains the new triangle list</param>
        public static void Transform(Triangle[] source, Matrix4x4 transform, Triangle[] destination)
        {
            Transform(source, ref transform, destination);
        }
        /// <summary>
        /// Transform triangle list coordinates
        /// </summary>
        /// <param name="source">Triangle list</param>
        /// <param name="transform">Transformation</param>
        /// <returns>Returns new triangle list</returns>
        public static Triangle[] Transform(Triangle[] source, ref Matrix4x4 transform)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (source.Length == 0) return [];

            var res = new Triangle[source.Length];
            Transform(source, ref transform, res);
            return res;
        }
        /// <summary>
        /// Transform triangle list coordinates
        /// </summary>
        /// <param name="source">Triangle list</param>
        /// <param name="transform">Transformation</param>
        /// <returns>Returns new triangle list</returns>
        public static Triangle[] Transform(Triangle[] source, Matrix4x4 transform)
        {
            return Transform(source, ref transform);
        }

        /// <summary>
        /// Reverses the normal of all the triangles of the list
        /// </summary>
        /// <param name="triangles">Triangle list</param>
        /// <returns>Returns a new triangle list</returns>
        public static Triangle[] ReverseNormal(Triangle[] triangles)
        {
            ArgumentNullException.ThrowIfNull(triangles);

            if (triangles.Length == 0) return [];

            Triangle[] trTris = new Triangle[triangles.Length];
            for (int i = 0; i < triangles.Length; i++)
            {
                trTris[i] = triangles[i].Reverse();
            }
            return trTris;
        }
        /// <summary>
        /// Reverses the normal of all the triangles of the list
        /// </summary>
        /// <param name="vertices">Point list</param>
        /// <returns>Returns a new point list</returns>
        public static Vector3[] ReverseNormal(Vector3[] vertices)
        {
            ArgumentNullException.ThrowIfNull(vertices);

            if (vertices.Length % 3 != 0)
            {
                throw new ArgumentException("The point list must be divisible by three.", nameof(vertices));
            }

            Vector3[] trVertices = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i += 3)
            {
                trVertices[i + 0] = vertices[i + 0];
                trVertices[i + 1] = vertices[i + 2];
                trVertices[i + 2] = vertices[i + 1];
            }
            return trVertices;
        }
        /// <summary>
        /// Reverses the normal of all the triangles of the list
        /// </summary>
        /// <param name="indices">Index list</param>
        /// <returns>Returns a new index list</returns>
        public static uint[] ReverseNormal(uint[] indices)
        {
            ArgumentNullException.ThrowIfNull(indices);

            if (indices.Length % 3 != 0)
            {
                throw new ArgumentException("The index list must be divisible by three.", nameof(indices));
            }

            uint[] trIndices = new uint[indices.Length];
            for (int i = 0; i < indices.Length; i += 3)
            {
                trIndices[i + 0] = indices[i + 0];
                trIndices[i + 1] = indices[i + 2];
                trIndices[i + 2] = indices[i + 1];
            }
            return trIndices;
        }

        /// <summary>
        /// Gets the barycentric coordinates of a triangle, given a reference point
        /// </summary>
        /// <param name="a">First triangle point</param>
        /// <param name="b">Second triangle point</param>
        /// <param name="c">Third triangle point</param>
        /// <param name="p">Point</param>
        /// <remarks>
        /// Point must be into the triangle
        /// Code from Christen Erickson's Real-Time Collision Detection
        /// </remarks>
        public static void CalculateBarycenter(ref Vector3 a, ref Vector3 b, ref Vector3 c, ref Vector3 p, out Vector3 result)
        {
            Vector3.Subtract(ref b, ref a, out var v0);
            Vector3.Subtract(ref c, ref a, out var v1);
            Vector3.Subtract(ref p, ref a, out var v2);

            Vector3.Dot(ref v0, ref v0, out float d00);
            Vector3.Dot(ref v0, ref v1, out float d01);
            Vector3.Dot(ref v1, ref v1, out float d11);
            Vector3.Dot(ref v2, ref v0, out float d20);
            Vector3.Dot(ref v2, ref v1, out float d21);
            float denom = d00 * d11 - d01 * d01;

            float v = (d11 * d20 - d01 * d21) / denom;
            float w = (d00 * d21 - d01 * d20) / denom;
            float u = 1.0f - v - w;

            result.X = u;
            result.Y = v;
            result.Z = w;
        }
        /// <summary>
        /// Gets the barycentric coordinates of a triangle, given a reference point
        /// </summary>
        /// <param name="a">First triangle point</param>
        /// <param name="b">Second triangle point</param>
        /// <param name="c">Third triangle point</param>
        /// <param name="p">Point</param>
        /// <remarks>
        /// Point must be into the triangle
        /// Code from Christen Erickson's Real-Time Collision Detection
        /// </remarks>
        public static Vector3 CalculateBarycenter(Vector3 a, Vector3 b, Vector3 c, Vector3 p)
        {
            CalculateBarycenter(ref a, ref b, ref c, ref p, out var res);
            return res;
        }
        /// <summary>
        /// Gets the barycentric coordinates of a triangle, given a reference point
        /// </summary>
        /// <param name="t">Triangle</param>
        /// <param name="p">Point</param>
        /// <param name="result">Contains the barycenter</param>
        public static void CalculateBarycenter(ref Triangle t, ref Vector3 p, out Vector3 result)
        {
            CalculateBarycenter(ref t.Point1, ref t.Point2, ref t.Point3, ref p, out result);
        }
        /// <summary>
        /// Gets the barycentric coordinates of a triangle, given a reference point
        /// </summary>
        /// <param name="t">Triangle</param>
        /// <param name="p">Point</param>
        public static Vector3 CalculateBarycenter(Triangle t, Vector3 p)
        {
            CalculateBarycenter(ref t.Point1, ref t.Point2, ref t.Point3, ref p, out var res);
            return res;
        }

        /// <summary>
        /// Projects the triangle into the given vector
        /// </summary>
        /// <param name="vector">Direction vector</param>
        /// <returns>Returns the projection vector</returns>
        public readonly Vector3 ProjectToVector(ref Vector3 value)
        {
            var vector = value;

            if (!vector.IsNormalized)
            {
                vector = Vector3.Normalize(vector);
            }

            // Calculate the projection of each vertex
            var projectedVertex1 = Vector3.Project(vector, Point1);
            var projectedVertex2 = Vector3.Project(vector, Point2);
            var projectedVertex3 = Vector3.Project(vector, Point3);

            // Calculate the minimum and maximum projected points
            var minPoint = Vector3.Min(Vector3.Min(projectedVertex1, projectedVertex2), projectedVertex3);
            var maxPoint = Vector3.Max(Vector3.Max(projectedVertex1, projectedVertex2), projectedVertex3);

            return maxPoint - minPoint;
        }
        /// <summary>
        /// Projects the triangle into the given vector
        /// </summary>
        /// <param name="vector">Direction vector</param>
        /// <returns>Returns the projection vector</returns>
        public readonly Vector3 ProjectToVector(Vector3 vector)
        {
            return ProjectToVector(ref vector);
        }

        /// <inheritdoc/>
        public readonly Vector3[] GetVertices()
        {
            return
            [
                Point1,
                Point2,
                Point3,
            ];
        }
        /// <inheritdoc/>
        public readonly Vector3 GetVertex(int index)
        {
            return index switch
            {
                0 => Point1,
                1 => Point2,
                2 => Point3,
                _ => throw new ArgumentOutOfRangeException(nameof(index)),
            };
        }
        /// <inheritdoc/>
        public readonly uint GetStride()
        {
            return 3;
        }

        /// <summary>
        /// Gets the triangle plane
        /// </summary>
        public readonly Plane GetPlane()
        {
            return new Plane(Point1, Point2, Point3);
        }
        /// <summary>
        /// Gets the triangle minimal point
        /// </summary>
        public readonly Vector3 GetMinPoint()
        {
            return Vector3.Min(Point1, Vector3.Min(Point2, Point3));
        }
        /// <summary>
        /// Gets the triangle maximal point
        /// </summary>
        public readonly Vector3 GetMaxPoint()
        {
            return Vector3.Max(Point1, Vector3.Max(Point2, Point3));
        }
        /// <summary>
        /// Gets the triangle inclination angle
        /// </summary>
        public readonly float GetInclination()
        {
            return Vector3.Angle(Normal, Vector3.Down);
        }

        /// <summary>
        /// Retrieves the three edges of the triangle.
        /// </summary>
        /// <returns>An array of vectors representing the three edges of the triangle.</returns>
        public readonly Segment[] GetEdgeSegments()
        {
            return [
                new Segment(Point2, Point1),
                new Segment(Point3, Point2),
                new Segment(Point1, Point3)
            ];
        }
        /// <summary>
        /// Gets the edge direction vector between points 2 and 1
        /// </summary>
        public readonly Vector3 GetEdge1()
        {
            return Vector3.Subtract(Point2, Point1);
        }
        /// <summary>
        /// Gets the edge direction vector between points 3 and 2
        /// </summary>
        public readonly Vector3 GetEdge2()
        {
            return Vector3.Subtract(Point3, Point2);
        }
        /// <summary>
        /// Gets the edge direction vector between points 1 and 3
        /// </summary>
        public readonly Vector3 GetEdge3()
        {
            return Vector3.Subtract(Point1, Point3);
        }

        /// <summary>
        /// Gets the triangle radius
        /// </summary>
        /// <remarks>From the center to the farthest vertex</remarks>
        public readonly float GetRadius()
        {
            Vector3 center = GetCenter();

            return MathF.Max(Vector3.Distance(center, Point1), MathF.Max(Vector3.Distance(center, Point2), Vector3.Distance(center, Point3)));
        }
        /// <summary>
        /// Gets the triangle area
        /// </summary>
        /// <remarks>Heron</remarks>
        public readonly float GetArea()
        {
            float a = GetEdge1().Length();
            float b = GetEdge2().Length();
            float c = GetEdge3().Length();

            float p = (a + b + c) * 0.5f;
            float z = p * (p - a) * (p - b) * (p - c);

            return MathF.Sqrt(z);
        }
        /// <summary>
        /// Gets the triangle geometric center
        /// </summary>
        public readonly Vector3 GetCenter()
        {
            return Vector3.Divide(Point1 + Point2 + Point3, 3f);
        }
        /// <summary>
        /// Gets the barycenter
        /// </summary>
        /// <param name="p">Reference point</param>
        public readonly Vector3 GetBarycenter(Vector3 p)
        {
            return CalculateBarycenter(this, p);
        }
        /// <summary>
        /// Gets the triangle bounding box
        /// </summary>
        public readonly BoundingBox GetBounds()
        {
            return BoundingBox.FromPoints([Point1, Point2, Point3]);
        }

        /// <summary>
        /// Gets a new triangle with reversed normal vector
        /// </summary>
        /// <returns>Returns a new revered normal triangle</returns>
        public readonly Triangle Reverse()
        {
            return new Triangle(Point1, Point3, Point2);
        }

        /// <inheritdoc/>
        public readonly bool Intersects(ref PickingRay ray)
        {
            var tri = this;
            return Collision.RayIntersectsTriangle(ref ray, ref tri, out _);
        }
        /// <inheritdoc/>
        public readonly bool Intersects(ref PickingRay ray, out float distance)
        {
            var tri = this;
            return Collision.RayIntersectsTriangle(ref ray, ref tri, out distance);
        }
        /// <inheritdoc/>
        public readonly bool Intersects(ref PickingRay ray, out Vector3 point, out float distance)
        {
            var tri = this;
            return Collision.RayIntersectsTriangle(ref ray, ref tri, out distance, out point);
        }

        /// <inheritdoc/>
        public static bool operator ==(Triangle left, Triangle right)
        {
            return left.Equals(ref right);
        }
        /// <inheritdoc/>
        public static bool operator !=(Triangle left, Triangle right)
        {
            return !left.Equals(ref right);
        }

        /// <inheritdoc/>
        public readonly bool Equals(Triangle other)
        {
            return Equals(ref other);
        }
        /// <inheritdoc/>
        public override readonly bool Equals(object obj)
        {
            if (obj is not Triangle)
            {
                return false;
            }

            var strongValue = (Triangle)obj;
            return Equals(ref strongValue);
        }
        /// <inheritdoc/>
        public readonly bool Equals(ref Triangle other)
        {
            return
                other.Point1.Equals(Point1) &&
                other.Point2.Equals(Point2) &&
                other.Point3.Equals(Point3);
        }

        /// <inheritdoc/>
        public override readonly int GetHashCode()
        {
            return HashCode.Combine(Point1, Point2, Point3);
        }

        /// <inheritdoc/>
        public override readonly string ToString()
        {
            return ToString(CultureInfo.CurrentCulture);
        }
        /// <inheritdoc/>
        public readonly string ToString(IFormatProvider formatProvider)
        {
            return string.Format(
                formatProvider,
                TriangleStr,
                Point1.ToString(formatProvider),
                Point2.ToString(formatProvider),
                Point3.ToString(formatProvider));
        }
        /// <inheritdoc/>
        public readonly string ToString(string format)
        {
            return ToString(format, CultureInfo.CurrentCulture);
        }
        /// <inheritdoc/>
        public readonly string ToString(string format, IFormatProvider formatProvider)
        {
            if (format == null) return ToString(formatProvider);

            return string.Format(
                formatProvider,
                TriangleStr,
                Point1.ToString(format, formatProvider),
                Point2.ToString(format, formatProvider),
                Point3.ToString(format, formatProvider));
        }
    }
}
