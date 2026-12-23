using Engine.Mathematics;

namespace Engine.PathFinding
{
    /// <summary>
    /// Group of agents sharing a common target. Backend-agnostic consumption
    /// contract: no library-specific settings escape to callers.
    /// </summary>
    public interface IGroup
    {
        /// <summary>
        /// Gets the agent count.
        /// </summary>
        int Count { get; }

        /// <summary>
        /// Adds a new agent to the group.
        /// </summary>
        /// <param name="pos">Agent position</param>
        /// <param name="agentId">Receives the new agent id</param>
        /// <returns>True if the agent was added; false if the group is full</returns>
        bool TryAddAgent(Vector3 pos, out int agentId);
        /// <summary>
        /// Removes the agent from the group.
        /// </summary>
        /// <param name="agentId">Agent id to remove</param>
        /// <returns>True if the agent was removed</returns>
        bool RemoveAgent(int agentId);
        /// <summary>
        /// Checks whether the agent id belongs to the group.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <returns>True if the agent is in the group</returns>
        bool ContainsAgent(int agentId);

        /// <summary>
        /// Gets the target position of the group.
        /// </summary>
        /// <param name="target">Receives the group target</param>
        /// <returns>True if a move was requested; false if there is no target yet</returns>
        bool TryGetTarget(out Vector3 target);
        /// <summary>
        /// Gets a list of the agent positions in the group.
        /// </summary>
        (int Id, Vector3 Position)[] GetPositions();
        /// <summary>
        /// Gets the agent position.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="position">Receives the agent position</param>
        /// <returns>True if the agent exists</returns>
        bool TryGetPosition(int agentId, out Vector3 position);

        /// <summary>
        /// Gets the filter used by the group.
        /// </summary>
        /// <param name="i">Filter index</param>
        /// <returns>The filter used by the group.</returns>
        IGraphQueryFilter GetFilter(int i);
        /// <summary>
        /// Sets the filter for the specified index.
        /// </summary>
        /// <param name="i">The index</param>
        /// <param name="filter">The new filter</param>
        void SetFilter(int i, IGraphQueryFilter filter);

        /// <summary>
        /// Submits a new move request for all agents in the group.
        /// </summary>
        /// <param name="pos">New target</param>
        void RequestMove(Vector3 pos);
        /// <summary>
        /// Submits a new move request for the specified agent.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="pos">New target</param>
        void RequestMove(int agentId, Vector3 pos);

        /// <summary>
        /// Updates the steering and positions of all agents.
        /// </summary>
        /// <param name="gameTime">The time to update the simulation. [Limit: > 0]</param>
        void Update(IGameTime gameTime);
    }

    /// <summary>
    /// Group of agents sharing a common target and settings. Inherits the
    /// backend-agnostic <see cref="IGroup"/> members and adds typed settings updates.
    /// </summary>
    /// <typeparam name="TAgentSettings">Agent settings type</typeparam>
    public interface IGroup<in TAgentSettings> : IGroup where TAgentSettings : IGroupAgentSettings
    {
        /// <summary>
        /// Updates group settings
        /// </summary>
        /// <param name="settings">Agent settings</param>
        void UpdateSettings(TAgentSettings settings);
        /// <summary>
        /// Updates group settings
        /// </summary>
        /// <param name="id">Agent id</param>
        /// <param name="settings">Agent settings</param>
        void UpdateSettings(int id, TAgentSettings settings);
    }
}
