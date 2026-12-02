using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Steer target data
    /// </summary>
    public class SteerTarget
    {
        /// <summary>
        /// Position
        /// </summary>
        public Vector3 Position { get; set; }
        /// <summary>
        /// Straight path flag
        /// </summary>
        public StraightPathFlagTypes Flag { get; set; }
        /// <summary>
        /// Reference index
        /// </summary>
        public int Ref { get; set; }
        /// <summary>
        /// Point list
        /// </summary>
        public Vector3[] Points { get; set; }
        /// <summary>
        /// Point count
        /// </summary>
        public int PointCount { get; set; }
    }
}
