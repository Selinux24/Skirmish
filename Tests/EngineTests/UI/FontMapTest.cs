using Engine;
using Engine.BuiltIn.Format;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;

namespace EngineTests.UI
{
    /// <remarks>
    /// FontMap.FromFamily caches the created maps in the process wide FontMapCache, and clearing
    /// that cache disposes them, so this class must not run in parallel with the other font tests
    /// </remarks>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class FontMapTest
    {
        public TestContext TestContext { get; set; }

        const string p1 = "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Suspendisse sed elementum massa, ac porta nibh. Nullam bibendum id orci ut sollicitudin. Maecenas at augue venenatis, sollicitudin dui ac, pulvinar lacus. Fusce quis metus vitae lorem feugiat porttitor. Aliquam finibus nunc vel facilisis placerat. Duis molestie dignissim condimentum. Integer suscipit finibus dolor ac volutpat. Donec iaculis arcu ac erat tincidunt, non venenatis ligula pulvinar.";
        const string p2 = "Phasellus vulputate, ligula vel congue feugiat, risus mi maximus elit, nec elementum ligula est ac felis. Sed bibendum vel sem sed lobortis. Etiam magna tortor, sollicitudin non nisi sollicitudin, condimentum gravida ligula. Sed et massa ac libero gravida porta vitae a risus. Nulla facilisi. Phasellus nec bibendum odio, pulvinar consectetur est. Curabitur in dolor vitae risus laoreet mattis. Phasellus malesuada eget nulla sit amet maximus. Fusce egestas nulla nunc, ut volutpat quam auctor varius. Nullam ultrices ultrices feugiat.";
        const string p3 = "Sed laoreet nulla vel lobortis pharetra. Aliquam erat volutpat. Quisque mollis dui id metus viverra pharetra. In ac dignissim lectus, et pharetra est. Maecenas dignissim ut elit sit amet pretium. Cras elementum tortor id justo tristique scelerisque. Curabitur non tellus lectus. Pellentesque sem nulla, lacinia quis semper nec, bibendum sit amet metus.";
        const string p4 = "Vestibulum aliquam lectus eros, non sodales nisi efficitur ac. Curabitur lacinia arcu in tortor laoreet bibendum. Donec gravida in est sit amet placerat. Vestibulum vitae volutpat magna, id malesuada mi. Maecenas nisi tellus, viverra at nulla quis, rhoncus porttitor mauris. Nunc molestie imperdiet libero in fringilla. Phasellus lacinia imperdiet lectus sit amet fermentum. Nulla gravida odio risus, id luctus est volutpat sit amet. Donec a dignissim lectus. Integer suscipit sem eu justo cursus semper. Nulla turpis elit, suscipit sit amet lectus in, dignissim maximus elit. Cras imperdiet, elit vel consequat dictum, nibh diam interdum diam, ut malesuada sem justo at augue.";
        const string p5 = "Morbi at elit quis quam auctor congue eu a eros. Praesent aliquam erat mi, ut suscipit metus sagittis id. Phasellus at ligula ante. Curabitur at turpis tincidunt, pellentesque nisl in, consectetur risus. Vestibulum a sollicitudin mi. Vivamus cursus vitae diam at suscipit. Integer congue justo quis tempus sodales. Nullam porttitor sapien ac ante sagittis scelerisque. Vivamus tristique neque eget fermentum tincidunt. Sed molestie at odio id lobortis.";

        static readonly int p1Size = p1.Replace(Environment.NewLine, "").Replace(" ", "").Length;
        static readonly int p2Size = p2.Replace(Environment.NewLine, "").Replace(" ", "").Length;
        static readonly int p3Size = p3.Replace(Environment.NewLine, "").Replace(" ", "").Length;
        static readonly int p4Size = p4.Replace(Environment.NewLine, "").Replace(" ", "").Length;
        static readonly int p5Size = p5.Replace(Environment.NewLine, "").Replace(" ", "").Length;

        static Game game;
        static FontMap<VertexFont> font;

        const string fontImgResource = "Font.png";
        const string fontMapResource = "Font.txt";
        static FontMap<VertexFont> fontMapped;

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Unit testing game");

            font = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 10, FontMapStyles.Regular);

            var fontMapping = new FontMapping()
            {
                ImageFile = fontImgResource,
                MapFile = fontMapResource,
            };

