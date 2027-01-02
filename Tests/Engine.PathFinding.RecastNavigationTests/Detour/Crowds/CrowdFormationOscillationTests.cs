using Engine.Common;
using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour.Crowds;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Crowds
{
    /// <summary>
    /// Regression: a group crossing a row of circular "tree" holes used to stall in
    /// narrow gaps (oversized desired speed from an unnormalized speed scale, corridor
    /// invalidation and route flip-flop). Agents must converge to the goal without
    /// reversing direction.
    /// </summary>
    [TestClass()]
    public class CrowdFormationOscillationTests
    {
        const float frame = 1f / 60f;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        public Graph BuildGraphWithTreeRow()
        {
            var grid = GeometryUtil.CreateXZGrid(40, 40, 80, 80);
            var tris = GeometryUtil.ComputeTriangleList(grid.Vertices, grid.Indices);

            var holes = new[] { -12f, -6f, 0f, 6f, 12f };
            const float holeRadius = 1.2f;

            var kept = new System.Collections.Generic.List<Triangle>();
            foreach (var t in tris)
            {
                var cx = (t.Point1.X + t.Point2.X + t.Point3.X) / 3f;
                var cz = (t.Point1.Z + t.Point2.Z + t.Point3.Z) / 3f;
                bool inHole = false;
                foreach (var hx in holes)
                {
                    var dx = cx - hx;
                    if (dx * dx + cz * cz < holeRadius * holeRadius)
                    {
                        inHole = true;
                        break;
                    }
                }
                if (!inHole)
                    kept.Add(t);
            }

            var agentDefault = new GraphAgentType() { Radius = 1f, Height = 2.5f };

            var settings = BuildSettings.CreateDefault();
            settings.CellSize = 0.5f;
            var input = new InputGeometry(() => [.. kept]);

            var pfDesc = new PathFinderDescription(settings, input, [agentDefault]);
            return pfDesc.BuildAsync(TestContext.CancellationToken).GetAwaiter().GetResult() as Graph;
        }

        [TestMethod()]
        public void Crowd_FormationThroughTreeRow_AgentsConvergeWithoutOscillation()
        {
            var graph = BuildGraphWithTreeRow();
            Assert.IsNotNull(graph, "Graph build failed.");

            var agentType = new GraphAgentType() { Radius = 1f, Height = 2.5f };
            var crowd = new Crowd(graph, new(agentType, 5));

            var start = new Vector3(-8, 0, 6);
            var goal = new Vector3(8, 0, -6);

            // 4 agents in a formation around the start point.
            var offsets = new[]
            {
                new Vector3(-1.5f, 0, 1.5f),
                new Vector3(-1.5f, 0, -1.5f),
                new Vector3(1.5f, 0, 1.5f),
                new Vector3(1.5f, 0, -1.5f),
            };

            var ids = new int[4];
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(crowd.TryAddAgent(start + offsets[i], out ids[i]));
            }

            var settings = CrowdAgentSettings.FromAgent(agentType);
            settings.MaxSpeed = 1.25f;
            settings.SlowDownRadiusFactor = 4f;
            // Separation disabled: with the original Detour range (CollisionQueryRange = Radius * 12)
            // agents spread in a ring around the goal instead of converging to it. This test guards
            // the speed-scale oscillation regression, so isolate path following.
            settings.SeparationWeight = 0f;
            crowd.UpdateSettings(settings);

            crowd.RequestMove(goal);

            var time = new Mock<IGameTime>();
            time.SetupGet(g => g.ElapsedSeconds).Returns(frame);

            var prevPos = new Vector3[4];
            for (int i = 0; i < 4; i++)
                prevPos[i] = start + offsets[i];

            int[] dxFlips = new int[4];
            int[] dvelFlips = new int[4];
            var lastDx = new float[4];
            var lastDvelX = new float[4];

            int frames = 2000;
            for (int f = 0; f < frames; f++)
            {
                crowd.Update(time.Object);

                for (int i = 0; i < 4; i++)
                {
                    crowd.TryGetPosition(ids[i], out var pos);
                    crowd.TryGetAgent(ids[i], out var ag);

                    float dx = pos.X - prevPos[i].X;
                    float dvelX = ag.DVel.X;

                    if (MathF.Abs(dx) > 0.01f && MathF.Abs(lastDx[i]) > 0.01f && MathF.Sign(dx) != MathF.Sign(lastDx[i]))
                        dxFlips[i]++;
                    if (MathF.Abs(dvelX) > 0.1f && MathF.Abs(lastDvelX[i]) > 0.1f && MathF.Sign(dvelX) != MathF.Sign(lastDvelX[i]))
                        dvelFlips[i]++;

                    if (MathF.Abs(dx) > 0.01f) lastDx[i] = dx;
                    if (MathF.Abs(dvelX) > 0.1f) lastDvelX[i] = dvelX;
                    prevPos[i] = pos;
                }
            }

            float arriveRadius = agentType.Radius * 3f;
            for (int i = 0; i < 4; i++)
            {
                crowd.TryGetPosition(ids[i], out var pos);
                float goalDist = Vector3.Distance(pos, goal);

                Assert.IsLessThan(arriveRadius, goalDist,
                    $"agent{i} did not converge: goalDist={goalDist:F2} >= arriveRadius={arriveRadius:F2}");
                Assert.IsLessThanOrEqualTo(1, dxFlips[i],
                    $"agent{i} reversed direction {dxFlips[i]} times (oscillation).");
                Assert.IsLessThanOrEqualTo(8, dvelFlips[i],
                    $"agent{i} desired velocity flipped {dvelFlips[i]} times (oscillation).");
            }
        }
    }
}