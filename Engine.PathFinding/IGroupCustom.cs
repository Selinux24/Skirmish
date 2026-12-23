using Engine.Mathematics;
using System;
using System.Collections.Generic;

namespace Engine.PathFinding
{
    /// <summary>
    /// Agent group with custom movement: the group computes routes (with optional
    /// arrival/slow-down areas and completion events) and external controllers own
    /// the movement. Backend-agnostic: routes are exposed as plain point lists.
    /// </summary>
    public interface IGroupCustom : IGroup
    {
        /// <summary>
        /// Gets a value indicating whether any agent still has a pending move request.
        /// </summary>
        bool IsMoving { get; }

        /// <summary>
        /// Raised when all agents are inside their arrival areas (when areas are defined).
        /// </summary>
        event EventHandler Arrived;
        /// <summary>
        /// Raised when all agents are stopped.
        /// </summary>
        event EventHandler Stopped;

        /// <summary>
        /// Sets the arrival and slow-down areas of an agent.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="arriveRadius">Arrival radius</param>
        /// <param name="slowDownRadius">Slow-down radius</param>
        void SetAreas(int agentId, float arriveRadius, float slowDownRadius);
        /// <summary>
        /// Gets the arrival and slow-down areas of an agent.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="arriveRadius">Receives the arrival radius</param>
        /// <param name="slowDownRadius">Receives the slow-down radius</param>
        /// <returns>True if the agent has areas defined</returns>
        bool TryGetAreas(int agentId, out float arriveRadius, out float slowDownRadius);

        /// <summary>
        /// Notifies the group that the external controller reached the agent target.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="pos">Reached position</param>
        void NotifyArrived(int agentId, Vector3 pos);
        /// <summary>
        /// Notifies the group of the current position of an agent.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="pos">Current position</param>
        void NotifyPosition(int agentId, Vector3 pos);

        /// <summary>
        /// Gets the route of an agent as a path, with a version that changes on every
        /// new move request.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="route">Receives the route</param>
        /// <param name="version">Receives the route version</param>
        /// <returns>True if the agent has an assigned route</returns>
        bool TryGetRoutePath(int agentId, out IControllerPath route, out int version);
        /// <summary>
        /// Gets the route of an agent as start, corners and target, for debug drawing.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="start">Receives the route start point</param>
        /// <param name="corners">Receives the route corners</param>
        /// <param name="target">Receives the route target</param>
        /// <returns>True if the agent has an assigned route</returns>
        bool TryGetRoute(int agentId, out Vector3 start, out IReadOnlyList<Vector3> corners, out Vector3 target);
    }
}