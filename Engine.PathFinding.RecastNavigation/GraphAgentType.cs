using System;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Agent description. Radius, MaxClimb and MaxSlope now live in the base
    /// <see cref="AgentType"/>, shared with every pathfinding backend.
    /// </summary>
    [Serializable]
    public class GraphAgentType : AgentType
    {
        private const string agentDefaultString = "Graph-Agent";

        /// <summary>
        /// Default agent
        /// </summary>
        public static GraphAgentType Default
        {
            get
            {
                return new GraphAgentType()
                {
                    Name = agentDefaultString,
                };
            }
        }

        /// <summary>
        /// Creates a graph agent from a generic agent type, copying its values.
        /// Returns the same instance when the agent is already a <see cref="GraphAgentType"/>.
        /// </summary>
        /// <param name="agent">Generic agent type</param>
        /// <returns>The graph agent type</returns>
        public static GraphAgentType FromAgentType(AgentType agent)
        {
            ArgumentNullException.ThrowIfNull(agent);

            return agent is GraphAgentType graphAgent
                ? graphAgent
                : new GraphAgentType
                {
                    Name = agent.Name,
                    Height = agent.Height,
                    Radius = agent.Radius,
                    MaxClimb = agent.MaxClimb,
                    MaxSlope = agent.MaxSlope,
                    PathFilter = agent.PathFilter,
                };
        }
    }
}
