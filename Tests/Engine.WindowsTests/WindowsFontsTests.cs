using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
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
    [ExcludeFromCodeCoverage]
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
    }
}