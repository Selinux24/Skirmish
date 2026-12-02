using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Path point
    /// </summary>
    public readonly struct PathPoint(int reference, Vector3 position)
    {
        /// <summary>
        /// Reference
        /// </summary>
        public readonly int Reference = reference;
        /// <summary>
        /// Position
        /// </summary>
        public readonly Vector3 Position = position;

        /// <summary>
        /// Gets whether the point is valid or not
        /// </summary>
        /// <param name="nm">Navigation mesh</param>
        public readonly bool IsValid(NavMesh nm)
        {
            return !Position.IsInfinity && nm.IsValidPolyRef(Reference);
        }

        /// <inheritdoc/>
        public override readonly string ToString()
        {
            return $"{Reference} => {Position}";
        }
    }
}
