using BenchmarkDotNet.Attributes;
using Engine;
using Engine.Content.FmtObj.Fmt;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace BenchmarkSuite
{
    [ExcludeFromCodeCoverage]
    [MemoryDiagnoser]
    public class NavGraphRebuildBenchmark
    {
        private const string ModelPath = @"C:\Users\Usuario\Documents\Desert Catacombs of the Golden Witchnm.obj";
        private Triangle[] tris = null;
        private BuildSettings settings = null;
        private PathFinderDescription pfDesc = null;
        private AgentType[] agents = null;

        [Params(BuildModes.Solo, BuildModes.Tiled)]
        public BuildModes BuildMode;

        [Params(SamplePartitionTypes.Monotone, SamplePartitionTypes.Watershed, SamplePartitionTypes.Layers)]
        public SamplePartitionTypes PartitionType;

        [GlobalSetup]
        public void Setup()
        {
            GameResourceManager.RegisterLoader<LoaderObj>();
            var contentData = ContentDataFile.ReadContentData("", ModelPath).GetAwaiter().GetResult();

            var triangles = new List<Triangle>();
            foreach (var cd in contentData)
            {
                foreach (var (_, subMeshes) in cd.GetGeometryContent())
                {
                    foreach (var sub in subMeshes.Values)
                    {
                        if (sub.Topology == Topology.TriangleList)
                        {
                            triangles.AddRange(sub.GetTriangles());
                        }
                    }
                }
            }
            tris = [.. triangles];

            agents =
            [
                new GraphAgentType
                {
                    Name = "Player",
                    Height = 1.0f,
                    Radius = 0.2f,
                    MaxClimb = 0.2f,
                    MaxSlope = 40.0f,
                },
            ];
            settings = new BuildSettings
            {
                CellSize = 0.2f,
                CellHeight = 0.2f,
                EdgeMaxLength = 12.0f,
                EdgeMaxError = 1.3f,
                DetailSampleDist = 6.0f,
                DetailSampleMaxError = 1.0f,
                RegionMinSize = 8,
                RegionMergeSize = 20,
                VertsPerPoly = 6,
                BuildMode = BuildModes.Solo,
                PartitionType = SamplePartitionTypes.Layers,
                FilterLowHangingObstacles = true,
                FilterLedgeSpans = true,
                FilterWalkableLowHeightSpans = true,
                TileSize = 32,
                UseTileCache = false,
                BuildAllTiles = true,
                MaxNodes = 2048,
                EnableDebugInfo = false,
            };
            pfDesc = new PathFinderDescription(settings, new InputGeometry(() => tris), agents);
        }

        [Benchmark]
        public IGraph RebuildGraph()
        {
            settings.BuildMode = BuildMode;
            settings.PartitionType = PartitionType;
            var graph = pfDesc.Build();
            graph.Dispose();
            return graph;
        }
    }
}