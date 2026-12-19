using Engine;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for <see cref="ContentLibrary"/>.
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ContentLibraryTests
    {
        /// <summary>
        /// Creates a content data holding the default static mesh
        /// </summary>
        static ContentData CreateBoxContent(string name)
        {
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var data = ContentData.GenerateTriangleList(VertexData.FromDescriptor(desc));
            data.Name = name;

            return data;
        }

        /// <summary>
        /// A single content data must be retrievable by its name
        /// </summary>
        [TestMethod()]
        public void GetContentDataByName_SingleContent_ShouldReturnIt()
        {
            // Arrange
            var data = CreateBoxContent("model");

            // Act
            var library = new ContentLibrary(data);

            // Assert
            Assert.AreSame(data, library.GetContentDataByName("model"));
        }

        /// <summary>
        /// Names must be compared ignoring case
        /// </summary>
        [TestMethod()]
        public void GetContentDataByName_ShouldIgnoreCase()
        {
            // Arrange
            var first = CreateBoxContent("Alpha");
            var second = CreateBoxContent("Beta");
            var library = new ContentLibrary([first, second]);

            // Act && Assert
            Assert.AreSame(second, library.GetContentDataByName("BETA"));
            Assert.AreSame(first, library.GetContentDataByName("alpha"));
        }

        /// <summary>
        /// A geometry mask must resolve to a filtered content
        /// </summary>
        [TestMethod()]
        public void GetContentDataByName_GeometryMask_ShouldReturnFilteredContent()
        {
            // Arrange
            var data = new ContentData { Name = "model" };
            data.AddGeometryContent("box-mesh", []);
            var library = new ContentLibrary([data]);

            // Act
            var result = library.GetContentDataByName("box");

            // Assert
            Assert.IsNotNull(result, "The geometry mask must resolve");
            Assert.AreNotSame(data, result, "The mask must return a filtered copy");
            Assert.IsTrue(result.ContainsGeometryContent("box-mesh"), "The filtered content must keep the mesh");
        }

        /// <summary>
        /// An unknown name must not resolve to any content
        /// </summary>
        [TestMethod()]
        public void GetContentDataByName_UnknownName_ShouldReturnNull()
        {
            // Arrange
            var library = new ContentLibrary([CreateBoxContent("model")]);

            // Act && Assert
            Assert.IsNull(library.GetContentDataByName("unknown"));
        }

        /// <summary>
        /// An empty library must not resolve to any content
        /// </summary>
        [TestMethod()]
        public void GetContentDataByName_EmptyLibrary_ShouldReturnNull()
        {
            // Arrange
            var library = new ContentLibrary([]);

            // Act && Assert
            Assert.IsNull(library.GetContentDataByName("model"));
        }

        /// <summary>
        /// Null content data arguments must be rejected
        /// </summary>
        [TestMethod()]
        public void Constructor_NullContent_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new ContentLibrary((ContentData)null));
            Assert.Throws<ArgumentNullException>(() => new ContentLibrary((ContentData[])null));
        }
    }
}