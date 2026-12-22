using Engine.Mathematics;
using System;
using System.Threading.Tasks;

namespace Engine.PathFinding.AStar
{
    /// <summary>
    /// Grid input geometry
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="fnc">Get triangles function</param>
    public class GridInput(Func<Triangle[]> fnc) : PathFinderInput(fnc)
    {
        /// <inheritdoc/>
        public override async Task<IGraph> CreateGraphAsync(PathFinderSettings settings, AgentType[] agentTypes, Action<float> progressCallback = null)
        {
            settings.ApplyParameters();

            var triangles = await GetTrianglesAsync(settings.Bounds);

            return await Task.Run(() => Grid.CreateGrid(settings, this, triangles, progressCallback));
        }
        /// <inheritdoc/>
        public override IGraph CreateGraph(PathFinderSettings settings, AgentType[] agentTypes, Action<float> progressCallback = null)
        {
            settings.ApplyParameters();

            var triangles = GetTriangles(settings.Bounds);

            return Grid.CreateGrid(settings, this, triangles, progressCallback);
        }

        /// <inheritdoc/>
        public override async Task RefreshAsync(PathFinderSettings settings)
        {
            await Task.CompletedTask;
        }
        /// <inheritdoc/>
        public override void Refresh(PathFinderSettings settings)
        {
            //Not applicable
        }

        /// <inheritdoc/>
        public override async Task<string> GetHashAsync(PathFinderSettings settings)
        {
            settings.ApplyParameters();

            var tris = await GetTrianglesAsync(settings.Bounds);
            return GridFile.GetHash(settings, tris);
        }
        /// <inheritdoc/>
        public override string GetHash(PathFinderSettings settings)
        {
            settings.ApplyParameters();

            var tris = GetTriangles(settings.Bounds);
            return GridFile.GetHash(settings, tris);
        }
        /// <inheritdoc/>
        public override async Task<IGraph> LoadAsync(string fileName, string hash = null)
        {
            // Load file
            var file = await GridFile.LoadAsync(fileName);

            // Test hash
            if (!string.IsNullOrEmpty(hash) && file.Hash != hash)
            {
                return null;
            }

            return await GridFile.FromGraphFileAsync(file, this);
        }
        /// <inheritdoc/>
        public override IGraph Load(string fileName, string hash = null)
        {
            // Load file
            var file = GridFile.Load(fileName);

            // Test hash
            if (!string.IsNullOrEmpty(hash) && file.Hash != hash)
            {
                return null;
            }

            return GridFile.FromGraphFile(file, this);
        }
        /// <inheritdoc/>
        public override async Task SaveAsync(string fileName, IGraph graph)
        {
            if (graph is not Grid grid)
            {
                throw new ArgumentException($"Bad grid graph type: {graph}", nameof(graph));
            }

            await GridFile.SaveAsync(fileName, grid);
        }
        /// <inheritdoc/>
        public override void Save(string fileName, IGraph graph)
        {
            if (graph is not Grid grid)
            {
                throw new ArgumentException($"Bad grid graph type: {graph}", nameof(graph));
            }

            GridFile.Save(fileName, grid);
        }
    }
}
