using Engine.Mathematics;
using System;

namespace Engine.PathFinding
{
    /// <summary>
    /// Pathfinding factory. Implementations live in the path finder assemblies
    /// (e.g. Engine.PathFinding.RecastNavigation) and are registered once with
    /// <see cref="GamePathFinderManager.RegisterPathFinder{T}"/>. Engine.PathFinding only
    /// transports settings: path finder-specific options stay in each library.
    /// </summary>
    public interface IPathFinder
    {
        /// <summary>
        /// Gets the path finder name used for registration and selection.
        /// </summary>
        string Name { get; }
        /// <summary>
        /// Gets a value indicating whether the path finder supports agent groups.
        /// </summary>
        bool SupportsGroups => false;

        /// <summary>
        /// Creates the settings instance of the path finder.
        /// </summary>
        /// <returns>The path finder settings</returns>
        PathFinderSettings CreateSettings();
        /// <summary>
        /// Creates the geometry input for the path finder graph builder.
        /// </summary>
        /// <param name="trianglesFunc">Returns the world triangles of the scene</param>
        /// <returns>The geometry input</returns>
        PathFinderInput CreateGeometryInput(Func<Triangle[]> trianglesFunc);

        /// <summary>
        /// Creates a managed agent group (engine-driven simulation).
        /// </summary>
        /// <param name="graph">The navigation graph</param>
        /// <param name="agent">The agent type</param>
        /// <param name="maxAgents">The maximum number of agents</param>
        /// <returns>The managed group</returns>
        IGroupManaged CreateGroupManaged(IGraph graph, AgentType agent, int maxAgents)
            => throw new NotSupportedException($"'{Name}' path finder does not support managed agent groups.");
        /// <summary>
        /// Creates a custom agent group (route-based, external movement).
        /// </summary>
        /// <param name="graph">The navigation graph</param>
        /// <param name="agent">The agent type</param>
        /// <param name="maxAgents">The maximum number of agents</param>
        /// <returns>The custom group</returns>
        IGroupCustom CreateGroupCustom(IGraph graph, AgentType agent, int maxAgents)
            => throw new NotSupportedException($"'{Name}' path finder does not support custom agent groups.");
    }
}