using Engine.Mathematics;
using System;

namespace Engine.PathFinding.AStar
{
    /// <summary>
    /// A* grid pathfinder. Grid pathfinding only: agent groups are not
    /// supported yet (the default factory implementations throw).
    /// </summary>
    public class AStarPathFinder : IPathFinder
    {
        /// <inheritdoc/>
        public string Name => "AStar";

        /// <inheritdoc/>
        public PathFinderSettings CreateSettings() => new GridGenerationSettings();
        /// <inheritdoc/>
        public PathFinderInput CreateGeometryInput(Func<Triangle[]> trianglesFunc) => new GridInput(trianglesFunc);
    }
}