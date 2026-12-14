using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class NavMeshCreateParamsTests
    {
        private static NavMeshCreateParams BaseParams() => new()
        {
            Verts = [new Vector3I(0, 0, 0), new Vector3I(0, 3, 0)],
            VertCount = 2,
            Bounds = new BoundingBox(new Vector3(10, 20, 30), new Vector3(11, 21, 31)),
            CellHeight = 1f,
            WalkableClimb = 0.5f,
        };

        [TestMethod]
        public void FindBounds_UsesMeshVerticesWhenNoDetailVerts()
        {
            var p = BaseParams();

            var bounds = p.FindBounds();

            Assert.AreEqual(19.5f, bounds.Minimum.Y, "Lowest vertex height minus the walkable climb.");
            Assert.AreEqual(23.5f, bounds.Maximum.Y, "Highest vertex height plus the walkable climb.");
            Assert.AreEqual(10f, bounds.Minimum.X, "X and Z bounds are copied unchanged.");
            Assert.AreEqual(31f, bounds.Maximum.Z);
        }

        [TestMethod]
        public void FindBounds_UsesDetailVertsWhenProvided()
        {
            var p = BaseParams();
            p.DetailVerts = [new Vector3(1, 1, 0), new Vector3(2, 5, 0)];
            p.DetailVertsCount = 2;

            var bounds = p.FindBounds();

            Assert.AreEqual(0.5f, bounds.Minimum.Y);
            Assert.AreEqual(5.5f, bounds.Maximum.Y);
        }

        [TestMethod]
        public void FindBounds_IgnoresDetailVertsCountWhenListIsNull()
        {
            var p = BaseParams();
            p.DetailVerts = null;
            p.DetailVertsCount = 4;

            var bounds = p.FindBounds();

            Assert.AreEqual(19.5f, bounds.Minimum.Y, "Falls back to the mesh vertices.");
        }

        [TestMethod]
        public void FindBounds_HandlesZeroClimb()
        {
            var p = BaseParams();
            p.WalkableClimb = 0f;

            var bounds = p.FindBounds();

            Assert.AreEqual(20f, bounds.Minimum.Y);
            Assert.AreEqual(23f, bounds.Maximum.Y);
        }
    }
}