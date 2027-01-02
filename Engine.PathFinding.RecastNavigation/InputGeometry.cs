using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Input geometry
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="fnc">Triangle function</param>
    public class InputGeometry(Func<Triangle[]> fnc) : PathFinderInput(fnc)
    {
        /// <summary>
        /// Chunky mesh
        /// </summary>
        public ChunkyTriMesh ChunkyMesh { get; private set; }

        /// <inheritdoc/>
        public override Task<IGraph> CreateGraphAsync(PathFinderSettings settings, AgentType[] agentTypes, CancellationToken cancellationToken)
        {
            return CreateGraphAsync(settings, agentTypes, null, cancellationToken);
        }
        /// <inheritdoc/>
        public override async Task<IGraph> CreateGraphAsync(PathFinderSettings settings, AgentType[] agentTypes, Action<float> progressCallback, CancellationToken cancellationToken)
        {
            return Create(settings, agentTypes, await GetTrianglesAsync(settings.Bounds, cancellationToken), progressCallback);
        }
        /// <inheritdoc/>
        public override IGraph CreateGraph(PathFinderSettings settings, AgentType[] agentTypes, Action<float> progressCallback = null)
        {
            return Create(settings, agentTypes, GetTriangles(settings.Bounds), progressCallback);
        }
        /// <summary>
        /// Creates a new graph from current geometry input
        /// </summary>
        /// <param name="settings">Settings</param>
        /// <param name="agentTypes">Agent type list</param>
        /// <param name="triangles">Triangle list</param>
        /// <param name="progressCallback">Optional progress callback</param>
        /// <returns>Returns the new graph</returns>
        private Graph Create(PathFinderSettings settings, AgentType[] agentTypes, Triangle[] triangles, Action<float> progressCallback)
        {
            var buildSettings = settings as BuildSettings;
            ArgumentNullException.ThrowIfNull(buildSettings);
            buildSettings.ApplyParameters();

            var agentList = agentTypes?.Select(GraphAgentType.FromAgentType).ToArray() ?? [];
            ArgumentOutOfRangeException.ThrowIfZero(agentList.Length);

            ArgumentNullException.ThrowIfNull(triangles);
            if (triangles.Length == 0)
            {
                return new()
                {
                    Input = this,
                    Settings = settings as BuildSettings,
                };
            }

            // Prepare input data
            ChunkyMesh = new(triangles);

            // Create graph
            var graph = new Graph()
            {
                Input = this,
                Settings = buildSettings,
            };

            // Generate navigation meshes and gueries for each agent
            var agentCount = agentList.Length;
            for (int i = 0; i < agentCount; i++)
            {
                var agent = agentList[i];

                var nm = NavMesh.Build(graph.Settings, this, agent, (progress) =>
                {
                    progressCallback?.Invoke(progress * (i + 1) / agentCount);
                });

                graph.AddAgent(agent, nm);
            }

            graph.Initialized = true;

            return graph;
        }
        /// <inheritdoc/>
        public override async Task RefreshAsync(PathFinderSettings settings, CancellationToken cancellationToken)
        {
            ChunkyMesh = new(await GetTrianglesAsync(settings.Bounds, cancellationToken));
        }
        /// <inheritdoc/>
        public override void Refresh(PathFinderSettings settings)
        {
            ChunkyMesh = new(GetTriangles(settings.Bounds));
        }

        /// <inheritdoc/>
        public override async Task<string> GetHashAsync(PathFinderSettings settings, CancellationToken cancellationToken)
        {
            settings.ApplyParameters();
            return GraphFile.GetHash(settings, await GetTrianglesAsync(settings.Bounds, cancellationToken));
        }
        /// <inheritdoc/>
        public override string GetHash(PathFinderSettings settings)
        {
            settings.ApplyParameters();
            return GraphFile.GetHash(settings, GetTriangles(settings.Bounds));
        }
        /// <inheritdoc/>
        public override Task<IGraph> LoadAsync(string fileName, CancellationToken cancellationToken)
        {
            return LoadAsync(fileName, null, cancellationToken);
        }
        /// <inheritdoc/>
        public override async Task<IGraph> LoadAsync(string fileName, string hash, CancellationToken cancellationToken)
        {
            // Load file
            var file = await GraphFile.LoadAsync(fileName);

            // Test hash
            if (!string.IsNullOrEmpty(hash) && file.Hash != hash)
            {
                return null;
            }

            // Create graph
            var graph = await GraphFile.FromGraphFileAsync(file, this);

            // Initialize the input data
            ChunkyMesh = new(await GetTrianglesAsync(graph.Settings.Bounds, cancellationToken));

            return graph;
        }
        /// <inheritdoc/>
        public override IGraph Load(string fileName, string hash = null)
        {
            // Load file
            var file = GraphFile.Load(fileName);

            // Test hash
            if (!string.IsNullOrEmpty(hash) && file.Hash != hash)
            {
                return null;
            }

            // Create graph
            var graph = GraphFile.FromGraphFile(file, this);

            // Initialize the input data
            ChunkyMesh = new(GetTriangles(graph.Settings.Bounds));

            return graph;
        }
        /// <inheritdoc/>
        public override async Task SaveAsync(string fileName, IGraph graph, CancellationToken cancellationToken)
        {
            if (graph is not Graph nmGraph)
            {
                throw new ArgumentException($"Bad navigation mesh graph type: {graph}", nameof(graph));
            }

            await GraphFile.SaveAsync(fileName, nmGraph, cancellationToken);
        }
        /// <inheritdoc/>
        public override void Save(string fileName, IGraph graph)
        {
            if (graph is not Graph nmGraph)
            {
                throw new ArgumentException($"Bad navigation mesh graph type: {graph}", nameof(graph));
            }

            GraphFile.Save(fileName, nmGraph);
        }
    }
}
