using System.Collections.Generic;

namespace Engine.PathFinding
{
    /// <summary>
    /// Group manager for backend-agnostic groups.
    /// </summary>
    public class GroupManager
    {
        /// <summary>
        /// Group list
        /// </summary>
        private readonly List<IGroup> groups = [];

        /// <summary>
        /// Adds a new group
        /// </summary>
        /// <param name="group">Group</param>
        public void Add(IGroup group)
        {
            groups.Add(group);
        }
        /// <summary>
        /// Removes a group
        /// </summary>
        /// <param name="group">Group</param>
        /// <returns>True if the group was removed</returns>
        public bool Remove(IGroup group)
        {
            return groups.RemoveAll(g => ReferenceEquals(g, group)) > 0;
        }
        /// <summary>
        /// Updates state
        /// </summary>
        /// <param name="gameTime">Game time</param>
        public void Update(IGameTime gameTime)
        {
            foreach (var group in groups)
            {
                group.Update(gameTime);
            }
        }
    }

    /// <summary>
    /// Group manager
    /// </summary>
    /// <typeparam name="TAgentSettings">Agent settings type</typeparam>
    public class GroupManager<TAgentSettings>()
        where TAgentSettings : IGroupAgentSettings
    {
        /// <summary>
        /// Group list
        /// </summary>
        private readonly List<IGroup<TAgentSettings>> groups = [];

        /// <summary>
        /// Adds a new group
        /// </summary>
        /// <param name="group">Group</param>
        public void Add<TGroup>(TGroup group) where TGroup : IGroup<TAgentSettings>
        {
            groups.Add(group);
        }
        /// <summary>
        /// Removes a group
        /// </summary>
        /// <param name="group">Group</param>
        /// <returns>True if the group was removed</returns>
        public bool Remove<TGroup>(TGroup group) where TGroup : IGroup<TAgentSettings>
        {
            return groups.RemoveAll(g => ReferenceEquals(g, group)) > 0;
        }
        /// <summary>
        /// Updates state
        /// </summary>
        /// <param name="gameTime">Game time</param>
        public void Update(IGameTime gameTime)
        {
            foreach (var group in groups)
            {
                group.Update(gameTime);
            }
        }
    }
}
