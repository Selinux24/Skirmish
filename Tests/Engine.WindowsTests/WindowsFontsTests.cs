using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace Engine.WindowsTests
{
    /// <summary>
    /// Tests for the WindowsFonts helper
    /// </summary>
    /// <remarks>
    /// Font family parsing and lookup are exercised deterministically: family string
    /// splitting/trimming, blank and unknown-name handling against installed families,
    /// and building a font map from an installed family through the GDI+ pipeline.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class WindowsFontsTests
    {
        public TestContext TestContext { get; set; }

        static WindowsFonts fonts;

        [TestInitialize]
        public void SetupTest()
        {
            fonts = new WindowsFonts();
        }

        static string[] ParseFontFamilies(string fontFamily)
        {
            var method = typeof(WindowsFonts).GetMethod("ParseFontFamilies", BindingFlags.NonPublic | BindingFlags.Static);

            Assert.IsNotNull(method, "WindowsFonts.ParseFontFamilies not found");

            return (string[])method.Invoke(null, [fontFamily]);
        }

        static string BundledFontPath => Path.Combine(AppContext.BaseDirectory, "Fonts", "CaviarDreams.ttf");

        [TestMethod]
        public void ParseFontFamilies_ShouldSplitAndTrim()
        {
            string[] families = ParseFontFamilies("Arial, Calibri ,  Verdana");

            Assert.HasCount(3, families);
            Assert.AreEqual("Arial", families[0]);
            Assert.AreEqual("Calibri", families[1]);
            Assert.AreEqual("Verdana", families[2]);
        }

        [TestMethod]
        public void ParseFontFamilies_ShouldReturnEmptyForBlank()
        {
            Assert.IsEmpty(ParseFontFamilies(" , "));
        }

        [TestMethod]
        public void FindFonts_ShouldReturnNullForBlank()
        {
            Assert.IsNull(fonts.FindFonts(null));
            Assert.IsNull(fonts.FindFonts("   "));
        }

        [TestMethod]
        public void FindFonts_ShouldReturnInstalledFont()
        {
            Assert.IsNotEmpty(FontFamily.Families, "No installed font families available");

            string name = FontFamily.Families[0].Name;

            Assert.AreEqual(name, fonts.FindFonts(name));
        }

        [TestMethod]
        public void FindFonts_ShouldReturnNullForUnknown()
        {
            Assert.IsNull(fonts.FindFonts("ZzNoSuchFont_Xyz"));
        }

        [TestMethod]
        public void FromFamilyName_ShouldBuildFontMap()
        {
            string name = FontFamily.Families[0].Name;
            //Small max texture size forces a line wrap so the measured map height is
            //non-zero (height is only accumulated when a line wraps)
            var mapParams = new FontMapProcessParameters()
            {
                MaxTextureSize = 15,
                LineSeparationPixels = 2,
                CharSeparationThr = 0.25f,
            };

            var description = fonts.FromFamilyName(
                FontMapKeycodeGenerator.Custom(['A', 'B', 'C']),
                mapParams,
                name,
                16f,
                FontMapStyles.Regular);

            Assert.AreEqual(name, description.FontName);
            Assert.HasCount(4, description.Map);
            Assert.IsGreaterThan(0, description.TextureWidth);
            Assert.IsGreaterThan(0, description.TextureHeight);
            Assert.IsGreaterThan(0, description.ImageStream.Length);
        }

        [TestMethod]
        public void ParseFontFamilies_ShouldReturnEmptyForEmptyString()
        {
            //Empty input takes the early-return branch before any trimming filter
            Assert.IsEmpty(ParseFontFamilies(string.Empty));
        }

        [TestMethod]
        public void GetFromFileFontName_ShouldReturnFamilyName()
        {
            string familyName = fonts.GetFromFileFontName(BundledFontPath);

            Assert.IsNotEmpty(familyName);
        }

        [TestMethod]
        public void FromFile_ShouldBuildFontMap()
        {
            string familyName = fonts.GetFromFileFontName(BundledFontPath);
            //Small max texture size forces a line wrap so the measured map height is non-zero
            var mapParams = new FontMapProcessParameters()
            {
                MaxTextureSize = 15,
                LineSeparationPixels = 2,
                CharSeparationThr = 0.25f,
            };

            var description = fonts.FromFile(
                FontMapKeycodeGenerator.Custom(['A', 'B', 'C']),
                mapParams,
                BundledFontPath,
                16f,
                FontMapStyles.Regular);

            Assert.AreEqual(familyName, description.FontName);
            Assert.HasCount(4, description.Map);
            Assert.IsGreaterThan(0, description.TextureWidth);
            Assert.IsGreaterThan(0, description.TextureHeight);
            Assert.IsGreaterThan(0, description.ImageStream.Length);
        }

        [TestMethod]
        public void WriteBmp32_ShouldProduceDecodableBitmap()
        {
            using var bmp = new Bitmap(4, 3, PixelFormat.Format32bppArgb);
            using (var gra = System.Drawing.Graphics.FromImage(bmp))
            {
                gra.Clear(Color.FromArgb(255, 10, 20, 30));
            }

            using var stream = new MemoryStream();
            var method = typeof(WindowsFonts).GetMethod("WriteBmp32", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method, "WindowsFonts.WriteBmp32 not found");
            method.Invoke(null, [bmp, stream]);

            stream.Position = 0;
            using var decoded = new Bitmap(stream);

            Assert.AreEqual(4, decoded.Width);
            Assert.AreEqual(3, decoded.Height);

            Color pixel = decoded.GetPixel(1, 1);
            Assert.AreEqual(10, pixel.R);
            Assert.AreEqual(20, pixel.G);
            Assert.AreEqual(30, pixel.B);
        }
    }
}