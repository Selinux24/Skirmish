using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for the image contents: construction, resource keys, equality and descriptions.
    /// </summary>
    /// <remarks>
    /// The resource creation itself needs a graphics device, so it is covered by
    /// <c>ImageContentResourceTests</c>.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ImageContentTests
    {
        const string ImagePath = @"Resources\Font.png";
        const string FileNotFoundMessage = "File not found";

        /// <summary>
        /// Creates a readable memory stream over the test image
        /// </summary>
        static MemoryStream ImageStream()
        {
            byte[] data = File.ReadAllBytes(ImagePath);

            // The DDS header check requires a publicly visible buffer
            return new MemoryStream(data, 0, data.Length, true);
        }

        #region MemoryImageContent

        [TestMethod()]
        public void MemoryImageContent_NullStream_ShouldThrow()
        {
            var ex = Assert.Throws<ArgumentNullException>(() => new MemoryImageContent(null));

            Assert.AreEqual("stream", ex.ParamName, "The stream parameter must be the reported one");
        }

        [TestMethod()]
        public void MemoryImageContent_ShouldDescribeItsStream()
        {
            using var stream = ImageStream();
            var content = new MemoryImageContent(stream);

            Assert.AreEqual(1, content.Count, "A single image content always reports one image");
            Assert.AreEqual($"Stream: {stream.Length} bytes;", content.ToString(), "The description must report the stream length");
            Assert.IsNull(content.Name, "The name is only set when the resource is created");
        }

        [TestMethod()]
        public void MemoryImageContent_ResourceKey_ShouldDependOnTheImageData()
        {
            using var first = ImageStream();
            using var sameData = ImageStream();
            using var otherData = new MemoryStream([1, 2, 3]);

            Assert.AreEqual(
                new MemoryImageContent(first).GetResourceKey(),
                new MemoryImageContent(sameData).GetResourceKey(),
                "Identical image data must produce the same resource key");
            Assert.AreNotEqual(
                new MemoryImageContent(first).GetResourceKey(),
                new MemoryImageContent(otherData).GetResourceKey(),
                "Different image data must produce different resource keys");
        }

        [TestMethod()]
        public void MemoryImageContent_Equality_ShouldCompareStreamAndCropRectangle()
        {
            using var stream = ImageStream();
            var content = new MemoryImageContent(stream);
            var sameContent = new MemoryImageContent(stream);
            var cropped = new MemoryImageContent(stream, new RectI(0, 0, 8, 8));
            var otherStream = new MemoryImageContent(new MemoryStream([1, 2, 3]));

            Assert.IsTrue(content == sameContent, "The same stream and crop must be equal");
            Assert.IsFalse(content == cropped, "The crop rectangle must take part in the comparison");
            Assert.IsFalse(content == otherStream, "A different stream must not be equal");
            Assert.IsTrue(content != cropped, "The not equal operator must be the negation of the equality");
            Assert.IsTrue(content.Equals((object)sameContent), "The object comparison must use the equality operator");
            Assert.IsFalse(content.Equals("not a content"), "Any other object must not be equal");
            Assert.IsFalse(content.Equals(new MemoryImageContent(stream, new RectI(0, 0, 8, 8))), "The typed comparison must use the equality operator");
        }

        #endregion

        #region FileImageContent

        [TestMethod()]
        public void FileImageContent_BlankPath_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => new FileImageContent(null));
            Assert.Throws<ArgumentException>(() => new FileImageContent(" "));
            Assert.Throws<ArgumentException>(() => new FileImageContent(@"Resources\", " "));
        }

        [TestMethod()]
        public void FileImageContent_MissingPath_ShouldThrowFileNotFound()
        {
            var ex = Assert.Throws<FileNotFoundException>(() => new FileImageContent(@"Resources\missing.png"));

            Assert.AreEqual(FileNotFoundMessage, ex.Message, "The missing file must be reported");
        }

        [TestMethod()]
        public void FileImageContent_ShouldResolveTheFirstFoundPath()
        {
            var content = new FileImageContent(ImagePath);
            var fromFolder = new FileImageContent(@"Resources", "Font.png", new RectI(0, 0, 8, 8));

            Assert.AreEqual(1, content.Count, "A single image content always reports one image");
            Assert.AreEqual($"Path: {ImagePath};", content.ToString(), "The description must report the resolved path");
            Assert.AreEqual(content.GetResourceKey(), fromFolder.GetResourceKey(), "Both constructors must resolve the same image");
            Assert.IsNull(content.Name, "The name is only set when the resource is created");
        }

        [TestMethod()]
        public void FileImageContent_Equality_ShouldComparePathAndCropRectangle()
        {
            var content = new FileImageContent(ImagePath);
            var sameContent = new FileImageContent(ImagePath);
            var cropped = new FileImageContent(ImagePath, new RectI(0, 0, 8, 8));
            var otherPath = new FileImageContent(@"Resources\FontBad.png");

            Assert.IsTrue(content == sameContent, "The same path and crop must be equal");
            Assert.IsFalse(content == cropped, "The crop rectangle must take part in the comparison");
            Assert.IsTrue(content != cropped, "The not equal operator must be the negation of the equality");
            Assert.IsTrue(content.Equals((object)sameContent), "The object comparison must compare the path");
            Assert.IsFalse(content.Equals((object)otherPath), "A different path must not be equal");
            Assert.IsFalse(content.Equals((object)null), "A null object must not be equal");
        }

        #endregion

        #region FileArrayImageContent

        [TestMethod()]
        public void FileArrayImageContent_ShouldResolveThePathList()
        {
            var fromPaths = new FileArrayImageContent([ImagePath, @"Resources\FontBad.png"]);
            var fromPath = new FileArrayImageContent(ImagePath);
            var fromFolder = new FileArrayImageContent(@"Resources", ["Font.png", "FontBad.png"]);

            Assert.AreEqual(2, fromPaths.Count, "Every specified path must be kept");
            Assert.AreEqual(1, fromPath.Count, "A single path content reports one image");
            Assert.AreEqual(fromPaths.GetResourceKey(), fromFolder.GetResourceKey(), "Both constructors must resolve the same images");
            Assert.IsNull(fromPaths.Name, "The name is only set when the resource is created");
        }

        [TestMethod()]
        public void FileArrayImageContent_BlankPath_ShouldThrow()
        {
            Assert.Throws<ArgumentException>(() => new FileArrayImageContent((string)null));
            Assert.Throws<ArgumentException>(() => new FileArrayImageContent(" "));
            Assert.Throws<ArgumentException>(() => new FileArrayImageContent(@"Resources", " "));
            Assert.Throws<FileNotFoundException>(() => new FileArrayImageContent(@"Resources\missing.png"));
            Assert.Throws<FileNotFoundException>(() => new FileArrayImageContent(@"Resources", ["missing.png"]));
        }

        [TestMethod()]
        public void FileArrayImageContent_PathList_ShouldValidateTheArray()
        {
            Assert.Throws<ArgumentNullException>(() => new FileArrayImageContent((string[])null));
            Assert.Throws<ArgumentNullException>(() => new FileArrayImageContent(@"Resources", (string[])null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FileArrayImageContent([null, null]));
        }

        [TestMethod()]
        public void FileArrayImageContent_ToString_ShouldTruncateLongPathLists()
        {
            var shortList = new FileArrayImageContent([ImagePath]);
            var longList = new FileArrayImageContent([ImagePath, @"Resources\FontBad.png", "third.png", "fourth.png"]);

            Assert.Contains("Path array [1]", shortList.ToString(), "The short list must report its count");
            Assert.DoesNotContain("[...]", shortList.ToString(), "A short list must not be truncated");
            Assert.Contains("Path array [4]", longList.ToString(), "The long list must report its count");
            Assert.Contains("[...]", longList.ToString(), "Only the first paths must be listed");
        }

        [TestMethod()]
        public void FileArrayImageContent_Equality_ShouldComparePathsAndCropRectangle()
        {
            var content = new FileArrayImageContent([ImagePath]);
            var sameContent = new FileArrayImageContent([ImagePath]);
            var otherPaths = new FileArrayImageContent([@"Resources\FontBad.png"]);

            Assert.IsTrue(content == sameContent, "The same paths must be equal");
            Assert.IsFalse(content == otherPaths, "Different paths must not be equal");
            Assert.IsTrue(content != otherPaths, "The not equal operator must be the negation of the equality");
            Assert.IsTrue(content.Equals((object)sameContent), "The object comparison must compare the paths");
            Assert.IsFalse(content.Equals((object)otherPaths), "Different paths must not be equal");
            Assert.IsFalse(content.Equals("not a content"), "Any other object must not be equal");
        }

        #endregion

        #region MemoryArrayImageContent

        [TestMethod()]
        public void MemoryArrayImageContent_ShouldDescribeItsStreams()
        {
            using var first = ImageStream();
            using var second = ImageStream();
            var content = new MemoryArrayImageContent([first, second]);

            Assert.AreEqual(2, content.Count, "Every stream must be counted");
            Assert.AreEqual("Stream array: 2 elements;", content.ToString(), "The description must report the stream count");
            Assert.IsNull(content.Name, "The name is only set when the resource is created");
        }

        [TestMethod()]
        public void MemoryArrayImageContent_StreamList_ShouldValidateTheArray()
        {
            Assert.Throws<ArgumentNullException>(() => new MemoryArrayImageContent(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MemoryArrayImageContent([null, null]));
        }

        [TestMethod()]
        public void MemoryArrayImageContent_Equality_ShouldCompareStreamsAndCropRectangle()
        {
            using var first = ImageStream();
            using var second = ImageStream();
            var content = new MemoryArrayImageContent([first]);
            var sameContent = new MemoryArrayImageContent([first]);
            var otherStreams = new MemoryArrayImageContent([second]);
            var cropped = new MemoryArrayImageContent([first], new RectI(0, 0, 8, 8));

            Assert.IsTrue(content == sameContent, "The same streams must be equal");
            Assert.IsFalse(content == otherStreams, "Different streams must not be equal");
            Assert.IsTrue(content != cropped, "The crop rectangle must take part in the comparison");
            Assert.IsTrue(content.Equals((object)sameContent), "The object comparison must compare the streams");
            Assert.IsFalse(content.Equals((object)otherStreams), "Different streams must not be equal");
            Assert.IsFalse(content.Equals((object)null), "A null object must not be equal");
        }

        #endregion

        #region MemoryCubicImageContent

        [TestMethod()]
        public void MemoryCubicImageContent_NullStream_ShouldThrow()
        {
            var ex = Assert.Throws<ArgumentNullException>(() => new MemoryCubicImageContent(null));

            Assert.AreEqual("stream", ex.ParamName, "The stream parameter must be the reported one");
        }

        [TestMethod()]
        public void MemoryCubicImageContent_Faces_ShouldAcceptOnlySixFaces()
        {
            using var stream = ImageStream();

            Assert.Throws<ArgumentException>(() => new MemoryCubicImageContent(stream, new RectI[3]));
            Assert.IsNotNull(new MemoryCubicImageContent(stream, null), "No faces must be allowed");
            Assert.IsNotNull(new MemoryCubicImageContent(stream, []), "An empty face list must be allowed");
            Assert.IsNotNull(new MemoryCubicImageContent(stream, new RectI[6]), "Six faces must be allowed");
        }

        [TestMethod()]
        public void MemoryCubicImageContent_ShouldDescribeItsStream()
        {
            using var stream = ImageStream();
            var content = new MemoryCubicImageContent(stream);

            Assert.AreEqual(1, content.Count, "A cubic content always reports one image");
            Assert.AreEqual($"Stream cubic: {stream.Length} bytes;", content.ToString(), "The description must report the stream length");
            Assert.IsNull(content.Name, "The name is only set when the resource is created");
        }

        [TestMethod()]
        public void MemoryCubicImageContent_Equality_ShouldCompareStreamAndFaces()
        {
            using var stream = ImageStream();
            using var otherStream = ImageStream();
            var content = new MemoryCubicImageContent(stream);
            var sameContent = new MemoryCubicImageContent(stream);
            var otherFaces = new MemoryCubicImageContent(stream, new RectI[6]);

            Assert.IsTrue(content == sameContent, "The same stream and faces must be equal");
            Assert.IsFalse(content == otherFaces, "The faces must take part in the comparison");
            Assert.IsTrue(content != new MemoryCubicImageContent(otherStream), "A different stream must not be equal");
            Assert.IsTrue(content.Equals((object)sameContent), "The object comparison must compare the faces");
            Assert.IsFalse(content.Equals((object)otherFaces), "Different faces must not be equal");
            Assert.IsFalse(content.Equals("not a content"), "Any other object must not be equal");
        }

        #endregion

        #region FileCubicImageContent

        [TestMethod()]
        public void FileCubicImageContent_ShouldResolveThePath()
        {
            var content = new FileCubicImageContent(ImagePath, null);
            var fromFolder = new FileCubicImageContent(@"Resources", "Font.png");

            Assert.AreEqual(1, content.Count, "A cubic content always reports one image");
            Assert.AreEqual($"Cubic Path: {ImagePath};", content.ToString(), "The description must report the resolved path");
            Assert.AreEqual(content.GetResourceKey(), fromFolder.GetResourceKey(), "Both constructors must resolve the same image");
            Assert.IsNull(content.Name, "The name is only set when the resource is created");
        }

        [TestMethod()]
        public void FileCubicImageContent_ShouldValidateTheArguments()
        {
            Assert.Throws<ArgumentException>(() => new FileCubicImageContent(null, null));
            Assert.Throws<ArgumentException>(() => new FileCubicImageContent(@"Resources", " ", null));
            Assert.Throws<ArgumentException>(() => new FileCubicImageContent(ImagePath, new RectI[3]));
            Assert.Throws<ArgumentException>(() => new FileCubicImageContent(@"Resources", "Font.png", new RectI[3]));
            Assert.Throws<FileNotFoundException>(() => new FileCubicImageContent(@"Resources\missing.png", null));
            Assert.Throws<FileNotFoundException>(() => new FileCubicImageContent(@"Resources", "missing.png", null));
        }

        [TestMethod()]
        public void FileCubicImageContent_Equality_ShouldComparePathAndFaces()
        {
            var content = new FileCubicImageContent(ImagePath, null);
            var sameContent = new FileCubicImageContent(ImagePath, null);
            var otherFaces = new FileCubicImageContent(ImagePath, new RectI[6]);

            Assert.IsTrue(content == sameContent, "The same path and faces must be equal");
            Assert.IsFalse(content == otherFaces, "The faces must take part in the comparison");
            Assert.IsTrue(content != otherFaces, "The not equal operator must be the negation of the equality");
            Assert.IsTrue(content.Equals((object)sameContent), "The object comparison must compare the faces");
            Assert.IsFalse(content.Equals((object)otherFaces), "Different faces must not be equal");
            Assert.IsFalse(content.Equals((object)null), "A null object must not be equal");
        }

        #endregion
    }
}