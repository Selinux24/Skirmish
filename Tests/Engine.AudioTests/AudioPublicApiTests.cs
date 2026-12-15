using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Vortice.XAudio2;

namespace Engine.AudioTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class AudioPublicApiTests
    {
        private string _waveFile;

        [TestInitialize]
        public void Setup()
        {
            _waveFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav");
            WriteWaveFile(_waveFile);
        }

        [TestCleanup]
        public void Teardown()
        {
            if (File.Exists(_waveFile))
            {
                File.Delete(_waveFile);
            }
        }

        [TestMethod]
        public void GameAudioFile_LoadFromFile_ExposesMetadata()
        {
            using var file = GameAudioFile.LoadFromFile(_waveFile);

            Assert.AreEqual(_waveFile, file.FileName);
            Assert.AreEqual(1, file.WaveFormat.Channels);
            Assert.AreEqual(48000, file.WaveFormat.SampleRate);
            Assert.IsGreaterThan(TimeSpan.Zero, file.Duration);
            Assert.AreEqual(3, file.BufferCount);
        }

        [TestMethod]
        public void GameAudioFile_GetNextAudioBuffer_StreamsUntilEnd()
        {
            using var file = GameAudioFile.LoadFromFile(_waveFile);

            int produced = 0;
            while (file.GetNextAudioBuffer(out var buffer))
            {
                Assert.IsGreaterThan(0u, buffer.AudioBytes);
                produced++;
                // 4800 mono 16-bit frames = 9600 bytes < 32K buffer, so exactly one buffer is produced.
            }

            Assert.AreEqual(1, produced);
        }

        [TestMethod]
        public void GameAudioFile_SetPosition_SeeksAndReads()
        {
            using var file = GameAudioFile.LoadFromFile(_waveFile);

            file.SetPosition(TimeSpan.FromMilliseconds(10));
            Assert.IsTrue(file.GetNextAudioBuffer(out var buffer));
            Assert.IsGreaterThan(0u, buffer.AudioBytes);
        }

        [TestMethod]
        public void GameAudioFile_GetCompleteAudioBuffer_SetsEndOfStreamAndLoop()
        {
            using var file = GameAudioFile.LoadFromFile(_waveFile);

            var once = file.GetCompleteAudioBuffer(false);
            Assert.IsGreaterThan(0u, once.AudioBytes);
            Assert.AreEqual(0u, once.LoopCount);

            var looped = file.GetCompleteAudioBuffer(true);
            Assert.IsGreaterThan(0u, looped.AudioBytes);
            Assert.AreEqual((uint)XAudio2.LoopInfinite, looped.LoopCount);
        }

        [TestMethod]
        public void XAudio2Extensions_ConvertCurve_GameToNativePreservesPoints()
        {
            var points = new[]
            {
                new GameAudioCurvePoint { Distance = 0.0f, DspSetting = 1.0f },
                new GameAudioCurvePoint { Distance = 1.0f, DspSetting = 0.0f },
            };

            CurvePoint[] native = XAudio2Extensions.ConvertCurve(points);

            Assert.HasCount(2, native);
            Assert.AreEqual(points[0].Distance, native[0].Distance);
            Assert.AreEqual(points[0].DspSetting, native[0].DspSetting);
            Assert.AreEqual(points[1].Distance, native[1].Distance);
            Assert.AreEqual(points[1].DspSetting, native[1].DspSetting);
        }

        [TestMethod]
        public void XAudio2Extensions_ConvertCurve_NativeToGamePreservesPoints()
        {
            var native = new[]
            {
                new CurvePoint { Distance = 0.0f, DspSetting = 1.0f },
                new CurvePoint { Distance = 1.0f, DspSetting = 0.0f },
            };

            GameAudioCurvePoint[] game = XAudio2Extensions.ConvertCurve(native);

            Assert.HasCount(2, game);
            Assert.AreEqual(native[0].Distance, game[0].Distance);
            Assert.AreEqual(native[0].DspSetting, game[0].DspSetting);
            Assert.AreEqual(native[1].Distance, game[1].Distance);
            Assert.AreEqual(native[1].DspSetting, game[1].DspSetting);
        }

        [TestMethod]
        public void XAudio2Extensions_ConvertCurve_RoundTripsAndHandlesNull()
        {
            var points = GameAudioCurvePoint.DefaultLinearCurve;
            GameAudioCurvePoint[] roundTrip = XAudio2Extensions.ConvertCurve(XAudio2Extensions.ConvertCurve(points));

            Assert.HasCount(points.Length, roundTrip);
            for (int i = 0; i < points.Length; i++)
            {
                Assert.AreEqual(points[i].Distance, roundTrip[i].Distance);
                Assert.AreEqual(points[i].DspSetting, roundTrip[i].DspSetting);
            }

            Assert.IsNull(XAudio2Extensions.ConvertCurve((GameAudioCurvePoint[])null));
            Assert.IsNull(XAudio2Extensions.ConvertCurve((CurvePoint[])null));
        }

        [TestMethod]
        public void GameAudioPresets_ExposesCountNamesAndConversion()
        {
            Assert.AreEqual(30, GameAudioPresets.NumPresets);

            var names = GameAudioPresets.GetPresetNames().ToArray();
            Assert.IsNotEmpty(names);

            // ReverbParameters is a value type, so distinct presets must convert to distinct values.
            Assert.AreNotEqual(
                GameAudioPresets.Convert(GameAudioReverbPresets.Cave),
                GameAudioPresets.Convert(GameAudioReverbPresets.Room));
        }

        private static void WriteWaveFile(string fileName)
        {
            const ushort channels = 1;
            const uint sampleRate = 48000;
            const ushort bitsPerSample = 16;
            const int sampleFrameCount = 4800;
            const int bytesPerSampleFrame = channels * (bitsPerSample / 8);
            const int dataSize = sampleFrameCount * bytesPerSampleFrame;

            using var stream = File.Create(fileName);
            using var writer = new BinaryWriter(stream);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((ushort)1);
            writer.Write(channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * bytesPerSampleFrame);
            writer.Write((ushort)bytesPerSampleFrame);
            writer.Write(bitsPerSample);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);
            writer.Write(new byte[dataSize]);
        }
    }
}