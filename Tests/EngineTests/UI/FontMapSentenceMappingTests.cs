using Engine;
using Engine.BuiltIn.Format;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the sentence mapping guard branches of FontMap
    /// </summary>
    /// <remarks>
    /// The font map is shared through the process wide FontMapCache, which disposes its maps when
    /// cleared, so this class must not run in parallel with the other font tests
    /// </remarks>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapSentenceMappingTests
    {
        public TestContext TestContext { get; set; }

        static Game game;
        static FontMap<VertexFont> font;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Unit testing game");

            font = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 10, FontMapStyles.Regular);
        }
        /// <summary>
        /// Mapping a sentence without parts must succeed without touching the descriptor
        /// </summary>
        [TestMethod()]
        public void MapSentenceWithoutParts_ShouldSucceedWithoutChanges()
        {
            var sentence = new FontMapParsedSentence
            {
                Text = string.Empty,
                Parts = [],
                Colors = [],
                ShadowColors = [],
            };

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(10);

            Assert.IsTrue(font.MapSentence(sentence, false, 1000, ref desc));
            Assert.AreEqual(0u, desc.VertexCount);
            Assert.AreEqual(0u, desc.IndexCount);
        }
        /// <summary>
        /// When the first part does not fit into the given width, the mapping must keep the part
        /// in place and report the sentence as mapped (the part is retried on the next line)
        /// </summary>
        [TestMethod()]
        public void MapSentenceWithZeroWidth_ShouldKeepFirstPartInPlace()
        {
            var sentence = FontMapParser.ParseSentence("Hello", Color.White, Color.White);

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(10);

            //Zero width: the first part cannot fit, so it must remain at the initial position
            Assert.IsTrue(font.MapSentence(sentence, false, 0, ref desc));
            Assert.AreEqual(Vector3.Zero, desc.Vertices[0].Position);
        }
    }
}