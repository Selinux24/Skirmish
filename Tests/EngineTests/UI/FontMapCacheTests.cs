using Engine;
using Engine.BuiltIn.Format;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the font map cache
    /// </summary>
    /// <remarks>
    /// The cache is an internal static bag of font maps used by the font map factories to
    /// avoid rebuilding the same font twice, so the tests reach it through reflection and
    /// exercise the add, lookup and clear behaviours
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapCacheTests
    {
        public TestContext TestContext { get; set; }

        static Game game;

        static readonly Type CacheType = typeof(FontMap<VertexFont>).Assembly
            .GetType("Engine.UI.FontMapCache`1")
            .MakeGenericType(typeof(VertexFont));

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");

            CacheClear();
        }

        [TestCleanup]
        public void CleanupTest()
        {
            CacheClear();
        }

        static void CacheAdd(FontMap<VertexFont> map)
        {
            CacheType.GetMethod("Add").Invoke(null, [map]);
        }

        static FontMap<VertexFont> CacheGetByName(string fontName)
        {
            return (FontMap<VertexFont>)CacheType.GetMethod("Get", [typeof(string)]).Invoke(null, [fontName]);
        }

        static FontMap<VertexFont> CacheGetByFamily(string fontFamily, float size, FontMapStyles style)
        {
            return (FontMap<VertexFont>)CacheType.GetMethod("Get", [typeof(string), typeof(float), typeof(FontMapStyles)]).Invoke(null, [fontFamily, size, style]);
        }

        static void CacheClear()
        {
            CacheType.GetMethod("Clear").Invoke(null, null);
        }

        /// <summary>
        /// A lookup of an unknown font name must return null
        /// </summary>
        [TestMethod()]
        public void Get_UnknownName_ShouldReturnNull()
        {
            // Act and assert
            Assert.IsNull(CacheGetByName("does-not-exist"), "An unknown font name must return null");
            Assert.IsNull(CacheGetByFamily("does-not-exist", 10f, FontMapStyles.Regular), "An unknown family must return null");
        }

        /// <summary>
        /// A map added to the cache must be found by its font name
        /// </summary>
        [TestMethod()]
        public void Add_ShouldBeFoundByName()
        {
            // Arrange
            var map = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 10, FontMapStyles.Regular);

            // Act
            CacheAdd(map);
            var found = CacheGetByName(map.FontName);

            // Assert
            Assert.IsNotNull(found, "The added map must be found by name");
            Assert.AreSame(map, found, "The found map must be the added one");
        }

        /// <summary>
        /// The factory lookups must hit the cache for the same family, size and style
        /// </summary>
        [TestMethod()]
        public void FromFamily_ShouldReuseCachedMap()
        {
            // Act
            var first = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 10, FontMapStyles.Regular);
            var second = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 10, FontMapStyles.Regular);

            // Assert
            Assert.IsNotNull(first, "The first factory call must build a map");
            Assert.AreSame(first, second, "The second factory call must reuse the cached map");
        }

        /// <summary>
        /// A different size must miss the cache and build a new map
        /// </summary>
        [TestMethod()]
        public void FromFamily_DifferentSize_ShouldBuildNewMap()
        {
            // Act
            var first = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 10, FontMapStyles.Regular);
            var second = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 12, FontMapStyles.Regular);

            // Assert
            Assert.IsNotNull(first, "The first factory call must build a map");
            Assert.IsNotNull(second, "The second factory call must build a map");
            Assert.AreNotSame(first, second, "A different size must miss the cache");
        }

        /// <summary>
        /// The clear must empty the cache so the next lookup misses
        /// </summary>
        [TestMethod()]
        public void Clear_ShouldEmptyCache()
        {
            // Arrange
            var map = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 10, FontMapStyles.Regular);

            // Act
            CacheClear();

            // Assert
            Assert.IsNull(CacheGetByName(map.FontName), "The cleared cache must not find the map by name");
            Assert.IsNull(CacheGetByFamily(map.FontName, 10f, FontMapStyles.Regular), "The cleared cache must not find the map by family");
        }
    }
}