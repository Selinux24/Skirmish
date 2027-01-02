using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.PathFindingTests
{
    /// <summary>
    /// Concrete agent type used by tests
    /// </summary>
    sealed class TestAgentType : AgentType
    {
    }

    /// <summary>
    /// Concrete path finder settings used by tests
    /// </summary>
    sealed class TestSettings : PathFinderSettings
    {
    }

    /// <summary>
    /// Concrete path finder input used by tests
    /// </summary>
    sealed class TestPathFinderInput(Func<Triangle[]> fnc = null) : PathFinderInput(fnc)
    {
        /// <summary> Graph returned by create/load methods </summary>
        public IGraph Graph = null;
        /// <summary> Hash returned by hash methods </summary>
        public string Hash = "hash";
        /// <summary> Last settings received </summary>
        public PathFinderSettings LastSettings { get; private set; }
        /// <summary> Last progress callback received </summary>
        public Action<float> ProgressCallback { get; private set; }
        /// <summary> Counts of calls </summary>
        public int CreateGraphCalls { get; private set; }
        public int CreateGraphAsyncCalls { get; private set; }
        public int RefreshCalls { get; private set; }
        public int RefreshAsyncCalls { get; private set; }
        public int GetHashCalls { get; private set; }
        public int GetHashAsyncCalls { get; private set; }
        public int LoadCalls { get; private set; }
        public int LoadAsyncCalls { get; private set; }
        public int SaveCalls { get; private set; }
        public int SaveAsyncCalls { get; private set; }
        /// <summary> Last saved file name </summary>
        public string SavedFile { get; private set; }
        /// <summary> Last loaded file name </summary>
        public string LoadedFile { get; private set; }
        /// <summary> Last cancellation token received by any async method </summary>
        public CancellationToken LastCancellationToken { get; private set; }

        /// <inheritdoc/>
        public override IGraph CreateGraph(PathFinderSettings settings, AgentType[] agentTypes, Action<float> progressCallback = null)
        {
            CreateGraphCalls++;
            LastSettings = settings;
            ProgressCallback = progressCallback;

            return Graph;
        }
        /// <inheritdoc/>
        public override Task<IGraph> CreateGraphAsync(PathFinderSettings settings, AgentType[] agentTypes, CancellationToken cancellationToken)
        {
            CreateGraphAsyncCalls++;
            LastSettings = settings;
            LastCancellationToken = cancellationToken;
            ProgressCallback = null;

            return Task.FromResult(Graph);
        }
        /// <inheritdoc/>
        public override Task<IGraph> CreateGraphAsync(PathFinderSettings settings, AgentType[] agentTypes, Action<float> progressCallback, CancellationToken cancellationToken)
        {
            CreateGraphAsyncCalls++;
            LastSettings = settings;
            LastCancellationToken = cancellationToken;
            ProgressCallback = progressCallback;

            return Task.FromResult(Graph);
        }
        /// <inheritdoc/>
        public override void Refresh(PathFinderSettings settings)
        {
            RefreshCalls++;
            LastSettings = settings;
        }
        /// <inheritdoc/>
        public override Task RefreshAsync(PathFinderSettings settings, CancellationToken cancellationToken)
        {
            RefreshAsyncCalls++;
            LastSettings = settings;
            LastCancellationToken = cancellationToken;

            return Task.CompletedTask;
        }
        /// <inheritdoc/>
        public override string GetHash(PathFinderSettings settings)
        {
            GetHashCalls++;
            LastSettings = settings;

            return Hash;
        }
        /// <inheritdoc/>
        public override Task<string> GetHashAsync(PathFinderSettings settings, CancellationToken cancellationToken)
        {
            GetHashAsyncCalls++;
            LastSettings = settings;
            LastCancellationToken = cancellationToken;

            return Task.FromResult(Hash);
        }
        /// <inheritdoc/>
        public override IGraph Load(string fileName, string hash = null)
        {
            LoadCalls++;
            LoadedFile = fileName;

            return Graph;
        }
        /// <inheritdoc/>
        public override Task<IGraph> LoadAsync(string fileName, CancellationToken cancellationToken)
        {
            LoadAsyncCalls++;
            LoadedFile = fileName;
            LastCancellationToken = cancellationToken;

            return Task.FromResult(Graph);
        }
        /// <inheritdoc/>
        public override Task<IGraph> LoadAsync(string fileName, string hash, CancellationToken cancellationToken)
        {
            LoadAsyncCalls++;
            LoadedFile = fileName;
            LastCancellationToken = cancellationToken;

            return Task.FromResult(Graph);
        }
        /// <inheritdoc/>
        public override void Save(string fileName, IGraph graph)
        {
            SaveCalls++;
            SavedFile = fileName;
        }
        /// <inheritdoc/>
        public override Task SaveAsync(string fileName, IGraph graph, CancellationToken cancellationToken)
        {
            SaveAsyncCalls++;
            SavedFile = fileName;
            LastCancellationToken = cancellationToken;

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Test area flag enum
    /// </summary>
    enum TestAreaFlag
    {
        None = 0,
        Walkable = 1,
        Blocked = 2,
    }

    /// <summary>
    /// Test area type enum
    /// </summary>
    enum TestAreaType
    {
        None = 0,
        Ground = 1,
        Water = 2,
    }

    /// <summary>
    /// Test action enum
    /// </summary>
    enum TestAction
    {
        None = 0,
        Move = 1,
    }

    /// <summary>
    /// Fake navigation graph
    /// </summary>
    sealed class FakeGraph : IGraph
    {
        /// <summary> Configures FindPath results </summary>
        public Func<AgentType, Vector3, Vector3, Vector3[]> PathResolver = (_, _, _) => [];
        /// <summary> Configures IsWalkable results </summary>
        public Func<AgentType, Vector3, float, bool> WalkableResolver = (_, _, _) => false;
        /// <summary> Configures nearest walkable position </summary>
        public Func<AgentType, Vector3, float, Vector3?> NearestResolver = (_, _, _) => null;
        /// <summary> Configures random point results </summary>
        public Func<AgentType, Vector3?> RandomPointResolver = (_) => null;
        /// <summary> Configures random point around circle results </summary>
        public Func<AgentType, Vector3, float, Vector3?> RandomAroundResolver = (_, _, _) => null;
        /// <summary> Node list returned by GetNodes </summary>
        public IGraphNode[] Nodes = [];
        /// <summary> Debug info returned by GetDebugInfo </summary>
        public IGraphDebug Debug = null;

        /// <inheritdoc/>
        public bool Initialized { get; set; } = true;
        /// <inheritdoc/>
        public bool EnableDebug { get; set; } = false;
        /// <summary> Gets whether the graph was disposed </summary>
        public bool Disposed { get; private set; }
        /// <summary> Counts of UpdateAt calls </summary>
        public int UpdateAtCalls { get; private set; }
        /// <summary> Counts of CreateAt calls </summary>
        public int CreateAtCalls { get; private set; }
        /// <summary> Last cancellation token received by FindPathAsync </summary>
        public CancellationToken LastCancellationToken { get; private set; }
        /// <summary> Counts of RemoveAt calls </summary>
        public int RemoveAtCalls { get; private set; }
        /// <summary> Counts of obstacle calls </summary>
        public int ObstacleCalls { get; private set; }
        /// <summary> Counts of RemoveObstacle calls </summary>
        public int RemoveObstacleCalls { get; private set; }
        /// <summary> Last callback received by graph update methods </summary>
        public Action<GraphUpdateStates> LastCallback { get; private set; }

        /// <inheritdoc/>
        public Vector3? FindRandomPoint(AgentType agent)
        {
            return RandomPointResolver(agent);
        }
        /// <inheritdoc/>
        public Vector3? FindRandomPoint(AgentType agent, in Vector3 position, float radius)
        {
            return RandomAroundResolver(agent, position, radius);
        }
        /// <inheritdoc/>
        public IGraphNode[] GetNodes(AgentType agent)
        {
            return Nodes;
        }
        /// <inheritdoc/>
        public T[] GetNodes<T>(AgentType agent) where T : IGraphNode
        {
            return [];
        }
        /// <inheritdoc/>
        public IGraphNode FindNode(AgentType agent, in Vector3 point)
        {
            return null;
        }
        /// <inheritdoc/>
        public T FindNode<T>(AgentType agent, in Vector3 point) where T : IGraphNode
        {
            return default;
        }
        /// <inheritdoc/>
        public Vector3[] FindPath(AgentType agent, in Vector3 from, in Vector3 to)
        {
            return PathResolver(agent, from, to);
        }
        /// <inheritdoc/>
        public Task<Vector3[]> FindPathAsync(AgentType agent, Vector3 from, Vector3 to, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;

            return Task.FromResult(PathResolver(agent, from, to));
        }
        /// <inheritdoc/>
        public bool IsWalkable(AgentType agent, in Vector3 position, float distanceThreshold)
        {
            return WalkableResolver(agent, position, distanceThreshold);
        }
        /// <inheritdoc/>
        public bool IsWalkable(AgentType agent, in Vector3 position, float distanceThreshold, out Vector3? nearest)
        {
            nearest = NearestResolver(agent, position, distanceThreshold);

            return WalkableResolver(agent, position, distanceThreshold);
        }
        /// <inheritdoc/>
        public void CreateAt(in Vector3 position, Action<GraphUpdateStates> callback = null)
        {
            CreateAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public void CreateAt(in BoundingBox bbox, Action<GraphUpdateStates> callback = null)
        {
            CreateAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public void CreateAt(Vector3[] positions, Action<GraphUpdateStates> callback = null)
        {
            CreateAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public void UpdateAt(in Vector3 position, Action<GraphUpdateStates> callback = null)
        {
            UpdateAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public void UpdateAt(in BoundingBox bbox, Action<GraphUpdateStates> callback = null)
        {
            UpdateAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public void UpdateAt(Vector3[] positions, Action<GraphUpdateStates> callback = null)
        {
            UpdateAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public void RemoveAt(in Vector3 position, Action<GraphUpdateStates> callback = null)
        {
            RemoveAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public void RemoveAt(in BoundingBox bbox, Action<GraphUpdateStates> callback = null)
        {
            RemoveAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public void RemoveAt(Vector3[] positions, Action<GraphUpdateStates> callback = null)
        {
            RemoveAtCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public int AddObstacle(in BoundingCylinder cylinder)
        {
            ObstacleCalls++;

            return 1;
        }
        /// <inheritdoc/>
        public int AddObstacle(in BoundingBox bbox)
        {
            ObstacleCalls++;

            return 2;
        }
        /// <inheritdoc/>
        public int AddObstacle(in OrientedBoundingBox obb)
        {
            ObstacleCalls++;

            return 3;
        }
        /// <inheritdoc/>
        public void RemoveObstacle(int obstacleId)
        {
            RemoveObstacleCalls++;
        }
        /// <inheritdoc/>
        public void UpdateObstacles(Action<GraphUpdateStates> callback = null)
        {
            ObstacleCalls++;
            LastCallback = callback;
            callback?.Invoke(GraphUpdateStates.Updated);
        }
        /// <inheritdoc/>
        public IGraphDebug GetDebugInfo(AgentType agent)
        {
            return Debug;
        }
        /// <inheritdoc/>
        public void Dispose()
        {
            Disposed = true;
        }
    }

    /// <summary>
    /// Fake ground scene object, a flat ground plane over the XZ range [-10, 10] at Y = 0
    /// </summary>
    sealed class FakeGround(Scene scene, string id) : ISceneObject, IDrawable, IRayPickable<Triangle>
    {
        /// <summary> Ground plane half extent </summary>
        const float Extent = 10f;

        readonly Scene scene = scene;
        readonly Triangle[] tris =
        [
            new Triangle(new Vector3(-Extent, 0f, -Extent), new Vector3(Extent, 0f, -Extent), new Vector3(Extent, 0f, Extent)),
            new Triangle(new Vector3(-Extent, 0f, -Extent), new Vector3(Extent, 0f, Extent), new Vector3(-Extent, 0f, Extent)),
        ];

        /// <inheritdoc/>
        public string Id { get; } = id;
        /// <inheritdoc/>
        public string Name { get; set; } = "Fake ground";
        /// <inheritdoc/>
        public bool Active { get; set; } = true;
        /// <inheritdoc/>
        public Scene Scene => scene;
        /// <inheritdoc/>
        public SceneObjectUsages Usage { get; set; } = SceneObjectUsages.Ground;
        /// <inheritdoc/>
        public int ProcessingLayer { get; set; } = 0;
        /// <inheritdoc/>
        public int VisionLayers { get; set; }
        /// <inheritdoc/>
        public bool HasOwner => false;
        /// <inheritdoc/>
        public ISceneObject Owner { get; set; } = null;

        /// <inheritdoc/>
        public bool Visible { get; set; } = true;
        /// <inheritdoc/>
        public bool ReorderRequested { get; set; }
        /// <inheritdoc/>
        public ShadowCastingAlgorihtms CastShadow => default;
        /// <inheritdoc/>
        public bool DeferredEnabled => false;
        /// <inheritdoc/>
        public bool DepthEnabled => false;
        /// <inheritdoc/>
        public BlendModes BlendMode => BlendModes.Opaque;
        /// <inheritdoc/>
        public uint InstanceCount => (uint)tris.Length;
        /// <inheritdoc/>
        public bool DrawShadows(DrawContextShadows context)
        {
            return false;
        }
        /// <inheritdoc/>
        public bool Draw(DrawContext context)
        {
            return false;
        }

        /// <inheritdoc/>
        public PickingHullTypes PickingHull { get; set; } = PickingHullTypes.Default;
        /// <inheritdoc/>
        public PickingHullTypes PathFindingHull { get; set; } = PickingHullTypes.Default;
        /// <inheritdoc/>
        public Triangle[] GetGeometry(PickingMode geometryType, bool refresh = false)
        {
            return tris;
        }
        /// <inheritdoc/>
        public Triangle[] GetGeometry(bool refresh = false)
        {
            return tris;
        }
        /// <inheritdoc/>
        public Vector3[] GetPoints(bool refresh = false)
        {
            return [.. tris.SelectMany(t => t.GetVertices())];
        }
        /// <inheritdoc/>
        public BoundingSphere GetBoundingSphere(bool refresh = false)
        {
            return BoundingSphere.FromPoints(GetPoints());
        }
        /// <inheritdoc/>
        public BoundingBox GetBoundingBox(bool refresh = false)
        {
            return GeometryUtil.CreateBoundingBox(tris);
        }
        /// <inheritdoc/>
        public OrientedBoundingBox GetOrientedBoundingBox(bool refresh = false)
        {
            return default;
        }
        /// <inheritdoc/>
        public bool PickNearest(in PickingRay ray, out PickingResult<Triangle> result)
        {
            PickAll(ray, out var results);
            result = results.OrderBy(r => r.Distance).FirstOrDefault();

            return result.Distance < float.MaxValue;
        }
        /// <inheritdoc/>
        public bool PickFirst(in PickingRay ray, out PickingResult<Triangle> result)
        {
            PickAll(ray, out var results);
            result = results.FirstOrDefault();

            return result.Distance < float.MaxValue;
        }
        /// <inheritdoc/>
        public bool PickAll(in PickingRay ray, out PickingResult<Triangle>[] results)
        {
            List<PickingResult<Triangle>> list = [];
            Vector3 p = ray.Position;

            if (MathF.Abs(p.X) <= Extent && MathF.Abs(p.Z) <= Extent)
            {
                foreach (var t in tris)
                {
                    list.Add(new PickingResult<Triangle>(new Vector3(p.X, 0f, p.Z), MathF.Abs(p.Y), t));
                }
            }

            results = [.. list];

            return results.Length > 0;
        }
    }

    /// <summary>
    /// Walkable scene exposing protected members for tests
    /// </summary>
    sealed class TestWalkableScene(Game game) : WalkableScene(game)
    {
        /// <summary> Exposes the protected path finder description </summary>
        public PathFinderDescription Description
        {
            get => PathFinderDescription;
            set => PathFinderDescription = value;
        }
    }

    /// <summary>
    /// Fake agent settings for groups
    /// </summary>
    sealed class FakeAgentSettings : IGroupAgentSettings
    {
        /// <inheritdoc/>
        public float MaxAcceleration { get; set; } = 5f;
        /// <inheritdoc/>
        public float MaxSpeed { get; set; } = 3f;
        /// <inheritdoc/>
        public bool ObstacleAvoidance { get; set; } = true;
        /// <inheritdoc/>
        public int AvoidanceQuality { get; set; } = 2;
        /// <inheritdoc/>
        public bool Separation { get; set; } = true;
        /// <inheritdoc/>
        public float SeparationWeight { get; set; } = 1f;
    }

    /// <summary>
    /// Fake group used by GroupManager tests
    /// </summary>
    sealed class FakeGroup : IGroup<FakeAgentSettings>
    {
        /// <summary> Counts of Update calls </summary>
        public int UpdateCalls { get; private set; }
        /// <summary> Last game time received </summary>
        public IGameTime LastGameTime { get; private set; }
        /// <summary> Counts of settings updates </summary>
        public int SettingsCalls { get; private set; }
        /// <summary> Counts of move requests </summary>
        public int MoveCalls { get; private set; }
        /// <summary> Agents added </summary>
        public int AddedAgents { get; private set; }
        /// <summary> Filters list </summary>
        readonly List<IGraphQueryFilter> filters = [];

        /// <inheritdoc/>
        public bool TryAddAgent(Vector3 pos, out int agentId)
        {
            AddedAgents++;
            agentId = AddedAgents;

            return true;
        }
        /// <inheritdoc/>
        public bool RemoveAgent(int agentId)
        {
            return false;
        }
        /// <inheritdoc/>
        public bool ContainsAgent(int agentId)
        {
            return false;
        }
        /// <inheritdoc/>
        public int Count => AddedAgents;
        /// <inheritdoc/>
        public bool TryGetTarget(out Vector3 target)
        {
            target = new Vector3(0f, 0f, 0f);

            return true;
        }
        /// <inheritdoc/>
        public (int Id, Vector3 Position)[] GetPositions()
        {
            return [];
        }
        /// <inheritdoc/>
        public bool TryGetPosition(int agentId, out Vector3 position)
        {
            position = new Vector3(0f, 0f, 0f);

            return false;
        }
        /// <inheritdoc/>
        public void UpdateSettings(FakeAgentSettings settings)
        {
            SettingsCalls++;
        }
        /// <inheritdoc/>
        public void UpdateSettings(int id, FakeAgentSettings settings)
        {
            SettingsCalls++;
        }
        /// <inheritdoc/>
        public IGraphQueryFilter GetFilter(int i)
        {
            return filters.Count > i ? filters[i] : null;
        }
        /// <inheritdoc/>
        public void SetFilter(int i, IGraphQueryFilter filter)
        {
            if (filters.Count > i)
            {
                filters[i] = filter;
            }
            else
            {
                filters.Add(filter);
            }
        }
        /// <inheritdoc/>
        public void RequestMove(Vector3 pos)
        {
            MoveCalls++;
        }
        /// <inheritdoc/>
        public void RequestMove(int agentId, Vector3 pos)
        {
            MoveCalls++;
        }
        /// <inheritdoc/>
        public void Update(IGameTime gameTime)
        {
            UpdateCalls++;
            LastGameTime = gameTime;
        }
    }

    /// <summary>
    /// Fake graph debug info
    /// </summary>
    sealed class FakeGraphDebug(IGraph graph, AgentType agent) : IGraphDebug
    {
        /// <inheritdoc/>
        public IGraph Graph => graph;
        /// <inheritdoc/>
        public AgentType Agent => agent;
        /// <inheritdoc/>
        public (int Id, string Information)[] GetAvailableDebugInformation()
        {
            return [(1, "info")];
        }
        /// <inheritdoc/>
        public IGraphDebugData GetInfo(int id, Vector3 point)
        {
            return null;
        }
    }

    /// <summary>
    /// Fake graph node
    /// </summary>
    sealed class FakeGraphNode(int id, Vector3 center) : IGraphNode
    {
        /// <inheritdoc/>
        public int Id => id;
        /// <inheritdoc/>
        public Vector3 Center => center;
        /// <inheritdoc/>
        public float TotalCost => 1f;
        /// <inheritdoc/>
        public bool Contains(in Vector3 point)
        {
            return Vector3.Distance(point, center) < 1f;
        }
        /// <inheritdoc/>
        public Vector3[] GetPoints()
        {
            return [center];
        }
    }
}