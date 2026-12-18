using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Engine.UI;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace EngineTests.UI
{
    /// <summary>
    /// Reproduction tests for the intermittent text corruption bug
    /// (characters rendered missing one of their two triangles)
    /// </summary>
    /// <remarks>
    /// The bug: when the text (plus its shadow) exceeds the sentence descriptor capacity,
    /// FontMapSentenceDescriptor.Add silently drops data, and TextDrawer.Draw assumes that
    /// the shadow occupies exactly half of the index buffer (offset = indexDrawCount / 2).
    /// If the two halves do not contain the same characters, the shadow is drawn from a
    /// non-character boundary and each character ends up missing one of its triangles.
    /// <para>
    /// The shadow-split repro test is expected to FAIL while the bug is present,
    /// and to PASS once the fix is implemented.
    /// </para>
    /// <para>
    /// The font map is shared through the process wide FontMapCache, which disposes its maps when
    /// cleared, so this class must not run in parallel with the other font tests
    /// </para>
    /// </remarks>
    [TestClass()]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class TextCorruptionReproTests
    {
        public TestContext TestContext { get; set; }

        static Game game;
        static FontMap<VertexFont> font;

        const string sample = "The quick brown fox jumps over the lazy dog. 0123456789";

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Unit testing game");

            font = FontMap<VertexFont>.FromFamily(game, FontMapKeycodeGenerator.Default(), "Arial", 10, FontMapStyles.Regular);
        }

        /// <summary>
        /// Reproduces the corruption: a text that overflows the descriptor once mapped twice
        /// (text + shadow) is dropped atomically, so both halves must contain exactly the
        /// same characters, and the shadow draw offset must still start at a character boundary.
        /// </summary>
        [TestMethod()]
        public void MapSentenceWithShadowOverflow_ShouldKeepBothHalvesOnCharacterBoundaries()
        {
            //Descriptor large enough for the text but not for the text + shadow content
            //(each character uses 4 vertices and 6 indices)
            int sampleChars = sample.Replace(Environment.NewLine, "").Replace(" ", "").Length;

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(sampleChars * 2 - 4);

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            //Replicates TextDrawer.MapText: text pass + shadow pass into the same descriptor
            font.MapSentence(sentence, false, float.MaxValue, ref desc);

            uint foreGroundIndexCount = desc.IndexCount;

            Assert.AreEqual(sampleChars * 6, (int)desc.IndexCount, "Text should fit entirely into the descriptor");

            font.MapSentence(sentence, true, float.MaxValue, ref desc);

            //Replicates TextDrawer.Draw shadow split: offset = foreGroundIndexCount, count = indexDrawCount - foreGroundIndexCount
            uint indexDrawCount = desc.IndexCount;
            uint shadowOffset = foreGroundIndexCount;
            uint shadowIndexCount = indexDrawCount - foreGroundIndexCount;

            //Each character is drawn with two triangles (6 indices), so any draw offset must be
            //a multiple of 6; otherwise the last drawn character is missing one of its triangles
            Assert.AreEqual(0u, shadowOffset % 6u, "Shadow draw offset falls in the middle of a character: one of the two triangles per character is lost");

            //The shadow is truncated to whole characters, never overflowing the text content
            Assert.IsLessThanOrEqualTo(foreGroundIndexCount, shadowIndexCount, "Shadow draws more indices than the text it is supposed to mirror");
            Assert.AreEqual(0u, shadowIndexCount % 6u, "Shadow truncation leaves a partial character: it lost one of its two triangles");

            //Vertices and indices must remain in sync (a multiple of 4 vertices and 6 indices per character)
            Assert.AreEqual(0u, desc.VertexCount % 4u, "Vertex count is not a multiple of the vertices per character");
            Assert.AreEqual((int)(desc.VertexCount / 4u), (int)(desc.IndexCount / 6u), "Vertices and indices are out of sync: some character lost one of its triangles");

            //All indices must reference valid vertices
            Assert.IsTrue(
                desc.Indices.Take((int)desc.IndexCount).All(i => i < desc.VertexCount),
                "Index buffer references vertices out of range");
        }

        /// <summary>
        /// Sanity check (expected to pass before and after the fix): a sentence that fits
        /// keeps vertices and indices in sync, with both shadow halves balanced.
        /// </summary>
        [TestMethod()]
        public void MapSentenceWithShadowFitting_ShouldKeepHalvesBalanced()
        {
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(100);

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            font.MapSentence(sentence, false, float.MaxValue, ref desc);

            uint foreGroundIndexCount = desc.IndexCount;

            font.MapSentence(sentence, true, float.MaxValue, ref desc);

            uint indexDrawCount = desc.IndexCount;

            Assert.AreEqual(foreGroundIndexCount, indexDrawCount - foreGroundIndexCount, "Shadow half does not match the text half");
            Assert.AreEqual(0u, (indexDrawCount / 2u) % 6u, "Shadow draw offset falls in the middle of a character");
            Assert.AreEqual(0u, desc.VertexCount % 4u, "Vertex count is not a multiple of the vertices per character");
        }

        /// <summary>
        /// Sanity check (expected to pass before and after the fix): overflow must truncate
        /// whole characters, never leaving partial characters in the descriptor.
        /// </summary>
        [TestMethod()]
        public void MapSentenceOverflow_ShouldTruncateWholeCharacters()
        {
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(3);

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            font.MapSentence(sentence, false, float.MaxValue, ref desc);

            Assert.AreEqual(0u, desc.VertexCount % 4u, "Vertex count is not a multiple of the vertices per character");
            Assert.AreEqual(0u, desc.IndexCount % 6u, "Index count is not a multiple of the indices per character");
            Assert.AreEqual((int)(desc.VertexCount / 4u), (int)(desc.IndexCount / 6u), "Vertices and indices are out of sync: some character lost one of its triangles");

            Assert.IsTrue(
                desc.Indices.Take((int)desc.IndexCount).All(i => i < desc.VertexCount),
                "Index buffer references vertices out of range");
        }

        /// <summary>
        /// A truncated mapping must be observable: MapSentence reports false
        /// when some characters could not be added to the descriptor
        /// </summary>
        [TestMethod()]
        public void MapSentenceTruncated_ShouldReportIncompleteMapping()
        {
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(3);

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            bool complete = font.MapSentence(sentence, false, float.MaxValue, ref desc);

            Assert.IsFalse(complete, "Truncated mapping must be reported as incomplete");
        }

        /// <summary>
        /// A sentence that fits entirely must be reported as completely mapped
        /// </summary>
        [TestMethod()]
        public void MapSentenceFitting_ShouldReportCompleteMapping()
        {
            var desc = FontMapSentenceDescriptor<VertexFont>.Create(100);

            var sentence = FontMapParser.ParseSentence(sample, Color.White, Color.White);

            bool complete = font.MapSentence(sentence, false, float.MaxValue, ref desc);

            Assert.IsTrue(complete, "A sentence that fits must be reported as completely mapped");
        }

        /// <summary>
        /// Verifies that buffer write failures are observable by the application:
        /// the BufferWriteError event must be raised so the app can retry or exit.
        /// </summary>
        [TestMethod()]
        public void WriteBufferWithoutDeviceContext_ShouldRaiseBufferWriteErrorEvent()
        {
            BufferWriteErrorEventArgs errorArgs = null;

            void Handler(object sender, BufferWriteErrorEventArgs e)
            {
                errorArgs = e;
            }

            game.BufferWriteError += Handler;

            try
            {
                var descriptor = new BufferDescriptor() { Id = "TestBuffer" };

                //Write with no device context: the failure must be surfaced, not silently ignored
                Assert.IsFalse(game.WriteVertexBuffer(null, descriptor, Array.Empty<VertexFont>()), "Write without device context unexpectedly succeeded");

                Assert.IsNotNull(errorArgs, "Buffer write failure was not observable: BufferWriteError event was not raised");
                Assert.AreEqual(BufferWriteErrorReason.NoDeviceContext, errorArgs.Reason, "Unexpected error reason");
                Assert.AreEqual("TestBuffer", errorArgs.BufferId, "Buffer Id was not propagated with the error");
            }
            finally
            {
                game.BufferWriteError -= Handler;
            }
        }
    }
}