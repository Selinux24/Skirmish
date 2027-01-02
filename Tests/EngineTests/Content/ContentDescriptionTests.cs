using Engine;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Threading.Tasks;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for <see cref="ContentDescription"/>.
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ContentDescriptionTests
    {
        static GeometryDescriptor CreateBox()
        {
            return GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
        }

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        /// <summary>
        /// A file description must keep the folder and the file name
        /// </summary>
        [TestMethod()]
        public void FromFile_ShouldKeepFolderAndFileName()
        {
            // Arrange && Act
            var description = ContentDescription.FromFile(@"C:\content", "model.xml");

            // Assert
            Assert.AreEqual(@"C:\content", description.ContentFolder);
            Assert.AreEqual("model.xml", description.ContentFilename);
            Assert.IsNull(description.ContentData, "A file description has no generated content");
        }

        /// <summary>
        /// A content data description must expose the content data
        /// </summary>
        [TestMethod()]
        public void FromContentData_ShouldKeepTheContentData()
        {
            // Arrange
            var data = new ContentData { Name = "model" };

            // Act
            var description = ContentDescription.FromContentData(data);

            // Assert
            Assert.AreSame(data, description.ContentData);
            Assert.IsNull(description.ContentFilename);
        }

        /// <summary>
        /// Vertices and indices must generate a triangle list with the material
        /// </summary>
        [TestMethod()]
        public void FromContentData_VerticesAndIndices_ShouldGenerateTriangleList()
        {
            // Arrange
            var desc = CreateBox();

            // Act
            var description = ContentDescription.FromContentData(VertexData.FromDescriptor(desc), desc.Indices, MaterialPhongContent.Default);

            // Assert
            Assert.IsNotNull(description.ContentData);
            Assert.IsTrue(description.ContentData.ContainsGeometryContent(ContentData.StaticMesh), "The mesh must be registered");
            Assert.IsTrue(description.ContentData.ContainsMaterialContent(ContentData.DefaultMaterial), "The material must be registered");
        }

        /// <summary>
        /// A material list must generate a content per material
        /// </summary>
        [TestMethod()]
        public void FromContentData_MaterialList_ShouldGenerateEachMaterial()
        {
            // Arrange
            var desc = CreateBox();
            IMaterialContent[] materials = [MaterialBlinnPhongContent.Default, MaterialPhongContent.Default];

            // Act
            var description = ContentDescription.FromContentData(VertexData.FromDescriptor(desc), desc.Indices, materials);

            // Assert
            Assert.IsTrue(description.ContentData.ContainsMaterialContent($"{ContentData.DefaultMaterial}_1"), "The second material must be indexed");
        }

        /// <summary>
        /// A geometry descriptor must generate a triangle list with the material
        /// </summary>
        [TestMethod()]
        public void FromContentData_Geometry_ShouldGenerateTriangleList()
        {
            // Arrange && Act
            var description = ContentDescription.FromContentData(CreateBox(), MaterialCookTorranceContent.Default);

            // Assert
            Assert.IsNotNull(description.ContentData);
            Assert.IsTrue(description.ContentData.ContainsGeometryContent(ContentData.StaticMesh));
        }

        /// <summary>
        /// A geometry descriptor with a material list must generate a content per material
        /// </summary>
        [TestMethod()]
        public void FromContentData_GeometryMaterialList_ShouldGenerateEachMaterial()
        {
            // Arrange
            IMaterialContent[] materials = [MaterialPhongContent.Default, MaterialPhongContent.Default];

            // Act
            var description = ContentDescription.FromContentData(CreateBox(), materials);

            // Assert
            Assert.IsTrue(description.ContentData.ContainsMaterialContent($"{ContentData.DefaultMaterial}_1"));
        }

        /// <summary>
        /// Reading a description holding content data must return it
        /// </summary>
        [TestMethod()]
        public async Task ReadContentData_ContentData_ShouldReturnIt()
        {
            // Arrange
            var data = new ContentData { Name = "model" };
            var description = ContentDescription.FromContentData(data);

            // Act
            var result = await description.ReadContentData(TestContext.CancellationToken);

            // Assert
            Assert.HasCount(1, result);
            Assert.AreSame(data, result[0]);
        }

        /// <summary>
        /// Reading a file with an unregistered extension must fail
        /// </summary>
        [TestMethod()]
        public void ReadContentData_UnregisteredExtension_ShouldThrow()
        {
            // Arrange
            var description = ContentDescription.FromFile(Path.GetTempPath(), "model.unknownext");

            // Act && Assert
            Assert.ThrowsAsync<EngineException>(() => description.ReadContentData(TestContext.CancellationToken));
        }

        /// <summary>
        /// Reading a description without geometry must fail
        /// </summary>
        [TestMethod()]
        public void ReadContentData_NoGeometry_ShouldThrow()
        {
            // Arrange
            var description = ContentDescription.FromFile(@"C:\content", null);

            // Act && Assert
            Assert.ThrowsAsync<EngineException>(() => description.ReadContentData(TestContext.CancellationToken));
        }
    }
}