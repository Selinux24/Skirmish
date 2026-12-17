using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using Vortice.XAudio2;

namespace Engine.AudioTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public class AudioFileTests
    {
        [TestMethod]
        public void LoadFromFile_ExposesMetadata()
        {
            string waveFile = AudioTestSupport.CreateWaveFile();

            try
            {
                using var file = AudioFile.LoadFromFile(waveFile);

                Assert.AreEqual(waveFile, file.FileName);
                Assert.AreEqual(1, file.WaveFormat.Channels);
                Assert.AreEqual(48000, file.WaveFormat.SampleRate);
                Assert.IsGreaterThan(TimeSpan.Zero, file.Duration);
                Assert.AreEqual(3, file.BufferCount);
            }
            finally
            {
                AudioTestSupport.DeleteWaveFile(waveFile);
            }
        }

        [TestMethod]
        public void GetNextAudioBuffer_StreamsUntilEnd()
        {
            string waveFile = AudioTestSupport.CreateWaveFile();

            try
            {
                using var file = AudioFile.LoadFromFile(waveFile);

                int produced = 0;
                while (file.GetNextAudioBuffer(out var buffer))
                {
                    Assert.IsGreaterThan(0u, buffer.AudioBytes);
                    produced++;
                    // 4800 mono 16-bit frames = 9600 bytes, below one buffer, so exactly one buffer is produced.
                }

                Assert.AreEqual(1, produced);
            }
            finally
            {
                AudioTestSupport.DeleteWaveFile(waveFile);
            }
        }

        [TestMethod]
        public void SetPosition_SeeksAndReads()
        {
            string waveFile = AudioTestSupport.CreateWaveFile();

            try
            {
                using var file = AudioFile.LoadFromFile(waveFile);

                file.SetPosition(TimeSpan.FromMilliseconds(10));

                Assert.IsTrue(file.GetNextAudioBuffer(out var buffer));
                Assert.IsGreaterThan(0u, buffer.AudioBytes);
            }
            finally
            {
                AudioTestSupport.DeleteWaveFile(waveFile);
            }
        }

        [TestMethod]
        public void GetCompleteAudioBuffer_SetsEndOfStreamAndLoop()
        {
            string waveFile = AudioTestSupport.CreateWaveFile();

            try
            {
                using var file = AudioFile.LoadFromFile(waveFile);

                var once = file.GetCompleteAudioBuffer(false);
                Assert.IsGreaterThan(0u, once.AudioBytes);
                Assert.AreEqual(0u, once.LoopCount);

                var looped = file.GetCompleteAudioBuffer(true);
                Assert.IsGreaterThan(0u, looped.AudioBytes);
                Assert.AreEqual((uint)XAudio2.LoopInfinite, looped.LoopCount);
            }
            finally
            {
                AudioTestSupport.DeleteWaveFile(waveFile);
            }
        }
    }
}