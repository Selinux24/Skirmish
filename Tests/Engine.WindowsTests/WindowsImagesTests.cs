using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsImages helper
    /// </summary>
    /// <remarks>
    /// Stream decoding and file saving are exercised deterministically: a generated PNG
    /// stream is converted to an engine Image of matching dimensions, and an engine Image
    /// is written to a temporary file that is verified and removed.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsImagesTests
    {
        public TestContext TestContext { get; set; }

        static WindowsImages images;

        [TestInitialize]
        public void SetupTest()
        {
            images = new WindowsImages();
        }

        [TestMethod]
        public void FromStream_ShouldDecodeBitmapToImage()
        {
            using var bitmap = new Bitmap(3, 2, PixelFormat.Format32bppArgb);
            using var stream = new MemoryStream();

            bitmap.Save(stream, ImageFormat.Png);
            stream.Position = 0;

            Image image = images.FromStream(stream);

            Assert.AreEqual(3, image.Width);
            Assert.AreEqual(2, image.Height);
        }

        [TestMethod]
        public void SaveToFile_ShouldWriteImageFile()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".png");

            try
            {
                images.SaveToFile(path, new Image(2, 2));

                Assert.IsTrue(File.Exists(path));
                Assert.IsGreaterThan(0, new FileInfo(path).Length);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}