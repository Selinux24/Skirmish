using Engine;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class GroundDescriptionTests
    {
        /// <summary>
        /// The ground description is abstract, so a minimal concrete instance is used
        /// </summary>
        sealed class TestGroundDescription : GroundDescription
        {
        }

        static ContentData CreateContentData(string name)
        {
            return new ContentData { Name = name };
        }

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        [TestMethod]
        public void NewDescription_HasGroundDefaults()
        {
            var description = new TestGroundDescription();

            Assert.AreEqual(BlendModes.Opaque, description.BlendMode);
            Assert.AreEqual(ShadowCastingAlgorihtms.All, description.CastShadow);
            Assert.IsTrue(description.UseAnisotropic);
            Assert.IsNotNull(description.Quadtree);
            Assert.AreEqual(4, description.Quadtree.Value.MaxDepth);
            Assert.IsNull(description.Content);
            Assert.IsNull(description.ContentList);
        }

        [TestMethod]
        public void NewDescription_InheritsSceneObjectDefaults()
        {
            var description = new TestGroundDescription();

            Assert.IsTrue(description.StartsActive);
            Assert.IsTrue(description.StartsVisible);
            Assert.IsTrue(description.DeferredEnabled);
            Assert.IsTrue(description.DepthEnabled);
        }

        [TestMethod]
        public void ContentProperties_AreMutable()
        {
            ContentDescription[] contentList = [ContentDescription.FromContentData(CreateContentData("one"))];
            var description = new TestGroundDescription
            {
                Content = ContentDescription.FromContentData(CreateContentData("only")),
                ContentList = contentList,
                Quadtree = null,
                UseAnisotropic = false,
            };

            Assert.IsNotNull(description.Content);
            Assert.HasCount(1, description.ContentList);
            Assert.IsNull(description.Quadtree);
            Assert.IsFalse(description.UseAnisotropic);
        }

        [TestMethod]
        public async Task ReadContentData_WithContent_ReturnsItsData()
        {
            var data = CreateContentData("single");
            var description = new TestGroundDescription
            {
                Content = ContentDescription.FromContentData(data),
            };

            ContentData[] result = await description.ReadContentData(TestContext.CancellationToken);

            Assert.HasCount(1, result);
            Assert.AreSame(data, result[0]);
        }

        [TestMethod]
        public async Task ReadContentData_WithContentList_FlattensEveryEntry()
        {
            var description = new TestGroundDescription
            {
                ContentList =
                [
                    ContentDescription.FromContentData(CreateContentData("first")),
                    ContentDescription.FromContentData(CreateContentData("second")),
                ],
            };

            ContentData[] result = await description.ReadContentData(TestContext.CancellationToken);

            Assert.HasCount(2, result);
            Assert.AreEqual("first", result[0].Name);
            Assert.AreEqual("second", result[1].Name);
        }

        [TestMethod]
        public async Task ReadContentData_WithoutContent_ThrowsEngineException()
        {
            var description = new TestGroundDescription();

            await Assert.ThrowsExactlyAsync<EngineException>(() => description.ReadContentData(TestContext.CancellationToken));
        }

        [TestMethod]
        public async Task ReadContentData_WithEmptyContentList_ThrowsEngineException()
        {
            var description = new TestGroundDescription
            {
                ContentList = [],
            };

            await Assert.ThrowsExactlyAsync<EngineException>(() => description.ReadContentData(TestContext.CancellationToken));
        }

        [TestMethod]
        public async Task ReadContentLibrary_ReturnsLibraryWithTheReadData()
        {
            var data = CreateContentData("library");
            var description = new TestGroundDescription
            {
                Content = ContentDescription.FromContentData(data),
            };

            ContentLibrary library = await description.ReadContentLibrary(TestContext.CancellationToken);

            Assert.IsNotNull(library);
            Assert.AreSame(data, library.GetContentDataByName("library"));
        }

        [TestMethod]
        public void ReadQuadTree_WithQuadtreeOptions_CreatesTheTree()
        {
            var description = new TestGroundDescription
            {
                Quadtree = new Engine.Collections.QuadTreeOptions(2),
            };
            Triangle[] triangles = [new(Vector3.Zero, Vector3.UnitX, Vector3.UnitY)];

            var quadtree = description.ReadQuadTree(triangles);

            Assert.IsNotNull(quadtree);
            Assert.IsNotNull(quadtree.Root);
            Assert.AreEqual(new Vector3(0f, 0f, 0f), quadtree.BoundingBox.Minimum);
        }

        [TestMethod]
        public void ReadQuadTree_WithoutQuadtreeOptions_ReturnsNull()
        {
            var description = new TestGroundDescription
            {
                Quadtree = null,
            };

            Assert.IsNull(description.ReadQuadTree<Triangle>([]));
        }
    }
}