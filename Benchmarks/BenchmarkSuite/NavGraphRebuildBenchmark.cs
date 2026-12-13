using BenchmarkDotNet.Attributes;
using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;

namespace BenchmarkSuite
{
    [MemoryDiagnoser]
    public class NavGraphRebuildBenchmark
    {
        private Triangle[] tris = null;
        private PathFinderDescription pfDesc = null;
        private GraphAgentType agent = null;
        [GlobalSetup]
        public void Setup()
        {
            var plane = GeometryUtil.CreateXZPlane(20, 20, 0);
            tris = GeometryUtil.ComputeTriangleList(plane.Vertices, plane.Indices);
            agent = new GraphAgentType()
            {
                Radius = 0.5f,
                Height = 2.5f
            };
            pfDesc = new PathFinderDescription(BuildSettings.CreateDefault(), new InputGeometry(() => tris), [agent]);
        }

        [Benchmark]
        public IGraph RebuildGraph()
        {
            var graph = pfDesc.Build();
            graph.Dispose();
            return graph;
        }
    }
}