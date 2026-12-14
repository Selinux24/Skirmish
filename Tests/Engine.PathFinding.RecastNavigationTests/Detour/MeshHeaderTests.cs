using Engine.Mathematics;
using Engine.PathFinding.RecastNavigation.Detour;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Engine.PathFinding.RecastNavigationTests.Detour
{
    [TestClass]
    public sealed class MeshHeaderTests
    {
        private static MeshHeader ValidHeader() => new()
        {
            Magic = MeshHeader.DT_NAVMESH_MAGIC,
            Version = MeshHeader.DT_NAVMESH_VERSION,
            X = 1,
            Y = 2,
            Layer = 0,
            UserId = 7,
            PolyCount = 3,
            VertCount = 4,
            DetailMeshCount = 3,
            DetailTriCount = 5,
            DetailVertCount = 6,
            Bounds = new BoundingBox(new Vector3(0, 0, 0), new Vector3(10, 10, 10)),
        };

        [TestMethod]
        public void IsValid_ReturnsTrueForMatchingMagicAndVersion()
        {
            Assert.IsTrue(ValidHeader().IsValid());
        }

        [TestMethod]
        public void IsValid_ReturnsFalseForWrongMagic()
        {
            var header = ValidHeader();
            header.Magic = MeshHeader.DT_NAVMESH_MAGIC + 1;
            Assert.IsFalse(header.IsValid());
        }

        [TestMethod]
        public void IsValid_ReturnsFalseForWrongVersion()
        {
            var header = ValidHeader();
            header.Version = MeshHeader.DT_NAVMESH_VERSION + 1;
            Assert.IsFalse(header.IsValid());
        }

        [TestMethod]
        public void ToString_ReportsTileFields()
        {
            var header = ValidHeader();
            string text = header.ToString();

            Assert.Contains("1.2.0", text);
            Assert.Contains("Id: 7", text);
            Assert.Contains("Polys: 3", text);
            Assert.Contains("Vertices: 4", text);
        }
    }
}