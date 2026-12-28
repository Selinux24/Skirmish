using Engine.Mathematics;

namespace Engine.Vision
{
    /// <summary>
    /// Ray cast result against occluders and terrain
    /// </summary>
    public readonly struct VisionRayHit(bool hit, float distance, Vector3 position, bool terrain)
    {
        /// <summary>
        /// Whether the ray hit something
        /// </summary>
        public readonly bool Hit = hit;
        /// <summary>
        /// Distance from the ray origin to the hit
        /// </summary>
        public readonly float Distance = distance;
        /// <summary>
        /// Hit position
        /// </summary>
        public readonly Vector3 Position = position;
        /// <summary>
        /// Whether the hit is the terrain
        /// </summary>
        public readonly bool Terrain = terrain;
    }
}
