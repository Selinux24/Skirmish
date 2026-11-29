using Engine.Mathematics;

namespace TerrainSamples.SceneNavMeshTest
{
    struct ConnectionMarker
    {
        public int Id;
        public Vector3 From;
        public Vector3 To;
        public float Radius;
        public bool BiDirectional;

        public readonly bool IntersectsRay(in Ray ray)
        {
            var up = Vector3.Up;

            var from = From;
            if (Collision.RayIntersectsCircle3D(in ray, in from, in up, Radius, out _, out _))
            {
                return true;
            }

            var to = To;
            if (Collision.RayIntersectsCircle3D(in ray, in to, in up, Radius, out _, out _))
            {
                return true;
            }

            return false;
        }
    }
}
