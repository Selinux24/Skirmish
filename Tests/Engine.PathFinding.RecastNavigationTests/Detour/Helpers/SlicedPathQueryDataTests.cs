using Engine.Mathematics;
using Engine.PathFinding;
using Engine.PathFinding.RecastNavigation;
using Engine.PathFinding.RecastNavigation.Detour;
using Engine.PathFinding.RecastNavigation.Detour.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.PathFinding.RecastNavigationTests.Detour.Helpers
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class SlicedPathQueryDataTests
    {
        [TestMethod]
        public void Properties_SetAndGetRoundTrip()
        {
            var data = new SlicedPathQueryData
            {
                Status = Status.DT_IN_PROGRESS,
                LastBestNode = new Node { Ref = 7 },
                LastBestNodeCost = 3.5f,
                RaycastLimitSqr = 16f,
                StartPos = new Vector3(1f, 2f, 3f),
                StartRef = 11,
                EndPos = new Vector3(4f, 5f, 6f),
                EndRef = 22,
                Filter = new BasicQueryFilter(),
                Options = FindPathOptions.AnyAngle,
            };

            Assert.AreEqual(Status.DT_IN_PROGRESS, data.Status);
            Assert.AreEqual(7, data.LastBestNode.Ref);
            Assert.AreEqual(3.5f, data.LastBestNodeCost);
            Assert.AreEqual(16f, data.RaycastLimitSqr);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), data.StartPos);
            Assert.AreEqual(11, data.StartRef);
            Assert.AreEqual(new Vector3(4f, 5f, 6f), data.EndPos);
            Assert.AreEqual(22, data.EndRef);
            Assert.IsNotNull(data.Filter);
            Assert.AreEqual(FindPathOptions.AnyAngle, data.Options);
        }

        [TestMethod]
        public void Defaults_AreZeroAndNull()
        {
            var data = new SlicedPathQueryData();

            Assert.AreEqual(default, data.Status);
            Assert.IsNull(data.LastBestNode);
            Assert.AreEqual(0f, data.LastBestNodeCost);
            Assert.AreEqual(0f, data.RaycastLimitSqr);
            Assert.AreEqual(0, data.StartRef);
            Assert.AreEqual(0, data.EndRef);
            Assert.IsNull(data.Filter);
            Assert.AreEqual(default, data.Options);
        }
    }
}