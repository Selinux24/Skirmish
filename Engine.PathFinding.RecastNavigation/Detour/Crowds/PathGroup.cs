using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Engine.PathFinding.RecastNavigation.Detour.Crowds
{
    /// <summary>
    /// Pathfinding-only agent group. A single move request computes one route per
    /// member (formation offsets around the target are preserved) and exposes the
    /// routes to external controllers. Unlike <see cref="Crowd"/>, this group does
    /// not simulate movement: no obstacle avoidance, separation, steering or
    /// integration — whoever consumes the routes owns the movement.
    /// </summary>
    public class PathGroup : IGroup<CrowdAgentSettings>, IGroupCustom
    {
        const int MAX_ITERS_PER_UPDATE = 100;
        const int MAX_PATHQUEUE_NODES = 4096;
        const int MAX_COMMON_NODES = 512;
        const int MAX_CORNERS = 8;
        const int DT_CROWD_MAX_QUERY_FILTER_TYPE = 16;
        const float STOP_SPEED_EPSILON = 0.05f; // XZ speed below which an agent counts as stopped

        /// <summary>
        /// Per-agent route state.
        /// </summary>
        private class PathAgent
        {
            /// <summary>Agent id</summary>
            public int Id;
            /// <summary>Route corridor</summary>
            public PathCorridor Corridor;
            /// <summary>Route corners (waypoints)</summary>
            public StraightPath Corners;
            /// <summary>Agent settings</summary>
            public CrowdAgentSettings Settings;
            /// <summary>Target polygon reference</summary>
            public int TargetRef;
            /// <summary>Target position</summary>
            public Vector3 TargetPos;
            /// <summary>Path queue request reference</summary>
            public int PathqRef;
            /// <summary>A request is waiting to be fired into the path queue</summary>
            public bool RequestPending;
            /// <summary>A path result is being awaited</summary>
            public bool WaitingForPath;
            /// <summary>The agent reached its target (reported by its controller)</summary>
            public bool Arrived;
            /// <summary>Increments every time a new route is assigned</summary>
            public int RouteVersion;
            /// <summary>Last known agent position (navmesh space)</summary>
            public Vector3 Position;
            /// <summary>Position at the previous update (rest detection)</summary>
            public Vector3 PreviousPosition;
            /// <summary>Optional arrival area radius (XZ, 0 = disabled)</summary>
            public float ArriveRadius;
            /// <summary>Optional slow-down area radius (XZ, 0 = disabled)</summary>
            public float SlowDownRadius;
        }

        private readonly NavMesh navMesh;
        private readonly NavMeshQuery navquery;
        private readonly PathQueue pathQueue;
        private readonly List<IGraphQueryFilter> filters = [];
        private readonly List<PathAgent> agents = [];
        private readonly CrowdAgentSettings defaultSettings;
        private readonly Vector3 agentPlacementHalfExtents;
        private readonly int maxCrowdAgents;
        private readonly int maxPathResult;

        private int agentId = 0;
        private Vector3? target;

        /// <summary>
        /// Raised when every agent requested in the move cycle lies inside its
        /// configured arrival area (agents still waiting for their first route hold
        /// the event back). Fires once per move cycle: a new move request re-arms it.
        /// </summary>
        public event EventHandler Arrived;
        /// <summary>
        /// Raised when the move cycle completes: every requested agent has arrived
        /// and all agents are at rest. Fires once per move cycle: a new move request
        /// re-arms it.
        /// </summary>
        public event EventHandler Stopped;

        // Completion-event state (re-armed by each new move request).
        private bool arrivedNotified;
        private bool stoppedNotified;
        private bool movedSinceRequest;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="graph">Navigation graph of the group</param>
        /// <param name="settings">Group settings</param>
        public PathGroup(Graph graph, CrowdParameters settings)
        {
            ArgumentNullException.ThrowIfNull(graph);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(settings.Agent);

            navMesh = graph.CreateAgentQuery(settings.Agent)?.GetAttachedNavMesh();
            ArgumentNullException.ThrowIfNull(navMesh);

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.MaxAgents);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.MaxPathResult);

            defaultSettings = CrowdAgentSettings.FromAgent(settings.Agent);
            maxCrowdAgents = settings.MaxAgents;
            maxPathResult = settings.MaxPathResult;
            agentPlacementHalfExtents = new Vector3(settings.MaxAgentRadius * 2.0f, settings.MaxAgentRadius * 1.5f, settings.MaxAgentRadius * 2.0f);

            pathQueue = new(navMesh, maxPathResult, MAX_PATHQUEUE_NODES);
            navquery = new(navMesh, MAX_COMMON_NODES);

            for (int i = 0; i < DT_CROWD_MAX_QUERY_FILTER_TYPE; i++)
            {
                filters.Add(settings.Agent.PathFilter);
            }
        }

        /// <inheritdoc/>
        public int Count => agents.Count;

        /// <inheritdoc/>
        public bool TryAddAgent(Vector3 pos, out int agentId)
        {
            agentId = 0;

            if (agents.Count >= maxCrowdAgents)
            {
                return false;
            }

            var (poly, nP) = FindNearestPoly(pos, 0);

            var corridor = new PathCorridor();
            corridor.Init(maxPathResult);
            corridor.Reset(poly, nP);

            agents.Add(new PathAgent
            {
                Id = ++this.agentId,
                Corridor = corridor,
                Corners = new(MAX_CORNERS),
                Settings = defaultSettings,
                Arrived = true,
                Position = nP,
                PreviousPosition = nP,
            });

            agentId = this.agentId;
            return true;
        }
        /// <inheritdoc/>
        public bool RemoveAgent(int agentId)
        {
            return agents.RemoveAll(a => a.Id == agentId) > 0;
        }
        /// <inheritdoc/>
        public bool ContainsAgent(int agentId)
        {
            return agents.Any(a => a.Id == agentId);
        }

        /// <inheritdoc/>
        public bool TryGetTarget(out Vector3 targetPosition)
        {
            if (target.HasValue)
            {
                targetPosition = target.Value;
                return true;
            }

            targetPosition = default;
            return false;
        }
        /// <inheritdoc/>
        public (int Id, Vector3 Position)[] GetPositions()
        {
            return [.. agents.Select(a => (a.Id, a.Position))];
        }
        /// <inheritdoc/>
        public bool TryGetPosition(int agentId, out Vector3 position)
        {
            var agent = Find(agentId);

            if (agent == null)
            {
                position = default;
                return false;
            }

            position = agent.Position;
            return true;
        }

        /// <inheritdoc/>
        public void UpdateSettings(CrowdAgentSettings settings)
        {
            foreach (var agent in agents)
            {
                agent.Settings = settings;
            }
        }
        /// <inheritdoc/>
        public void UpdateSettings(int id, CrowdAgentSettings settings)
        {
            var agent = Find(id);
            agent?.Settings = settings;
        }

        /// <inheritdoc/>
        public IGraphQueryFilter GetFilter(int i)
        {
            return (i >= 0 && i < DT_CROWD_MAX_QUERY_FILTER_TYPE) ? filters[i] : null;
        }
        /// <inheritdoc/>
        public void SetFilter(int i, IGraphQueryFilter filter)
        {
            if (i >= 0 && i < DT_CROWD_MAX_QUERY_FILTER_TYPE)
            {
                filters[i] = filter;
            }
        }

        /// <inheritdoc/>
        public void RequestMove(Vector3 pos)
        {
            var (_, nP) = FindNearestPoly(pos, 0);

            target = nP;

            // Reproduce each agent's current offset from the group centroid around
            // the requested point: routes stay apart and the group keeps its
            // relative arrangement around the goal.
            var centroid = Vector3.Zero;
            foreach (var agent in agents)
            {
                centroid += agent.Position;
            }
            if (agents.Count > 0)
            {
                centroid /= agents.Count;
            }

            foreach (var agent in agents)
            {
                var offset = agent.Position - centroid;
                offset.Y = 0f;
                var (goalPoly, goalPos) = FindNearestPoly(nP + offset, agent.Settings.QueryFilterTypeIndex);
                RequestAgentTarget(agent, goalPoly, goalPos);
            }
        }
        /// <inheritdoc/>
        public void RequestMove(int id, Vector3 pos)
        {
            var agent = Find(id);
            if (agent == null)
            {
                return;
            }

            var (poly, nP) = FindNearestPoly(pos, agent.Settings.QueryFilterTypeIndex);
            RequestAgentTarget(agent, poly, nP);
        }

        /// <summary>
        /// Reports that the agent's controller reached its target. Updates the agent
        /// position (and corridor) so the next move request starts from the real
        /// position instead of the stale route origin.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="pos">Agent position when it arrived</param>
        public void NotifyArrived(int agentId, Vector3 pos)
        {
            var agent = Find(agentId);
            if (agent == null)
            {
                return;
            }

            agent.Arrived = true;
            agent.RequestPending = false;
            agent.WaitingForPath = false;
            agent.Position = pos;

            if (!agent.Corridor.MovePosition(navquery, GetFilter(agent.Settings.QueryFilterTypeIndex), pos))
            {
                var (poly, nP) = FindNearestPoly(pos, agent.Settings.QueryFilterTypeIndex);
                agent.Corridor.Reset(poly, nP);
                agent.Position = nP;
            }
        }

        /// <summary>
        /// Configures the optional arrival and slow-down areas of an agent. Both are
        /// XZ radii centered on the agent's route target: an agent inside its arrival
        /// area counts as arrived, and an agent inside its slow-down area should
        /// reduce speed. A radius less than or equal to zero disables that area;
        /// both areas are disabled by default.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="arriveRadius">Arrival area radius (<= 0 disables)</param>
        /// <param name="slowDownRadius">Slow-down area radius (<= 0 disables)</param>
        public void SetAreas(int agentId, float arriveRadius, float slowDownRadius)
        {
            var agent = Find(agentId);
            if (agent == null)
            {
                return;
            }

            agent.ArriveRadius = Math.Max(0f, arriveRadius);
            agent.SlowDownRadius = Math.Max(0f, slowDownRadius);
        }
        /// <summary>
        /// Gets the optional arrival and slow-down areas of an agent.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="arriveRadius">Receives the arrival area radius (0 = disabled)</param>
        /// <param name="slowDownRadius">Receives the slow-down area radius (0 = disabled)</param>
        /// <returns>True if the agent exists</returns>
        public bool TryGetAreas(int agentId, out float arriveRadius, out float slowDownRadius)
        {
            var agent = Find(agentId);

            arriveRadius = 0f;
            slowDownRadius = 0f;

            if (agent == null)
            {
                return false;
            }

            arriveRadius = agent.ArriveRadius;
            slowDownRadius = agent.SlowDownRadius;
            return true;
        }
        /// <summary>
        /// Reports the agent's current position so the area queries and the next move
        /// request use the live position instead of the stale route origin.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="pos">Current agent position</param>
        public void NotifyPosition(int agentId, Vector3 pos)
        {
            var agent = Find(agentId);
            agent?.Position = pos;
        }
        /// <summary>
        /// Checks whether the agent has an active route and lies inside its arrival
        /// area: XZ distance from its position to the route target within the
        /// configured arrival radius.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <returns>True if the agent is inside its arrival area</returns>
        public bool IsInArriveArea(int agentId)
        {
            var agent = Find(agentId);
            if (agent == null || agent.Arrived || agent.RouteVersion <= 0)
            {
                return false;
            }

            return IsInsideArea(agent, agent.ArriveRadius);
        }
        /// <summary>
        /// Checks whether the agent has an active route and lies inside its slow-down
        /// area: XZ distance from its position to the route target within the
        /// configured slow-down radius.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <returns>True if the agent is inside its slow-down area</returns>
        public bool IsInSlowDownArea(int agentId)
        {
            var agent = Find(agentId);
            if (agent == null || agent.Arrived || agent.RouteVersion <= 0)
            {
                return false;
            }

            return IsInsideArea(agent, agent.SlowDownRadius);
        }

        /// <summary>
        /// Gets the route of an agent as a controller path (start, corners and target
        /// joined into a polyline), plus the route version: consumers follow the
        /// route again whenever the version changes.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="route">Receives the route</param>
        /// <param name="version">Receives the route version</param>
        /// <returns>True if the agent has an assigned route</returns>
        public bool TryGetRoutePath(int agentId, out IControllerPath route, out int version)
        {
            route = null;
            version = 0;

            var agent = Find(agentId);
            if (agent == null || agent.RouteVersion <= 0 || agent.Arrived)
            {
                return false;
            }

            var points = new List<Vector3> { agent.Corridor.GetPos() };
            for (int i = 0; i < agent.Corners.Count; i++)
            {
                points.Add(agent.Corners.GetPathPosition(i));
            }
            points.Add(agent.Corridor.GetTarget());

            route = new SegmentPath([.. points]);
            version = agent.RouteVersion;
            return true;
        }

        /// <summary>
        /// Gets the route of an agent as a full polyline (start, corners and target),
        /// for debug drawing. The start is the point where the agent stood when the
        /// route was requested: it stays fixed and does not follow the live agent
        /// position.
        /// </summary>
        /// <param name="agentId">Agent id</param>
        /// <param name="start">Receives the route start point</param>
        /// <param name="corners">Receives the route corners</param>
        /// <param name="target">Receives the route target</param>
        /// <returns>True if the agent has an assigned route</returns>
        public bool TryGetRoute(int agentId, out Vector3 start, out StraightPath corners, out Vector3 target)
        {
            var agent = Find(agentId);

            start = default;
            corners = null;
            target = default;

            if (agent == null || agent.RouteVersion <= 0)
            {
                return false;
            }

            start = agent.Corridor.GetPos();
            corners = agent.Corners;
            target = agent.Corridor.GetTarget();
            return true;
        }

        /// <inheritdoc/>
        public bool TryGetRoute(int agentId, out Vector3 start, out IReadOnlyList<Vector3> corners, out Vector3 target)
        {
            if (TryGetRoute(agentId, out Vector3 routeStart, out StraightPath routeCorners, out Vector3 routeTarget))
            {
                start = routeStart;
                target = routeTarget;

                var points = new Vector3[routeCorners.Count];
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = routeCorners.GetPathPosition(i);
                }
                corners = points;

                return true;
            }

            start = default;
            corners = null;
            target = default;
            return false;
        }

        /// <summary>
        /// Gets a value indicating whether any agent still has a pending move request (has not reached its target).
        /// </summary>
        public bool IsMoving => agents.Any(a => !a.Arrived && a.TargetRef > 0);

        /// <inheritdoc/>
        public void Update(IGameTime gameTime)
        {
            if (agents.Count == 0)
            {
                return;
            }

            // Fire pending requests into the path queue.
            foreach (var agent in agents)
            {
                if (!agent.RequestPending)
                {
                    continue;
                }

                // Start the route from the agent's live position, not from the corridor
                // origin (the corridor position is only synced on arrival and can be stale).
                var (startPoly, startPos) = FindNearestPoly(agent.Position, agent.Settings.QueryFilterTypeIndex);
                if (startPoly <= 0)
                {
                    startPoly = agent.Corridor.GetLastPoly();
                    startPos = agent.Corridor.GetPos();
                }

                agent.PathqRef = pathQueue.Request(
                    startPoly,
                    agent.TargetRef,
                    startPos,
                    agent.TargetPos,
                    GetFilter(agent.Settings.QueryFilterTypeIndex));

                if (agent.PathqRef == PathQueue.DT_PATHQ_INVALID)
                {
                    // Queue full: keep the request pending and retry on the next update.
                    continue;
                }

                agent.RequestPending = false;
                agent.WaitingForPath = true;
            }

            // Process queued path requests.
            pathQueue.Update(MAX_ITERS_PER_UPDATE);

            // Collect route results.
            foreach (var agent in agents)
            {
                if (!agent.WaitingForPath)
                {
                    continue;
                }

                var status = pathQueue.GetRequestStatus(agent.PathqRef);

                if (status != Status.DT_SUCCESS && status != Status.DT_FAILURE)
                {
                    // Still in progress: wait, do not re-issue (the queue holds few slots).
                    continue;
                }

                agent.WaitingForPath = false;

                if (status != Status.DT_SUCCESS)
                {
                    // Path find failed: retry the request on the next update.
                    agent.RequestPending = true;
                    continue;
                }

                if (pathQueue.GetPathResult(agent.PathqRef, maxPathResult, out var result) != Status.DT_SUCCESS || result.Count <= 0)
                {
                    agent.RequestPending = true;
                    continue;
                }

                agent.Corridor.SetCorridor(agent.TargetPos, result);
                // Build the route from the agent's live position so it starts where the
                // agent actually is, not from the stale corridor origin.
                agent.Corridor.SetPosition(agent.Position);
                agent.Corners = agent.Corridor.FindCorners(navquery, MAX_CORNERS);
                agent.RouteVersion++;
                agent.Position = agent.Corridor.GetPos();
            }

            // Completion events (arrival areas and rest), once per move cycle.
            EvaluateCompletionEvents(gameTime);
        }

        /// <summary>
        /// Marks a new move request for the agent; the request fires on the next update.
        /// </summary>
        private void RequestAgentTarget(PathAgent agent, int poly, Vector3 pos)
        {
            if (poly <= 0)
            {
                return;
            }

            agent.TargetRef = poly;
            agent.TargetPos = pos;
            agent.PathqRef = PathQueue.DT_PATHQ_INVALID;
            agent.RequestPending = true;
            agent.WaitingForPath = false;
            agent.Arrived = false;

            // Re-arm the group completion events for the new move cycle.
            arrivedNotified = false;
            stoppedNotified = false;
            movedSinceRequest = false;
        }

        private static bool IsInsideArea(PathAgent agent, float radius)
        {
            if (radius <= 0f)
            {
                return false;
            }

            var toTarget = agent.Corridor.GetTarget() - agent.Position;
            toTarget.Y = 0f;
            return toTarget.Length() <= radius;
        }

        /// <summary>
        /// Fires the completion events once per move cycle: Arrived when every
        /// requested agent lies inside its configured arrival area, Stopped when the
        /// cycle completes (every requested agent has arrived) and all agents are at
        /// rest. Stillness alone never completes the cycle: an agent waiting for its
        /// route or braking to turn in place is not done.
        /// </summary>
        private void EvaluateCompletionEvents(IGameTime gameTime)
        {
            if (agents.Count == 0)
            {
                return;
            }

            float dt = gameTime.ElapsedSeconds;
            bool allStill = true;
            foreach (var agent in agents)
            {
                var delta = agent.Position - agent.PreviousPosition;
                delta.Y = 0f;
                float speed = dt > 0f ? delta.Length() / dt : 0f;
                if (speed > STOP_SPEED_EPSILON)
                {
                    allStill = false;
                    movedSinceRequest = true;
                }
                agent.PreviousPosition = agent.Position;
            }

            if (!arrivedNotified)
            {
                // Every agent requested in this cycle must have a route and lie inside
                // its arrival area; agents still waiting for their first route hold the
                // event back.
                var active = agents.Where(a => !a.Arrived && a.TargetRef > 0).ToList();
                if (active.Count > 0 && active.All(a => a.RouteVersion > 0 && IsInsideArea(a, a.ArriveRadius)))
                {
                    arrivedNotified = true;
                    Arrived?.Invoke(this, new EventArgs());
                }
            }

            // The rest event completes the cycle: every requested agent must have
            // arrived, not merely be stationary (a tank braking to turn in place or
            // waiting for its route looks still).
            bool allDone = agents.All(a => a.Arrived || a.TargetRef <= 0);

            if (!stoppedNotified && movedSinceRequest && allStill && allDone)
            {
                stoppedNotified = true;
                Stopped?.Invoke(this, new EventArgs());
            }
        }

        private PathAgent Find(int agentId)
        {
            return agents.Find(a => a.Id == agentId);
        }

        private (int poly, Vector3 position) FindNearestPoly(Vector3 pos, int filterIndex)
        {
            Status status = navquery.FindNearestPoly(pos, agentPlacementHalfExtents, GetFilter(filterIndex), out int poly, out var nP);
            if (status == Status.DT_FAILURE)
            {
                return (0, pos);
            }

            return (poly, nP);
        }
    }
}