using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Vortice.Multimedia;
using Vortice.XAudio2;

namespace Engine.AudioTests
{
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

        [TestMethod]
        public void LoadFromFile_OggFile_ExposesVorbisMetadata()
        {
            using var file = AudioFile.LoadFromFile(AudioTestSupport.OggFile("sine-mono.ogg"));

            // Vorbis decodes to 32 bit IEEE float, which XAudio2 consumes directly.
            Assert.AreEqual(1, file.WaveFormat.Channels);
            Assert.AreEqual(22050, file.WaveFormat.SampleRate);
            Assert.AreEqual(32, file.WaveFormat.BitsPerSample);
            Assert.AreEqual(WaveFormatEncoding.IeeeFloat, file.WaveFormat.Encoding);
            Assert.AreEqual(0.75, file.Duration.TotalSeconds, 0.01);
            Assert.AreEqual(1u, file.WaveFormatInfo.Channels);
            Assert.AreEqual(3, file.BufferCount);
        }

        [TestMethod]
        public void LoadFromFile_OggStereoFile_ExposesChannelCount()
        {
            using var file = AudioFile.LoadFromFile(AudioTestSupport.OggFile("sine-stereo.ogg"));

            Assert.AreEqual(2, file.WaveFormat.Channels);
            Assert.AreEqual(44100, file.WaveFormat.SampleRate);
            Assert.AreEqual(WaveFormatEncoding.IeeeFloat, file.WaveFormat.Encoding);
            Assert.AreEqual(1.5, file.Duration.TotalSeconds, 0.01);
        }

        [TestMethod]
        public void GetNextAudioBuffer_OggFile_StreamsAllDecodedBytes()
        {
            using var file = AudioFile.LoadFromFile(AudioTestSupport.OggFile("sine-mono.ogg"));

            long totalBytes = 0;
            int produced = 0;
            while (file.GetNextAudioBuffer(out var buffer))
            {
                Assert.IsGreaterThan(0u, buffer.AudioBytes);
                totalBytes += buffer.AudioBytes;
                produced++;
            }

            // 16537 mono float samples = 66148 bytes, split into 32 KB chunks (3 buffers).
            Assert.AreEqual(3, produced);
            Assert.AreEqual(66148L, totalBytes);
        }

        [TestMethod]
        public void GetCompleteAudioBuffer_OggFile_RewindsBeforeReading()
        {
            using var file = AudioFile.LoadFromFile(AudioTestSupport.OggFile("sine-mono.ogg"));

            var once = file.GetCompleteAudioBuffer(false);
            Assert.AreEqual(66148u, once.AudioBytes);
            Assert.AreEqual(BufferFlags.EndOfStream, once.Flags);

            // The second read must rewind the decoder and produce the same amount of audio.
            var looped = file.GetCompleteAudioBuffer(true);
            Assert.AreEqual(once.AudioBytes, looped.AudioBytes);
            Assert.AreEqual((uint)XAudio2.LoopInfinite, looped.LoopCount);
        }

        [TestMethod]
        public void GetCompleteAudioBuffer_OggFile_AfterSeek_ReadsWholeFile()
        {
            using var file = AudioFile.LoadFromFile(AudioTestSupport.OggFile("sine-mono.ogg"));

            file.SetPosition(TimeSpan.FromMilliseconds(100));

            var complete = file.GetCompleteAudioBuffer(false);
            Assert.AreEqual(66148u, complete.AudioBytes);
            Assert.AreEqual(BufferFlags.EndOfStream, complete.Flags);
        }

        [TestMethod]
        public void SetPosition_OggFile_SeeksAndReads()
        {
            using var file = AudioFile.LoadFromFile(AudioTestSupport.OggFile("sine-stereo.ogg"));

            file.SetPosition(TimeSpan.FromMilliseconds(100));

            Assert.IsTrue(file.GetNextAudioBuffer(out var buffer));
            Assert.IsGreaterThan(0u, buffer.AudioBytes);
        }
    }
}