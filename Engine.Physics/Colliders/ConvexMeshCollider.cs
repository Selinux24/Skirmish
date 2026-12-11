using Engine.Mathematics;
using System;
using System.Collections.Generic;

namespace Engine.Physics.Colliders
{
    /// <summary>
    /// Convex mesh collider
    /// </summary>
    public class ConvexMeshCollider : Collider
    {
        /// <summary>
        /// Triangle list
        /// </summary>
        private readonly Triangle[] triangles;
        /// <summary>
        /// Vertex list
        /// </summary>
        private readonly Vector3[] vertices;
        /// <summary>
        /// Offset from the authored geometry origin to the volume center of mass
        /// </summary>
        private readonly Vector3 centerOfMass;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="triangles">Triangle list</param>
        public ConvexMeshCollider(Triangle[] triangles) : base()
        {
            ArgumentNullException.ThrowIfNull(triangles);
            if (triangles.Length == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(triangles), $"{nameof(ConvexMeshCollider)} must have one triangle at least.");
            }

            this.triangles = Helper.Distinct(triangles);

            List<Vector3> vertList = [];
            Array.ForEach(this.triangles, t => vertList.AddRange(t.GetVertices()));

            vertices = new Vector3[vertList.Count];
            vertList.CopyTo(vertices);

            vertices = Helper.Distinct(vertices);

            //A rigid body rotates around its position, which is also its center of mass, so the mesh
            //must be centered at the local origin. An offset mesh would produce huge contact torques
            //and unstable dynamics. Recenter by the volume center of mass when the mesh encloses a
            //volume, falling back to the average of the vertices for open meshes. The vertex average
            //is biased towards densely tessellated regions (e.g., the base of a cone), which would
            //place the center of mass in physically wrong positions
            var centroid = ComputeCenterOfMass(this.triangles, vertices);
            centerOfMass = centroid;

            if (centroid.LengthSquared() > MathUtils.ZeroTolerance)
            {
                for (int i = 0; i < triangles.Length; i++)
                {
                    var t = triangles[i];
                    t.Point1 = t.Point1 - centroid;
                    t.Point2 = t.Point2 - centroid;
                    t.Point3 = t.Point3 - centroid;
                    triangles[i] = t;
                }

                for (int i = 0; i < vertices.Length; i++)
                {
                    vertices[i] = vertices[i] - centroid;
                }
            }

            boundingBox = BoundingBox.FromPoints(vertices);
            boundingSphere = BoundingSphere.FromPoints(vertices);
            orientedBoundingBox = new OrientedBoundingBox(boundingBox);
        }

        /// <summary>
        /// Computes the center of mass of the mesh
        /// </summary>
        /// <param name="triangles">Triangle list of a closed mesh</param>
        /// <param name="vertices">Vertex list</param>
        /// <remarks>
        /// The enclosed volume is decomposed into signed tetrahedra from the average of the vertices,
        /// which acts as an interior reference point for convex meshes. The signed volumes cancel the
        /// triangle winding order. If the enclosed volume is negligible (open mesh), the average of the
        /// vertices is returned instead
        /// </remarks>
        private static Vector3 ComputeCenterOfMass(Triangle[] triangles, Vector3[] vertices)
        {
            var reference = Vector3.Zero;
            for (int i = 0; i < vertices.Length; i++)
            {
                reference = reference + vertices[i];
            }
            reference = reference / vertices.Length;

            float volume = 0f;
            var moment = Vector3.Zero;
            foreach (var t in triangles)
            {
                var e1 = t.Point1 - reference;
                var e2 = t.Point2 - reference;
                var e3 = t.Point3 - reference;

                //Signed volume of the tetrahedron (reference, Point1, Point2, Point3)
                float tetraVolume = Vector3.Dot(e1, Vector3.Cross(e2, e3)) / 6f;
                volume += tetraVolume;

                //The centroid of a tetrahedron is the average of its four vertices
                var tetraCentroid = reference + t.Point1 + t.Point2 + t.Point3;
                moment = moment + tetraCentroid * tetraVolume;
            }

            if (MathF.Abs(volume) <= MathUtils.ZeroTolerance)
            {
                //Open mesh: no enclosed volume, fall back to the vertex average
                return reference;
            }

            return moment / (volume * 4f);
        }

        /// <inheritdoc/>
        public override Vector3 CenterOfMass => centerOfMass;

        /// <summary>
        /// Gets the triangle list
        /// </summary>
        /// <param name="transform">Use rigid body transform matrix</param>
        public Triangle[] GetTriangles(bool transform = false)
        {
            if (!transform || !HasTransform)
            {
                return triangles;
            }

            return Triangle.Transform(triangles, RigidBody.Transform);
        }
        /// <summary>
        /// Gets the vertex list
        /// </summary>
        /// <param name="transform">Use rigid body transform matrix</param>
        public Vector3[] GetVertices(bool transform = false)
        {
            if (!transform || !HasTransform)
            {
                return vertices;
            }

            var trn = RigidBody.Transform;
            var verts = new Vector3[vertices.Length];
            Vector3.TransformCoordinate(vertices, in trn, verts);
            return verts;
        }

        /// <inheritdoc/>
        public override Vector3 Support(in Vector3 dir)
        {
            //find support in model space
            var dirToModel = DirToModel(dir, RotationScaleInverse);

            Vector3 furthest_point = vertices[0];
            float max_dot = Vector3.Dot(furthest_point, dirToModel);

            for (int i = 1; i < vertices.Length; i++)
            {
                Vector3 v = vertices[i];
                float d = Vector3.Dot(v, dirToModel);
                if (d > max_dot)
                {
                    max_dot = d;
                    furthest_point = v;
                }
            }

            //convert support to world space
            return PointToWorld(furthest_point, RotationScale, Position);
        }
    }
}
