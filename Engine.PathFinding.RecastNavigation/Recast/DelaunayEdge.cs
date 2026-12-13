using Engine.Mathematics;

namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Delaunay edge
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="point0">First point index</param>
    /// <param name="point1">Second point index</param>
    /// <param name="face0">First face index</param>
    /// <param name="face1">Second face index</param>
    class DelaunayEdge(int point0, int point1, int face0, int face1)
    {
        /// <summary>
        /// First point index
        /// </summary>
        public int Point0 { get; set; } = point0;
        /// <summary>
        /// Second point index
        /// </summary>
        public int Point1 { get; set; } = point1;
        /// <summary>
        /// First face index (triangle)
        /// </summary>
        public int Face0 { get; set; } = face0;
        /// <summary>
        /// Second face index (triangle)
        /// </summary>
        public int Face1 { get; set; } = face1;

        /// <summary>
        /// Updates the left face
        /// </summary>
        /// <param name="s">S point index</param>
        /// <param name="t">T point index</param>
        /// <param name="f">New face index</param>
        public void UpdateLeftFace(int s, int t, int f)
        {
            if (Point0 == s && Point1 == t && Face0 == DelaunayHull.EV_UNDEF)
            {
                Face0 = f;
            }
            else if (Point1 == s && Point0 == t && Face1 == DelaunayHull.EV_UNDEF)
            {
                Face1 = f;
            }
        }
        /// <summary>
        /// Updates the specified triangle collection
        /// </summary>
        /// <param name="tris">Triangle collection</param>
        public void UpdateTris(Vector3I[] tris)
        {
            if (Face1 >= 0)
            {
                // Left face
                var t = tris[Face1];
                if (t.X == -1)
                {
                    t.X = Point0;
                    t.Y = Point1;
                }
                else if (t.X == Point1)
                {
                    t.Z = Point0;
                }
                else if (t.Y == Point0)
                {
                    t.Z = Point1;
                }
                tris[Face1] = t;
            }

            if (Face0 >= 0)
            {
                // Right
                var t = tris[Face0];
                if (t.X == -1)
                {
                    t.X = Point1;
                    t.Y = Point0;
                }
                else if (t.X == Point0)
                {
                    t.Z = Point1;
                }
                else if (t.Y == Point1)
                {
                    t.Z = Point0;
                }
                tris[Face0] = t;
            }
        }
        /// <summary>
        /// Gets whether the specified point is the same than the current instance
        /// </summary>
        /// <param name="s">S point index</param>
        /// <param name="t">T point index</param>
        public bool IsSameEdge(int s, int t)
        {
            if ((Point0 == s && Point1 == t) || (Point0 == t && Point1 == s))
            {
                return true;
            }

            return false;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            string f0 = Face0 switch
            {
                DelaunayHull.EV_HULL => "hull",
                DelaunayHull.EV_UNDEF => "undefined",
                _ => $"{Face0}",
            };

            string f1 = Face1 switch
            {
                DelaunayHull.EV_UNDEF => "undefined",
                _ => $"{Face1}",
            };

            return $"Point0={Point0}; Point1={Point1}; Face0={f0}; Face1={f1}";
        }
    }
}
