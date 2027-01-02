using Engine.Mathematics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.PathFinding
{
    /// <summary>
    /// Walkable scene
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="game">Game instance</param>
    public class WalkableScene(Game game) : Scene(game)
    {
        /// <summary>
        /// Navigation graph updating
        /// </summary>
        private bool navigationGraphUpdating = false;

        /// <summary>
        /// Gets the current scene geometry for navigation
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="obj">Scene object</param>
        /// <returns>Returns the primitive list</returns>
        private static T[] GetGeometryForNavigationGraph<T>(IDrawable obj) where T : IRayIntersectable
        {
            if (obj is IComposed composed)
            {
                return [.. composed
                    .GetComponents<IRayPickable<T>>()
                    .SelectMany(GetGeometryForNavigationGraph)];
            }

            if (obj is IRayPickable<T> pickable)
            {
                return GetGeometryForNavigationGraph(pickable);
            }

            return [];
        }
        /// <summary>
        /// Gets the current scene geometry for navigation
        /// </summary>
        /// <typeparam name="T">Primitive type</typeparam>
        /// <param name="pickable">Pickable object</param>
        /// <returns>Returns the primitive list</returns>
        private static T[] GetGeometryForNavigationGraph<T>(IRayPickable<T> pickable) where T : IRayIntersectable
        {
            if (pickable is ITransformable3D transformable)
            {
                transformable.Manipulator.UpdateInternals(true);
            }

            return pickable.GetGeometry(PickingMode.PathFinding);
        }
        /// <summary>
        /// Gets the new agent position when target position is walkable
        /// </summary>
        /// <param name="agent">Agent</param>
        /// <param name="position">Current position</param>
        /// <param name="newPosition">New position</param>
        /// <param name="targetPosition">Target position</param>
        /// <param name="adjustHeight">Set whether use the agent height or not when resolving the final position. Usually true when the camera sets the agent's position</param>
        /// <returns>Returns the new agent position</returns>
        private static Vector3 GetPositionWalkable(AgentType agent, Vector3 position, Vector3 newPosition, Vector3 targetPosition, bool adjustHeight)
        {
            var finalPosition = targetPosition;

            if (adjustHeight)
            {
                finalPosition.Y += agent.Height;
            }

            var moveP = newPosition - position;
            var moveV = finalPosition - position;
            if (moveV.LengthSquared() > moveP.LengthSquared())
            {
                finalPosition = position + (Vector3.Normalize(moveV) * moveP.Length());
            }

            return finalPosition;
        }
        /// <summary>
        /// Gets the new agent position when target position is not walkable
        /// </summary>
        /// <param name="agent">Agent</param>
        /// <param name="position">Previous position</param>
        /// <param name="newPosition">New position</param>
        /// <param name="targetPosition">Test position</param>
        /// <param name="adjustHeight">Set whether use the agent height or not when resolving the final position. Usually true when the camera sets the agent's position</param>
        /// <returns>Returns the new agent position</returns>
        private Vector3 GetPositionNonWalkable(AgentType agent, Vector3 position, Vector3 newPosition, Vector3 targetPosition, bool adjustHeight)
        {
            //Find nearest ground position
            Vector3 finalPosition;
            if (FindNearestGroundPosition(in targetPosition, out PickingResult<Triangle> nearestResult))
            {
                //Use nearest ground position found
                finalPosition = nearestResult.Position;
            }
            else
            {
                //Use nearest position provided by path finding graph
                finalPosition = targetPosition;
            }

            if (adjustHeight)
            {
                //Adjust height
                finalPosition.Y += agent.Height;
            }

            var moveP = newPosition - position;
            var moveV = finalPosition - position;
            if (moveV.LengthSquared() > moveP.LengthSquared())
            {
                finalPosition = position + (Vector3.Normalize(moveV) * moveP.Length());
            }

            return finalPosition;
        }

        /// <summary>
        /// Path finder
        /// </summary>
        protected PathFinderDescription PathFinderDescription { get; set; }
        /// <summary>
        /// Graph used for pathfinding
        /// </summary>
        protected IGraph NavigationGraph { get; private set; }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                NavigationGraph?.Dispose();
                NavigationGraph = null;
            }
        }

        /// <summary>
        /// Loads a navigation graph from a file
        /// </summary>
        /// <param name="fileName">File name</param>
        /// <param name="callback">Finalization callback</param>
        public void LoadNavigationGraphFromFile(string fileName, Action<bool> callback = null)
        {
            if (!File.Exists(fileName))
            {
                callback?.Invoke(false);

                return;
            }

            string hash = PathFinderDescription.GetHash();

            var graph = PathFinderDescription.Load(fileName, hash);
            if (graph == null)
            {
                callback?.Invoke(false);

                return;
            }

            SetNavigationGraph(graph, callback);
        }
        /// <summary>
        /// Loads a navigation graph from a file
        /// </summary>
        /// <param name="fileName">File name</param>
        /// <param name="callback">Finalization callback</param>
        public async Task LoadNavigationGraphFromFileAsync(string fileName, Action<bool> callback = null)
        {
            if (!File.Exists(fileName))
            {
                callback?.Invoke(false);

                return;
            }

            string hash = await PathFinderDescription.GetHashAsync(CancellationToken);

            var graph = await PathFinderDescription.LoadAsync(fileName, hash, CancellationToken);
            if (graph == null)
            {
                callback?.Invoke(false);

                return;
            }

            SetNavigationGraph(graph, callback);
        }
        /// <summary>
        /// Saves a navigation graph to a file
        /// </summary>
        /// <param name="fileName">File name</param>
        public void SaveNavigationGraphToFile(string fileName)
        {
            Game.Logger.WriteDebug(this, $"Saving graph file. {fileName}");

            PathFinderDescription.Save(fileName, NavigationGraph);
        }
        /// <summary>
        /// Saves a navigation graph to a file
        /// </summary>
        /// <param name="fileName">File name</param>
        public async Task SaveNavigationGraphToFileAsync(string fileName)
        {
            Game.Logger.WriteDebug(this, $"Saving graph file. {fileName}");

            await PathFinderDescription.SaveAsync(fileName, NavigationGraph, CancellationToken);
        }

        /// <summary>
        /// Enqueues a navigation graph update
        /// </summary>
        /// <param name="progressCallback">Progres callback</param>
        public void EnqueueNavigationGraphUpdate(Action<bool> callback = null, Action<float> progressCallback = null)
        {
            Task.Run(() =>
            {
                try
                {
                    FireUpdateNavigationGraph(callback, progressCallback);
                }
                catch (Exception ex)
                {
                    //The task is not awaited, so failures must be reported here
                    Game.Logger.WriteError(this, ex);
                }
            }, CancellationToken).ConfigureAwait(false);
        }
        /// <summary>
        /// Fires a navigation graph update
        /// </summary>
        /// <param name="callback">Finalization callback</param>
        private void FireUpdateNavigationGraph(Action<bool> callback, Action<float> progressCallback)
        {
            if (navigationGraphUpdating) return;

            navigationGraphUpdating = true;

            Task.Run(() =>
            {
                try
                {
                    UpdateNavigationGraph(callback, progressCallback);
                }
                finally
                {
                    //The updating flag must be released even on cancellation or failure
                    navigationGraphUpdating = false;
                }
            }, CancellationToken);
        }
        /// <summary>
        /// Updates the navigation graph
        /// </summary>
        /// <param name="callback">Finalization callback</param>
        /// <param name="progressCallback">Optional progress callback</param>
        public async Task UpdateNavigationGraphAsync(Action<bool> callback = null, Action<float> progressCallback = null)
        {
            if (PathFinderDescription == null)
            {
                SetNavigationGraph(null, callback);

                return;
            }

            var graph = await PathFinderDescription.BuildAsync(progressCallback, CancellationToken);

            SetNavigationGraph(graph, callback);
        }
        /// <summary>
        /// Updates the navigation graph
        /// </summary>
        /// <param name="progressCallback">Optional progress callback</param>
        /// <param name="callback">Finalization callback</param>
        public void UpdateNavigationGraph(Action<bool> callback = null, Action<float> progressCallback = null)
        {
            if (PathFinderDescription == null)
            {
                SetNavigationGraph(null, callback);

                return;
            }

            var graph = PathFinderDescription.Build(progressCallback);

            SetNavigationGraph(graph, callback);
        }
        /// <summary>
        /// Sets a navigation graph
        /// </summary>
        /// <param name="graph">Navigation graph</param>
        /// <param name="callback">Finalization callback</param>
        private void SetNavigationGraph(IGraph graph, Action<bool> callback)
        {
            NavigationGraph?.Dispose();
            NavigationGraph = null;

            if (graph == null)
            {
                callback?.Invoke(false);

                return;
            }

            NavigationGraph = graph;

            callback?.Invoke(true);
        }

        /// <summary>
        /// Gets the objects triangle list for navigation graph construction
        /// </summary>
        /// <returns>Returns a triangle list</returns>
        public virtual Triangle[] GetTrianglesForNavigationGraph()
        {
            var navComponents = Components.Get<IDrawable>(c => !c.HasOwner && c.Usage == SceneObjectUsages.Ground);

            // Deduplicate while collecting so the whole triangle list is not
            // materialized twice (two large array copies) before returning.
            var seen = new HashSet<Triangle>();
            var distinct = new List<Triangle>();

            foreach (var component in navComponents)
            {
                foreach (var triangle in GetGeometryForNavigationGraph<Triangle>(component))
                {
                    if (seen.Add(triangle))
                    {
                        distinct.Add(triangle);
                    }
                }
            }

            return [.. distinct];
        }

        /// <summary>
        /// Find path from point to point
        /// </summary>
        /// <param name="agent">Agent</param>
        /// <param name="from">Start point</param>
        /// <param name="to">End point</param>
        /// <param name="useGround">Find nearest real ground position for "from" and "to" parameters, and all path results</param>
        /// <returns>Return path if exists</returns>
        public async Task<PathFindingPath> FindPathAsync(AgentType agent, Vector3 from, Vector3 to, bool useGround = false)
        {
            if (NavigationGraph?.Initialized != true)
            {
                return null;
            }

            var (From, To) = LocatePathEndpoints(in from, in to, useGround);

            var path = await NavigationGraph.FindPathAsync(agent, From, To, CancellationToken);

            Game.Logger.WriteTrace(this, $"FindPathAsync path result: {path.Length} nodes.");

            if (path.Length <= 1)
            {
                return null;
            }

            return ComputeGroundPositions(path, useGround);
        }
        /// <summary>
        /// Find path from point to point
        /// </summary>
        /// <param name="agent">Agent</param>
        /// <param name="from">Start point</param>
        /// <param name="to">End point</param>
        /// <param name="useGround">Find nearest real ground position for "from" and "to" parameters, and all path results</param>
        /// <returns>Return path if exists</returns>
        public PathFindingPath FindPath(AgentType agent, in Vector3 from, in Vector3 to, bool useGround = false)
        {
            if (NavigationGraph?.Initialized != true)
            {
                return null;
            }

            var (From, To) = LocatePathEndpoints(in from, in to, useGround);

            var path = NavigationGraph.FindPath(agent, in From, in To);

            Game.Logger.WriteTrace(this, $"FindPath path result: {path.Length} nodes.");

            if (path.Length <= 1)
            {
                return null;
            }

            return ComputeGroundPositions(path, useGround);
        }
        /// <summary>
        /// Locates the navigation end point positions
        /// </summary>
        /// <param name="from">From position</param>
        /// <param name="to">To position</param>
        /// <param name="useGround">Find nearest real ground position for "from" and "to" parameters, and all path results</param>
        /// <returns>Returns the navigation end point positions</returns>
        private (Vector3 From, Vector3 To) LocatePathEndpoints(in Vector3 from, in Vector3 to, bool useGround)
        {
            Vector3 groundFrom = from;
            Vector3 groundTo = to;

            if (!useGround)
            {
                return (groundFrom, groundTo);
            }

            Game.Logger.WriteTrace(this, $"FindPathAsync looking for nearest ground end-point positions {from} -> {to}.");

            if (FindNearestGroundPosition(in from, out PickingResult<Triangle> rFrom))
            {
                groundFrom = rFrom.Position;
            }
            if (FindNearestGroundPosition(in to, out PickingResult<Triangle> rTo))
            {
                groundTo = rTo.Position;
            }

            Game.Logger.WriteTrace(this, $"FindPathAsync Found nearest ground end-point positions {groundFrom} -> {groundTo}.");

            return (groundFrom, groundTo);
        }
        /// <summary>
        /// Generates the path
        /// </summary>
        /// <param name="path">Path positions</param>
        /// <param name="useGround">Find nearest real ground position for "from" and "to" parameters, and all path results</param>
        /// <returns>Returns the path-finding path</returns>
        private PathFindingPath ComputeGroundPositions(Vector3[] path, bool useGround)
        {
            Vector3[] positions = [.. path];
            Vector3[] normals = Helper.CreateArray(path.Length, Vector3.Up);

            if (useGround)
            {
                Game.Logger.WriteTrace(this, "FindPath compute ground positions.");

                for (int i = 0; i < positions.Length; i++)
                {
                    if (FindNearestGroundPosition<Triangle>(in positions[i], out var r))
                    {
                        positions[i] = r.Position;
                        normals[i] = r.Primitive.Normal;
                    }
                }

                Game.Logger.WriteTrace(this, "FindPath ground positions computed.");
            }

            return new PathFindingPath(positions, normals);
        }

        /// <summary>
        /// Gets whether the specified position is walkable
        /// </summary>
        /// <param name="agent">Agent</param>
        /// <param name="position">Position</param>
        /// <param name="distanceThreshold">Distance threshold</param>
        /// <param name="nearest">Gets the nearest walkable position</param>
        /// <returns>Returns true if the specified position is walkable</returns>
        public bool IsWalkable(AgentType agent, Vector3 position, float distanceThreshold, out Vector3? nearest)
        {
            if (NavigationGraph == null)
            {
                nearest = position;

                return true;
            }

            return NavigationGraph.IsWalkable(agent, in position, distanceThreshold, out nearest);
        }
        /// <summary>
        /// Gets final position for agents walking over the ground if exists
        /// </summary>
        /// <param name="agent">Agent</param>
        /// <param name="prevPosition">Previous position</param>
        /// <param name="newPosition">New position</param>
        /// <param name="adjustHeight">Set whether use the agent height or not when resolving the final position. Usually true when the camera sets the agent's position</param>
        /// <param name="finalPosition">Returns the final position if exists</param>
        /// <returns>Returns true if final position found</returns>
        public bool Walk(AgentType agent, Vector3 prevPosition, Vector3 newPosition, bool adjustHeight, out Vector3 finalPosition)
        {
            finalPosition = prevPosition;

            if (prevPosition == newPosition)
            {
                return false;
            }

            bool found = FindAllGroundPosition<Triangle>(newPosition.X, newPosition.Z, out var results);
            if (!found)
            {
                return false;
            }

            Vector3 newFeetPosition = newPosition;

            if (adjustHeight)
            {
                float offset = agent.Height;
                newFeetPosition.Y -= offset;

                results = Array.FindAll(results, r => Vector3.Distance(r.Position, newFeetPosition) < offset);
                if (results.Length > 1) Array.Sort(results, (r1, r2) => r1.Distance.CompareTo(r2.Distance));
            }

            var positions = results.Select(r => r.Position).ToArray();
            float threshold = Vector3.Distance(prevPosition, newPosition);

            for (int i = 0; i < positions.Length; i++)
            {
                if (IsWalkable(agent, positions[i], threshold, out var nearest))
                {
                    finalPosition = GetPositionWalkable(agent, prevPosition, newPosition, positions[i], adjustHeight);

                    return true;
                }
                else if (nearest.HasValue)
                {
                    //Not walkable but nearest position found
                    finalPosition = GetPositionNonWalkable(agent, prevPosition, newPosition, nearest.Value, adjustHeight);

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Adds cylinder obstacle
        /// </summary>
        /// <param name="cylinder">Cylinder</param>
        /// <returns>Returns the obstacle Id</returns>
        public int AddObstacle(in BoundingCylinder cylinder)
        {
            return NavigationGraph?.AddObstacle(in cylinder) ?? -1;
        }
        /// <summary>
        /// Adds AABB obstacle
        /// </summary>
        /// <param name="bbox">AABB</param>
        /// <returns>Returns the obstacle Id</returns>
        public int AddObstacle(in BoundingBox bbox)
        {
            return NavigationGraph?.AddObstacle(in bbox) ?? -1;
        }
        /// <summary>
        /// Adds OBB obstacle
        /// </summary>
        /// <param name="obb">OBB</param>
        /// <returns>Returns the obstacle Id</returns>
        public int AddObstacle(in OrientedBoundingBox obb)
        {
            return NavigationGraph?.AddObstacle(in obb) ?? -1;
        }
        /// <summary>
        /// Removes obstable by id
        /// </summary>
        /// <param name="obstacle">Obstacle id</param>
        public void RemoveObstacle(int obstacle)
        {
            NavigationGraph?.RemoveObstacle(obstacle);
        }

        /// <summary>
        /// Updates the graph at position
        /// </summary>
        /// <param name="position">Position</param>
        /// <param name="callback">Updating callback</param>
        public async Task UpdateGraphAsync(Vector3 position, Action<GraphUpdateStates> callback = null)
        {
            if (PathFinderDescription == null)
            {
                return;
            }

            // Refresh source geometry
            await PathFinderDescription.RefreshAsync(CancellationToken);

            // Update navigation graph
            NavigationGraph?.UpdateAt(in position, callback);
        }
        /// <summary>
        /// Updates the graph at positions in the specified list
        /// </summary>
        /// <param name="positions">Positions list</param>
        /// <param name="callback">Updating callback</param>
        public async Task UpdateGraphAsync(Vector3[] positions, Action<GraphUpdateStates> callback = null)
        {
            if (positions == null || positions.Length == 0)
            {
                return;
            }

            if (PathFinderDescription == null)
            {
                return;
            }

            // Refresh source geometry
            await PathFinderDescription.RefreshAsync(CancellationToken);

            // Update navigation graph
            NavigationGraph?.UpdateAt(positions, callback);
        }
        /// <summary>
        /// Updates the graph at position
        /// </summary>
        /// <param name="position">Position</param>
        /// <param name="callback">Updating callback</param>
        public void UpdateGraph(in Vector3 position, Action<GraphUpdateStates> callback = null)
        {
            // Refresh source geometry
            PathFinderDescription?.Refresh();

            // Update navigation graph
            NavigationGraph?.UpdateAt(in position, callback);
        }
        /// <summary>
        /// Updates the graph at positions in the specified list
        /// </summary>
        /// <param name="positions">Positions list</param>
        /// <param name="callback">Updating callback</param>
        public void UpdateGraph(Vector3[] positions, Action<GraphUpdateStates> callback = null)
        {
            if (positions == null || positions.Length == 0)
            {
                return;
            }

            // Refresh source geometry
            PathFinderDescription?.Refresh();

            // Update navigation graph
            NavigationGraph?.UpdateAt(positions, callback);
        }

        /// <summary>
        /// Gets a random point over the ground
        /// </summary>
        /// <param name="rnd">Random instance</param>
        /// <param name="offset">Search offset</param>
        /// <param name="point">Returns a position over the ground</param>
        /// <returns>Returns true if a position were found</returns>
        public bool GetRandomPoint(Random rnd, Vector3 offset, out Vector3 point)
        {
            // Gets the complete ground bounds
            var bbox = GetBoundingBox(SceneObjectUsages.Ground);

            if (GetRandomPoint(rnd, offset, in bbox, out var p))
            {
                point = p;

                return true;
            }

            point = Vector3.Zero;

            return false;
        }
        /// <summary>
        /// Gets a random point over the ground
        /// </summary>
        /// <param name="rnd">Random instance</param>
        /// <param name="offset">Search offset</param>
        /// <param name="bbox">Bounding box</param>
        /// <param name="point">Returns a position over the ground</param>
        /// <returns>Returns true if a position were found</returns>
        public bool GetRandomPoint(Random rnd, Vector3 offset, in BoundingBox bbox, out Vector3 point)
        {
            if (bbox.Size == Vector3.Zero)
            {
                point = Vector3.Zero;

                return false;
            }

            for (int i = 0; i < 50; i++)
            {
                var v = rnd.NextVector3(bbox.Minimum, bbox.Maximum);

                if (FindTopGroundPosition(v.X, v.Z, out PickingResult<Triangle> r))
                {
                    point = r.Position + offset;

                    return true;
                }
            }

            point = Vector3.Zero;

            return false;
        }
        /// <summary>
        /// Gets a random point over the ground
        /// </summary>
        /// <param name="rnd">Random instance</param>
        /// <param name="offset">Search offset</param>
        /// <param name="bsph">Bounding sphere</param>
        /// <param name="point">Returns a position over the ground</param>
        /// <returns>Returns true if a position were found</returns>
        public bool GetRandomPoint(Random rnd, Vector3 offset, in BoundingSphere bsph, out Vector3 point)
        {
            if (MathUtils.IsZero(bsph.Radius))
            {
                point = Vector3.Zero;

                return false;
            }

            for (int i = 0; i < 50; i++)
            {
                float dist = rnd.NextSingle(0, bsph.Radius);

                var dir = new Vector3(rnd.NextSingle(-1, 1), rnd.NextSingle(-1, 1), rnd.NextSingle(-1, 1));

                var v = bsph.Center + (dist * Vector3.Normalize(dir));

                if (FindTopGroundPosition(v.X, v.Z, out PickingResult<Triangle> r))
                {
                    point = r.Position + offset;

                    return true;
                }
            }

            point = Vector3.Zero;

            return false;
        }

        /// <summary>
        /// Gets the path finder grid nodes
        /// </summary>
        /// <param name="agent">Agent</param>
        /// <returns>Returns the path finder grid nodes</returns>
        public IEnumerable<IGraphNode> GetNodes(AgentType agent)
        {
            return NavigationGraph?.GetNodes(agent) ?? [];
        }
        /// <summary>
        /// Gets the graph debug information
        /// </summary>
        /// <param name="agent">Agent</param>
        public IGraphDebug GetDebugInfo(AgentType agent)
        {
            return NavigationGraph?.GetDebugInfo(agent);
        }
    }
}
