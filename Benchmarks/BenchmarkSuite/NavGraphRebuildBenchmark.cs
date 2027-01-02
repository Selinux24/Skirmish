using BenchmarkDotNet.Attributes;
using Engine;
using Engine.Content.FmtObj.Fmt;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading;

namespace BenchmarkSuite
{
    [ExcludeFromCodeCoverage]
    [MemoryDiagnoser]
    public class NavGraphRebuildBenchmark
    {
        private Triangle[] tris = null;
        private BuildSettings settings = null;
        private PathFinderDescription pfDesc = null;

        [Params(BuildModes.Solo, BuildModes.Tiled)]
        public BuildModes BuildMode;

        [Params(SamplePartitionTypes.Monotone, SamplePartitionTypes.Watershed, SamplePartitionTypes.Layers)]
        public SamplePartitionTypes PartitionType;

        [GlobalSetup]
        public void Setup()
        {
            GameResourceManager.RegisterLoader<LoaderObj>();
            var contentData = ContentDataFile.ReadContentData("", ResolveModelPath(), CancellationToken.None).GetAwaiter().GetResult();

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

            AgentType[] agents =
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

        /// <summary>
        /// Returns the first .obj file found in the Geometry folder next to the benchmark output.
        /// </summary>
        private static string ResolveModelPath()
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "Geometry");
            if (!Directory.Exists(dir))
            {
                throw new DirectoryNotFoundException($"Geometry folder not found at '{dir}'.");
            }

            var file = Directory.EnumerateFiles(dir, "*.obj", SearchOption.TopDirectoryOnly).FirstOrDefault();
            return file ?? throw new FileNotFoundException($"No .obj file found in the Geometry folder '{dir}'.");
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