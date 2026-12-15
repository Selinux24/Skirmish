using Engine.Mathematics;

namespace Engine.PathFinding.AStarTests
{
    /// <summary>
    /// Shared triangle geometry used to build real grids.
    /// </summary>
    static class TestGeometry
    {
        /// <summary>
        /// A large flat ground at Y=0 spanning [-20,-20]..[60,60], split into two triangles.
        /// Downward rays from above reliably hit it.
        /// </summary>
        public static Triangle[] Ground() =>
        [
            new Triangle(new Vector3(-20, 0, -20), new Vector3(60, 0, 60), new Vector3(60, 0, -20)),
            new Triangle(new Vector3(-20, 0, -20), new Vector3(-20, 0, 60), new Vector3(60, 0, 60)),
        ];
    }
}