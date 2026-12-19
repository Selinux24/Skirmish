using Engine;
using Engine.Content;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for the image content resource creation, which needs a real graphics device.
    /// </summary>
    /// <remarks>
    /// Every content is loaded from the test image resource, so no external content is required.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ImageContentResourceTests
    {
        const string ImagePath = @"Resources\Font.png";

        static Game game;

        [ClassInitialize()]
        public static void SetupClass(TestContext context)
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing image content");
        }

        [ClassCleanup()]
        public static void CleanupClass()
        {
            game?.Dispose();
            game = null;
        }

        /// <summary>
        /// Creates a readable memory stream over the test image
        /// </summary>
        static MemoryStream ImageStream()
        {
            byte[] data = File.ReadAllBytes(ImagePath);

            // The DDS header check reads the internal buffer, so the stream must be exposable
            return new MemoryStream(data, 0, data.Length, true, true);
        }

        /// <summary>
        /// Builds the six cube faces over the test image
        /// </summary>
        static RectI[] Faces()
        {
            return
            [
                new RectI(0, 0, 32, 32),
                new RectI(32, 0, 32, 32),
                new RectI(64, 0, 32, 32),
                new RectI(96, 0, 32, 32),
                new RectI(128, 0, 32, 32),
                new RectI(160, 0, 32, 32),
            ];
        }

        [TestMethod()]
        public void FileImage_ShouldCreateTheTextureResource()
        {
            var croppedContent = new FileImageContent(ImagePath, new RectI(0, 0, 32, 32));
            var content = new FileImageContent(ImagePath);

            using var view = content.CreateResource(game, "file image");
            using var croppedView = croppedContent.CreateResource(game, "file image cropped");

            Assert.IsNotNull(view.GetResource(), "The texture must be created into the graphics device");
            Assert.AreEqual("file image", content.Name, "The content must keep the requested name");
            Assert.AreEqual($"file image_{content.GetResourceKey()}", view.Name, "The resource must be named with the content key");
            Assert.IsNotNull(croppedView.GetResource(), "The cropped texture must be created into the graphics device");
            Assert.AreEqual("file image cropped", croppedContent.Name, "The cropped content must keep its own name");
        }

        [TestMethod()]
        public void MemoryImage_ShouldCreateTheTextureResource()
        {
            using var stream = ImageStream();
            var content = new MemoryImageContent(stream);

            using var view = content.CreateResource(game, "memory image", false, false);
            using var croppedView = new MemoryImageContent(stream, new RectI(0, 0, 32, 32)).CreateResource(game, "memory image cropped");

            Assert.IsNotNull(view.GetResource(), "The texture must be created from the stream");
            Assert.AreEqual("memory image", content.Name, "The content must keep the requested name");
            Assert.AreEqual($"memory image_{content.GetResourceKey()}", view.Name, "The resource must be named with the content key");
            Assert.IsNotNull(croppedView.GetResource(), "The cropped texture must be created from the stream");
        }

        [TestMethod()]
        public void FileArray_ShouldCreateTheTextureArrayResource()
        {
            var content = new FileArrayImageContent([ImagePath, ImagePath]);

            using var view = content.CreateResource(game, "file array", false, false);
            using var croppedView = new FileArrayImageContent([ImagePath, ImagePath], new RectI(0, 0, 32, 32))
                .CreateResource(game, "file array cropped");

            Assert.IsNotNull(view.GetResource(), "The texture array must be created into the graphics device");
            Assert.AreEqual("file array", content.Name, "The content must keep the requested name");
            Assert.AreEqual($"file array_{content.GetResourceKey()}", view.Name, "The resource must be named with the content key");
            Assert.IsNotNull(croppedView.GetResource(), "The cropped texture array must be created");
        }

        [TestMethod()]
        public void MemoryArray_ShouldCreateTheTextureArrayResource()
        {
            using var first = ImageStream();
            using var second = ImageStream();
            var content = new MemoryArrayImageContent([first, second]);

            using var view = content.CreateResource(game, "memory array", false, false);
            using var croppedView = new MemoryArrayImageContent([first, second], new RectI(0, 0, 32, 32))
                .CreateResource(game, "memory array cropped");

            Assert.IsNotNull(view.GetResource(), "The texture array must be created from the streams");
            Assert.AreEqual("memory array", content.Name, "The content must keep the requested name");
            Assert.IsNotNull(croppedView.GetResource(), "The cropped texture array must be created");
        }

        [TestMethod()]
        public void FileCubic_ShouldCreateTheCubicResource()
        {
            var content = new FileCubicImageContent(ImagePath, Faces());

            using var view = content.CreateResource(game, "file cubic faces");

            Assert.IsNotNull(view.GetResource(), "The six face cubic texture must be created into the graphics device");
            Assert.AreEqual("file cubic faces", content.Name, "The content must keep the requested name");
            Assert.AreEqual($"file cubic faces_{content.GetResourceKey()}", view.Name, "The resource must be named with the content key");
        }

        [TestMethod()]
        public void MemoryCubic_ShouldCreateTheCubicResource()
        {
            using var stream = ImageStream();
            var content = new MemoryCubicImageContent(stream, Faces());

            using var view = content.CreateResource(game, "memory cubic faces");

            Assert.IsNotNull(view.GetResource(), "The six face cubic texture must be created from the stream");
            Assert.AreEqual("memory cubic faces", content.Name, "The content must keep the requested name");
        }

        [TestMethod()]
        public void MeshImage_ShouldBeRequestedFromTheResourceManager()
        {
            using var manager = new GameResourceManager(game);
            IImageContent content = new FileImageContent(ImagePath);

            var meshImage = content.CreateMeshImage(manager);

            Assert.IsNotNull(meshImage, "The requested mesh image must be returned");
            Assert.IsNotNull(meshImage.Resource, "The mesh image must expose its resource view");
            Assert.AreEqual(content.GetResourceKey(), meshImage.Resource.Name, "The mesh image must use the content resource key");
        }
    }
}
