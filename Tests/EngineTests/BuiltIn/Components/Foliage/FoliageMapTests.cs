using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;

namespace EngineTests.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Tests for the foliage map
    /// </summary>
    /// <remarks>
    /// The foliage map is only built from a stream image, so the tests load the test font
    /// image, verify the pixel copy including the flipped last row and column, the relative
    /// conversion math and the post-disposition fallback values.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliageMapTests
    {
        const string ImagePath = @"Resources\Font.png";

        static Game game;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the image loader used by the foliage map, so it is built once per class and reused
            game ??= new Game("FoliageMap unit testing game");
        }

        static MemoryStream ImageStream()
        {
            byte[] data = File.ReadAllBytes(ImagePath);
            return new MemoryStream(data, 0, data.Length, true);
        }

        /// <summary>
        /// Converting a relative number must scale it between the magnitudes
        /// </summary>
        [TestMethod()]
        public void ConvertRelative_ShouldComputeKnownValues()
        {
            // Act && Assert
            Assert.AreEqual(0f, FoliageMap.ConvertRelative(0f, 1f, 0f, 1f), "Zero must map to zero");
            Assert.AreEqual(1f, FoliageMap.ConvertRelative(1f, 1f, 0f, 1f), "One must map to one");
            Assert.AreEqual(5f, FoliageMap.ConvertRelative(0.5f, 10f, 0f, 1f), "The scale factor must apply");
        }

        /// <summary>
        /// Loading from a stream must copy the pixels with the flipped last row and column
        /// </summary>
        [TestMethod()]
        public void FromStream_ShouldCopyPixelsWithFlip()
        {
            // Arrange
            using var probe = ImageStream();
            var bitmap = Game.Images.FromStream(probe);

            using var stream = ImageStream();
            var map = FoliageMap.FromStream(stream);

            try
            {
                // Act && Assert
                Assert.AreEqual(bitmap.Height, map.MaxX, "The max X must follow the bitmap height");
                Assert.AreEqual(bitmap.Width, map.MaxY, "The max Y must follow the bitmap width");
                Assert.AreEqual((Vector4)bitmap.GetPixel(0, 0), map.GetAbsolute(0, 0), "The first pixel must be copied");
                Assert.AreEqual((Vector4)bitmap.GetPixel(bitmap.Width - 1, bitmap.Height - 1), map.GetAbsolute(map.MaxX, map.MaxY), "The flipped corner must reuse the last real pixel");
            }
            finally
            {
                map.Dispose();
            }
        }

        /// <summary>
        /// The coordinate based getters must read the copied pixels
        /// </summary>
        [TestMethod()]
        public void Getters_ShouldReadCopiedPixels()
        {
            // Arrange
            using var probe = ImageStream();
            var bitmap = Game.Images.FromStream(probe);

            using var stream = ImageStream();
            var map = FoliageMap.FromStream(stream);

            try
            {
                // Act && Assert
                Assert.AreEqual((Vector4)bitmap.GetPixel(0, 0), map.Get(0f, 0f), "The relative origin must read the first pixel");
                Assert.AreEqual((Vector4)bitmap.GetPixel(0, 0), map.GetRelative(Vector3.Zero, Vector2.Zero, Vector2.One), "The relative source zero must read the first pixel");
            }
            finally
            {
                map.Dispose();
            }
        }

        /// <summary>
        /// The getters must return the white fallback after the disposition
        /// </summary>
        [TestMethod()]
        public void Getters_ShouldReturnFallbackAfterDispose()
        {
            // Arrange
            using var stream = ImageStream();
            var map = FoliageMap.FromStream(stream);
            var expected = new Vector4(0f, 0f, 0f, 1f);

            // Act
            map.Dispose();

            // Assert
            Assert.AreEqual(expected, map.Get(0.5f, 0.5f), "The relative getter must return the fallback");
            Assert.AreEqual(expected, map.GetAbsolute(0, 0), "The absolute getter must return the fallback");
            Assert.AreEqual(expected, map.GetRelative(Vector3.Zero, Vector2.Zero, Vector2.One), "The source relative getter must return the fallback");
        }

        /// <summary>
        /// Disposing must be repeatable
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldBeRepeatable()
        {
            // Arrange
            using var stream = ImageStream();
            var map = FoliageMap.FromStream(stream);

            // Act
            map.Dispose();
            map.Dispose();

            // Assert
            Assert.AreEqual(new Vector4(0f, 0f, 0f, 1f), map.GetAbsolute(0, 0), "A double disposition must stay safe");
        }
    }
}