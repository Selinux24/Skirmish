
namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Obstacle request
    /// </summary>
    /// <param name="action">Action to perform</param>
    /// <param name="nRef">Reference to the obstacle</param>
    public readonly struct ObstacleRequest(ObstacleRequestAction action, int nRef)
    {
        /// <summary>
        /// Action to perform
        /// </summary>
        public readonly ObstacleRequestAction Action = action;
        /// <summary>
        /// Reference to the obstacle
        /// </summary>
        public readonly int NRef = nRef;
    }
}
