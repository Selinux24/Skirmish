using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using System;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Recast navigation pathfinder: navmesh graphs with crowd and
    /// route-based agent groups.
    /// </summary>
    public class RecastNavigationPathFinder : IPathFinder
    {
        /// <inheritdoc/>
        public string Name => "Recast";
        /// <inheritdoc/>
        public bool SupportsGroups => true;

        /// <inheritdoc/>
        public PathFinderSettings CreateSettings() => BuildSettings.CreateDefault();
        /// <inheritdoc/>
        public PathFinderInput CreateGeometryInput(Func<Triangle[]> trianglesFunc) => new InputGeometry(trianglesFunc);

        /// <inheritdoc/>
        public IGroupManaged CreateGroupManaged(IGraph graph, AgentType agent, int maxAgents)
            => new Crowd(ToGraph(graph), new CrowdParameters(GraphAgentType.FromAgentType(agent), maxAgents));
        /// <inheritdoc/>
        public IGroupCustom CreateGroupCustom(IGraph graph, AgentType agent, int maxAgents)
            => new PathGroup(ToGraph(graph), new CrowdParameters(GraphAgentType.FromAgentType(agent), maxAgents));

        private static Graph ToGraph(IGraph graph)
        {
            ArgumentNullException.ThrowIfNull(graph);

            return graph as Graph ?? throw new ArgumentException($"Bad navigation mesh graph type: {graph}", nameof(graph));
        }
    }
}