            fontMapped = FontMap<VertexFont>.FromMap(game, "resources", fontMapping);
        }

        [TestMethod()]
        public void MapSentenceSimpleTest()
        {
            const string sample = "Hello world!";

            int sampleSize = sample.Replace(Environment.NewLine, "").Replace(" ", "").Length;

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(100);

            font.MapSentence(sentence, false, 1000, ref desc);

            Assert.AreEqual(sampleSize * 4, (int)desc.VertexCount);
            Assert.AreEqual(sampleSize * 6, (int)desc.IndexCount);
            Assert.AreEqual(Vector3.Zero, desc.Vertices[0].Position);
        }
        [TestMethod()]
        public void MapSentenceLinesTest()
        {
            const string sample = @"Hello world!
I'm the next line";

            int sampleSize = sample.Replace(Environment.NewLine, "").Replace(" ", "").Length;

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(100);

            font.MapSentence(sentence, false, 1000, ref desc);

            Assert.AreEqual(sampleSize * 4, (int)desc.VertexCount);
            Assert.AreEqual(sampleSize * 6, (int)desc.IndexCount);
            Assert.AreEqual(Vector3.Zero, desc.Vertices[0].Position);
        }
        [TestMethod()]
        public void MapSentenceParagrafsTest()
        {
            const string sample = @$"{p1}

{p2}

{p3}

{p4}

{p5}";

            int sampleSize = sample.Replace(Environment.NewLine, "").Replace(" ", "").Length;

            int height = (int)font.GetSpaceSize().Y;

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(5000);
            font.MapSentence(sentence, false, float.MaxValue, ref desc);

            Assert.AreEqual(sampleSize * 4, (int)desc.VertexCount);
            Assert.AreEqual(sampleSize * 6, (int)desc.IndexCount);

            int index = 0;
            Assert.AreEqual(new Vector3(0, 0, 0), desc.Vertices[index].Position);
            index += p1Size * 4;
            Assert.AreEqual(new Vector3(0, -height, 0), desc.Vertices[index].Position);
            index += p2Size * 4;
            Assert.AreEqual(new Vector3(0, -height * 2, 0), desc.Vertices[index].Position);
            index += p3Size * 4;
            Assert.AreEqual(new Vector3(0, -height * 3, 0), desc.Vertices[index].Position);
            index += p4Size * 4;
            Assert.AreEqual(new Vector3(0, -height * 4, 0), desc.Vertices[index].Position);
            index += p5Size * 4;
            Assert.AreEqual(new Vector3(0, 0, 0), desc.Vertices[index].Position);
        }
        [TestMethod()]
        public void MapSentenceParagrafsInRectTest()
        {
            const string sample = @$"{p1}

{p2}

{p3}

{p4}

{p5}";

            int sampleSize = sample.Replace(Environment.NewLine, "").Replace(" ", "").Length;

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(5000);
            font.MapSentence(sentence, false, 500, ref desc);

            Assert.AreEqual(sampleSize * 4, (int)desc.VertexCount);
            Assert.AreEqual(sampleSize * 6, (int)desc.IndexCount);

            int index = 0;
            Assert.AreEqual(0, desc.Vertices[index].Position.X);
            index += p1Size * 4;
            Assert.AreEqual(0, desc.Vertices[index].Position.X);
            index += p2Size * 4;
            Assert.AreEqual(0, desc.Vertices[index].Position.X);
            index += p3Size * 4;
            Assert.AreEqual(0, desc.Vertices[index].Position.X);
            index += p4Size * 4;
            Assert.AreEqual(0, desc.Vertices[index].Position.X);
            index += p5Size * 4;
            Assert.AreEqual(0, desc.Vertices[index].Position.X);

            var size = desc.GetSize();
            Assert.IsLessThanOrEqualTo(500 + font.GetSpaceSize().X, size.X);
        }
        [TestMethod()]
        public void MapSentenceMappedInRectTest()
        {
            const string sample = @"Letters by Mara";
            float width = 1000;

            int sampleSize = sample.Replace(Environment.NewLine, "").Replace(" ", "").Length;

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(15);
            fontMapped.MapSentence(sentence, false, width, ref desc);

            Assert.AreEqual(sampleSize * 4, (int)desc.VertexCount);
            Assert.AreEqual(sampleSize * 6, (int)desc.IndexCount);
        }
        [TestMethod()]
        public void MapSentenceSizeErrorTest()
        {
            const string sample = "Hello world!";

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(5);

            font.MapSentence(sentence, false, 1000, ref desc);

            Assert.AreEqual(5 * 4, (int)desc.VertexCount);
            Assert.AreEqual(5 * 6, (int)desc.IndexCount);
            Assert.AreEqual(Vector3.Zero, desc.Vertices[0].Position);
        }
        [TestMethod()]
        public void FromMapCacheHitTest()
        {
            //FromMap does not register into the cache, so add the existing mapped font manually
            FontMapCache<VertexFont>.Add(fontMapped);

            var mapping = new FontMapping()
            {
                ImageFile = fontImgResource,
                MapFile = fontMapResource,
            };

            var cached = FontMap<VertexFont>.FromMap(game, "resources", mapping);

            Assert.AreSame(fontMapped, cached);
        }
        [TestMethod()]
        public void FromMapBadMapFileTest()
        {
            var mapping = new FontMapping()
            {
                ImageFile = "FontBad.png",
                MapFile = "FontBad.txt",
            };

            var badFont = FontMap<VertexFont>.FromMap(game, "resources", mapping);
            Assert.IsNotNull(badFont);
            Assert.AreEqual(4, (int)badFont.GetSpaceSize().Y);

            //Only 'a' is fully mapped; 'b' and 'c' are discarded as unmapped
            var sentence = new FontMapParsedSentence()
            {
                Text = "abc",
                Parts = ["abc"],
                Colors = [],
                ShadowColors = [],
            };

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(100);
            Assert.IsTrue(badFont.MapSentence(sentence, false, 1000, ref desc));
            Assert.AreEqual(4, (int)desc.VertexCount);
        }
        [TestMethod()]
        public void MapSentenceEmptyPartTest()
        {
            var mapping = new FontMapping()
            {
                ImageFile = "FontBad.png",
                MapFile = "FontBad.txt",
            };

            var badFont = FontMap<VertexFont>.FromMap(game, "resources", mapping);

            var sentence = new FontMapParsedSentence()
            {
                Text = "a d",
                Parts = ["a", "", "d"],
                Colors = [],
                ShadowColors = [],
            };

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(100);
            Assert.IsTrue(badFont.MapSentence(sentence, false, 1000, ref desc));
            Assert.AreEqual(8, (int)desc.VertexCount);
        }
        [TestMethod()]
        public void FromFamilyNotFoundTest()
        {
            var result = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "NoSuchFontFamilyXyz", 10, FontMapStyles.Regular);

            Assert.IsNull(result);
        }
        [TestMethod()]
        public void FontMapToStringTest()
        {
            var mapping = new FontMapping()
            {
                ImageFile = "FontBad.png",
                MapFile = "FontBad.txt",
            };

            var badFont = FontMap<VertexFont>.FromMap(game, "resources", mapping);

            Assert.AreEqual(Path.Combine("resources", "FontBad.png") + " 0 Regular", badFont.ToString());
        }
        [TestMethod()]
        public void MappedSpaceAdvanceFallbackTest()
        {
            //Font.txt packs the space cell in an 80 wide box and declares no advance, so the estimate
            //from the cell width is kept
            const float spaceWidth = 780f - 700f;

            Assert.AreEqual(spaceWidth - MathF.Sqrt(spaceWidth), fontMapped.GetSpaceSize().X, 0.0001f);
        }
        [TestMethod()]
        public void ExplicitAdvanceIsUsedTest()
        {
            using var fontMap = CreateMap((' ', new FontMapChar() { Width = 80f, Height = 165.5f, Advance = 7f }));

            Assert.AreEqual(7f, fontMap.GetSpaceSize().X, 0.0001f);
        }
        [TestMethod()]
        public void MonospacedMapUsesCellAdvanceTest()
        {
            using var fontMap = CreateMap(
                (' ', new FontMapChar() { Width = 12f, Height = 16f }),
                ('A', new FontMapChar() { Width = 12f, Height = 16f }),
                ('B', new FontMapChar() { Width = 12f, Height = 16f }));

            Assert.AreEqual(12f, fontMap.GetSpaceSize().X, 0.0001f);
        }
        [TestMethod()]
        public void ProportionalMapKeepsCellEstimateTest()
        {
            const float spaceWidth = 12f;

            using var fontMap = CreateMap(
                (' ', new FontMapChar() { Width = spaceWidth, Height = 16f }),
                ('A', new FontMapChar() { Width = 12f, Height = 16f }),
                ('B', new FontMapChar() { Width = 20f, Height = 16f }));

            Assert.AreEqual(spaceWidth - MathF.Sqrt(spaceWidth), fontMap.GetSpaceSize().X, 0.0001f);
        }
        [TestMethod()]
        public void WrappedPartsStayOnTheLineGridTest()
        {
            const string sample = "aaaa bbbb cccc dddd eeee ffff gggg hhhh iiii jjjj";

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(100);
            Assert.IsTrue(font.MapSentence(sentence, false, 40, ref desc));

            var lineStep = (int)font.GetSpaceSize().Y;

            Assert.IsGreaterThan(0, lineStep, "The font must report a line height");
            Assert.IsGreaterThan(8, (int)desc.VertexCount, "The sample must wrap to more than one line");

            //Characters are mapped in groups of four vertices, the highest one being the line top
            for (int index = 0; index < desc.VertexCount; index += 4)
            {
                var lineTop = float.NegativeInfinity;

                for (int offset = 0; offset < 4; offset++)
                {
                    lineTop = MathF.Max(lineTop, desc.Vertices[index + offset].Position.Y);
                }

                var remainder = MathF.Abs(lineTop) % lineStep;

                Assert.IsTrue(
                    remainder < 0.001f || MathF.Abs(remainder - lineStep) < 0.001f,
                    $"Character at index {index / 4} has its top at Y={lineTop}, off the {lineStep} pixel line grid");
            }
        }

        [TestMethod()]
        public void WrappedLinesStartAtZeroToBeCenteredTest()
        {
            //The advances are fractional, so a wrap can land the cursor on a fractional X. The glyphs
            //are snapped to whole pixels and the per-line centering finds the line breaks at X=0, so the
            //wrap must shift the part by the same snapped value; otherwise the wrapped line would start
            //at a nonzero X and the lines would no longer be centered independently
            const string sample = "aaaa bbbb cccc dddd eeee ffff gggg hhhh iiii jjjj kkkk llll mmmm nnnn oooo pppp";

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(200);
            Assert.IsTrue(font.MapSentence(sentence, false, 40, ref desc));

            float previousTop = float.PositiveInfinity;
            int lines = 0;

            for (int index = 0; index < desc.VertexCount; index += 4)
            {
                var top = float.NegativeInfinity;
                var left = float.MaxValue;

                for (int offset = 0; offset < 4; offset++)
                {
                    top = MathF.Max(top, desc.Vertices[index + offset].Position.Y);
                    left = MathF.Min(left, desc.Vertices[index + offset].Position.X);
                }

                if (MathF.Abs(top - previousTop) > 0.001f)
                {
                    previousTop = top;
                    lines++;

                    Assert.AreEqual(0f, left, 0.001f, $"Line {lines} starts at X={left}, it must start at 0 to be centered independently");
                }
            }

            Assert.IsGreaterThan(1, lines, "The sample must wrap to more than one line");
        }

        [TestMethod()]
        public void GlyphsSnapToIntegerPixelsTest()
        {
            const string sample = "aaaa bbbb cccc dddd eeee ffff gggg hhhh iiii jjjj";

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(100);
            Assert.IsTrue(font.MapSentence(sentence, false, 40, ref desc));

            Assert.IsGreaterThan(8, (int)desc.VertexCount, "The sample must wrap to more than one line");

            //The advances are fractional, so every glyph is snapped to a pixel to keep the
            //point sampler from shifting characters a subpixel up or down. Only the glyph origin
            //is snapped, the cell size keeps its measured fractional extent
            for (int index = 0; index < desc.VertexCount; index += 4)
            {
                var glyphLeft = float.MaxValue;
                var glyphTop = float.NegativeInfinity;

                for (int offset = 0; offset < 4; offset++)
                {
                    var position = desc.Vertices[index + offset].Position;

                    glyphLeft = MathF.Min(glyphLeft, position.X);
                    glyphTop = MathF.Max(glyphTop, position.Y);
                }

                Assert.AreEqual(0f, glyphLeft - MathF.Round(glyphLeft), 0.001f, $"Character at index {index / 4} starts at a fractional X={glyphLeft}");
                Assert.AreEqual(0f, glyphTop - MathF.Round(glyphTop), 0.001f, $"Character at index {index / 4} starts at a fractional Y={glyphTop}");
            }
        }

        /// <summary>
        /// Creates an in memory font map, as the ones loaded from an image do not declare advance
        /// </summary>
        private static FontMap<VertexFont> CreateMap(params (char Key, FontMapChar Chr)[] chars)
        {
            var map = new Dictionary<char, FontMapChar>();

            foreach (var (Key, Chr) in chars)
            {
                map.Add(Key, Chr);
            }

            var fontMap = new FontMap<VertexFont>(new FontMapDescription()
            {
                FontName = "InMemoryMap",
                FontSize = 10f,
                FontStyle = FontMapStyles.Regular,
                Map = map,
                TextureWidth = 256,
                TextureHeight = 256,
            });

            fontMap.Initialize(game);

            return fontMap;
        }
    }
}
