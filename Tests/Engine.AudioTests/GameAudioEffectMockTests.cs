using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using SharpGen.Runtime;
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using Vortice.Multimedia;
using Vortice.XAudio2;

namespace Engine.AudioTests
{
    // Mock-based audio tests. They exercise GameAudio/GameAudioEffect through the managed audio
    // seams, so they run on headless CI runners that have no audio endpoint.
    [ExcludeFromCodeCoverage]
    [TestClass]
    [DoNotParallelize]
    public class GameAudioEffectMockTests
    {
        private const uint MockSampleRate = 48000;
        private const uint MockChannels = 2;
        private const int MockBufferQueueLimit = 3;

        private Mock<IAudioDevice> deviceMock;
        private Mock<IAudioMasteringVoice> masteringVoiceMock;
        private Mock<IAudioSubmixVoice> submixVoiceMock;
        private Mock<IAudioSourceVoice> sourceVoiceMock;
        private GameAudio gameAudio;
        private GameAudioEffect effect;
        private string waveFile;

        [TestInitialize]
        public void Setup()
        {
            deviceMock = new Mock<IAudioDevice>();
            masteringVoiceMock = new Mock<IAudioMasteringVoice>();
            submixVoiceMock = new Mock<IAudioSubmixVoice>();
            sourceVoiceMock = new Mock<IAudioSourceVoice>();

            // Keeping BuffersQueued below GameAudioFile.BufferCount prevents WaitBufferEnd from blocking.
            sourceVoiceMock.Setup(voice => voice.BuffersQueued).Returns(0);
            sourceVoiceMock.Setup(voice => voice.InputChannels).Returns(1);
            sourceVoiceMock.Setup(voice => voice.Volume).Returns(1f);
            sourceVoiceMock.Setup(voice => voice.SetVolume(It.IsAny<float>(), It.IsAny<uint>())).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.Start(It.IsAny<uint>())).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.Start()).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.Stop(It.IsAny<uint>())).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.Stop()).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.SetFrequencyRatio(It.IsAny<float>(), It.IsAny<uint>())).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.SubmitSourceBuffer(It.IsAny<AudioBuffer>(), It.IsAny<uint[]>())).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.SetOutputVoices(It.IsAny<IAudioDestinationVoice[]>())).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.SetOutputMatrix(It.IsAny<IAudioDestinationVoice>(), It.IsAny<uint>(), It.IsAny<uint>(), It.IsAny<float[]>())).Returns(default(Result));
            sourceVoiceMock.Setup(voice => voice.SetOutputFilterParameters(It.IsAny<IAudioDestinationVoice>(), It.IsAny<FilterParameters>(), It.IsAny<uint>())).Returns(default(Result));

            submixVoiceMock.Setup(voice => voice.InputChannels).Returns(MockChannels);
            submixVoiceMock.Setup(voice => voice.SetEffectChain(It.IsAny<EffectDescriptor>())).Returns(default(Result));
            submixVoiceMock.Setup(voice => voice.SetEffectParameters(It.IsAny<uint>(), It.IsAny<Vortice.XAudio2.Fx.ReverbParameters>(), It.IsAny<uint>())).Returns(default(Result));
            submixVoiceMock.Setup(voice => voice.EnableEffect(It.IsAny<uint>(), It.IsAny<uint>())).Returns(default(Result));
            submixVoiceMock.Setup(voice => voice.DisableEffect(It.IsAny<uint>(), It.IsAny<uint>())).Returns(default(Result));

            masteringVoiceMock.SetupProperty(voice => voice.Volume, 1f);
            masteringVoiceMock.Setup(voice => voice.InputChannels).Returns(MockChannels);
            masteringVoiceMock.Setup(voice => voice.InputSampleRate).Returns(MockSampleRate);
            masteringVoiceMock.Setup(voice => voice.ChannelMask).Returns((int)GameAudioSpeakers.Stereo);
            masteringVoiceMock.Setup(voice => voice.SetVolume(It.IsAny<float>())).Returns(default(Result));

            deviceMock.Setup(device => device.CreateSourceVoice(It.IsAny<WaveFormat>(), It.IsAny<bool>())).Returns(sourceVoiceMock.Object);
            deviceMock.Setup(device => device.CreateSubmixVoice(It.IsAny<uint>(), It.IsAny<uint>())).Returns(submixVoiceMock.Object);

            gameAudio = new GameAudio(deviceMock.Object, masteringVoiceMock.Object);

            waveFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav");
            WriteWaveFile(waveFile, 48000);
        }

        [TestCleanup]
        public void Teardown()
        {
            effect?.Dispose();
            effect = null;

            gameAudio?.Dispose();
            gameAudio = null;

            DeleteWaveFile(waveFile);
        }

        [TestMethod]
        public void AudioState_ConfiguresFromMasteringVoiceWithoutAudioEndpoint()
        {
            Assert.AreEqual(MockSampleRate, gameAudio.InputSampleRate);
            Assert.AreEqual(MockChannels, gameAudio.InputChannelCount);
            Assert.AreEqual(GameAudioSpeakers.Stereo, gameAudio.GetAudioSpeakers());
            Assert.IsFalse(gameAudio.Running);
            Assert.IsFalse(gameAudio.UseMasteringLimiter);
            Assert.AreEqual((uint)XAudio2.CommitNow, gameAudio.OperationSet);

            masteringVoiceMock.Verify(voice => voice.SetVolume(1f), Times.Once);
        }

        [TestMethod]
        public void MasterVolume_ClampsRequestedValue()
        {
            Assert.AreEqual(1f, gameAudio.MasterVolume, 0.01f);

            gameAudio.MasterVolume = 2f;
            Assert.AreEqual(1f, gameAudio.MasterVolume, 0.01f);

            gameAudio.MasterVolume = -1f;
            Assert.AreEqual(0f, gameAudio.MasterVolume, 0.01f);
        }

        [TestMethod]
        public void StartAndStop_ForwardCallsToAudioDevice()
        {
            gameAudio.Start();
            Assert.IsTrue(gameAudio.Running);

            gameAudio.Stop();
            Assert.IsFalse(gameAudio.Running);

            deviceMock.Verify(device => device.StartEngine(), Times.Once);
            deviceMock.Verify(device => device.StopEngine(), Times.Once);
        }

        [TestMethod]
        public void OperationSet_TracksActiveOperationSet()
        {
            uint operationSet = gameAudio.StartOperationSet();

            Assert.AreEqual(operationSet, gameAudio.OperationSet);
            Assert.AreEqual(operationSet, gameAudio.StartOperationSet());

            gameAudio.CommitOperation(operationSet);

            Assert.AreEqual((uint)XAudio2.CommitNow, gameAudio.OperationSet);
            deviceMock.Verify(device => device.CommitChanges(operationSet), Times.Once);
        }

        [TestMethod]
        public void EnableMasteringLimiter_ValidatesParameters()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => gameAudio.EnableMasteringLimiter(0, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => gameAudio.EnableMasteringLimiter(100, 0));

            Assert.IsFalse(gameAudio.UseMasteringLimiter);
            Assert.AreEqual((uint)0, gameAudio.ReleaseLimit);

            gameAudio.DisableMasteringLimiter();
            Assert.IsFalse(gameAudio.UseMasteringLimiter);
        }

        [TestMethod]
        public void CreateEffectSourceVoice_UsesDeviceSeam()
        {
            Assert.AreSame(sourceVoiceMock.Object, gameAudio.CreateEffectSourceVoice(default, true));
            deviceMock.Verify(device => device.CreateSourceVoice(It.IsAny<WaveFormat>(), true), Times.Once);

            Assert.AreSame(submixVoiceMock.Object, gameAudio.CreateEffectReverbVoice());
            deviceMock.Verify(device => device.CreateSubmixVoice(MockChannels, MockSampleRate), Times.Once);
        }

        [TestMethod]
        public void Play_SubmitsSourceBuffersAndFiresAudioEnd()
        {
            effect = CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });
            Assert.AreEqual(GameAudioState.Stopped, effect.State);

            sourceVoiceMock.Verify(voice => voice.SetOutputVoices(It.IsAny<IAudioDestinationVoice[]>()), Times.Once);

            using var audioEnd = new ManualResetEventSlim();
            effect.AudioEnd += (sender, args) => audioEnd.Set();

            effect.Play();

            Assert.AreEqual(GameAudioState.Playing, effect.State);
            Assert.IsTrue(audioEnd.Wait(TimeSpan.FromSeconds(10)), "The playback thread did not report the audio end.");
            Assert.IsTrue(WaitUntil(() => effect.State == GameAudioState.Stopped && effect.DueToDispose, TimeSpan.FromSeconds(5)),
                "The effect did not stop after the audio end.");
            Assert.AreEqual(TimeSpan.Zero, effect.Position);

            sourceVoiceMock.Verify(voice => voice.SubmitSourceBuffer(It.IsAny<AudioBuffer>(), It.IsAny<uint[]>()), Times.AtLeastOnce);
        }

        [TestMethod]
        public void Play_WithStartPosition_PlaysFromRequestedPosition()
        {
            effect = CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            using var audioEnd = new ManualResetEventSlim();
            effect.AudioEnd += (sender, args) => audioEnd.Set();

            effect.Play(TimeSpan.FromMilliseconds(50));

            Assert.AreEqual(GameAudioState.Playing, effect.State);
            Assert.IsTrue(audioEnd.Wait(TimeSpan.FromSeconds(10)), "The playback thread did not report the audio end.");
            Assert.IsTrue(WaitUntil(() => effect.State == GameAudioState.Stopped, TimeSpan.FromSeconds(5)),
                "The effect did not stop after the audio end.");
            Assert.AreEqual(TimeSpan.Zero, effect.Position);

            sourceVoiceMock.Verify(voice => voice.Start(0), Times.Once);
        }

        [TestMethod]
        public void Play_WhenLooped_FiresLoopEndAndKeepsPlaying()
        {
            effect = CreateEffect(new GameAudioEffectParameters { IsLooped = true, ReverbPreset = null });

            using var loopEnd = new ManualResetEventSlim();
            effect.LoopEnd += (sender, args) => loopEnd.Set();

            effect.Play();

            Assert.IsTrue(loopEnd.Wait(TimeSpan.FromSeconds(10)), "The looped playback did not report a loop end.");
            Assert.AreEqual(GameAudioState.Playing, effect.State);
            Assert.IsFalse(effect.DueToDispose);

            effect.Stop();
            Assert.AreEqual(GameAudioState.Stopped, effect.State);
        }

        [TestMethod]
        public void PauseResume_WhileBufferQueueIsFull_TransitionsState()
        {
            string largeWaveFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav");
            WriteWaveFile(largeWaveFile, 50000);

            int submittedBuffers = 0;
            using var queueFull = new ManualResetEventSlim();

            sourceVoiceMock.Setup(voice => voice.SubmitSourceBuffer(It.IsAny<AudioBuffer>(), It.IsAny<uint[]>()))
                .Callback(() =>
                {
                    if (Interlocked.Increment(ref submittedBuffers) >= MockBufferQueueLimit)
                    {
                        queueFull.Set();
                    }
                });
            sourceVoiceMock.Setup(voice => voice.BuffersQueued)
                .Returns(() => (uint)Math.Min(Volatile.Read(ref submittedBuffers), MockBufferQueueLimit));

            effect = CreateEffect(largeWaveFile, new GameAudioEffectParameters { ReverbPreset = null });

            try
            {
                effect.Play();

                Assert.IsTrue(queueFull.Wait(TimeSpan.FromSeconds(10)), "The playback thread did not fill the source voice buffer queue.");
                Assert.AreEqual(GameAudioState.Playing, effect.State);

                effect.Pause();
                Assert.AreEqual(GameAudioState.Paused, effect.State);

                effect.Resume();
                Assert.AreEqual(GameAudioState.Playing, effect.State);

                effect.Stop();
                Assert.AreEqual(GameAudioState.Stopped, effect.State);

                sourceVoiceMock.Verify(voice => voice.Stop(), Times.Once);
                sourceVoiceMock.Verify(voice => voice.Start(), Times.Once);
            }
            finally
            {
                // The playback thread keeps the wave file open until the effect is disposed.
                effect.Dispose();
                effect = null;
                DeleteWaveFile(largeWaveFile);
            }
        }

        [TestMethod]
        public void Reset_StopsAndPlaysAgain()
        {
            effect = CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.Reset();

            Assert.AreEqual(GameAudioState.Playing, effect.State);

            effect.Stop();
            Assert.AreEqual(GameAudioState.Stopped, effect.State);
            Assert.AreEqual(TimeSpan.Zero, effect.Position);
        }

        [TestMethod]
        public void SetVolumeAndSetPitch_ForwardClampedValuesToSourceVoice()
        {
            effect = CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.SetVolume(2f);
            effect.SetVolume(-1f);
            effect.SetPitch(0.5f);
            effect.SetPitch(-2f);

            Assert.AreEqual(-1f, effect.Pitch, 0.01f);
            Assert.AreEqual(1f, effect.Volume, 0.01f);

            // The effect constructor applies the parameter volume (1f), then the test calls clamp to 1f and 0f.
            sourceVoiceMock.Verify(voice => voice.SetVolume(1f, It.IsAny<uint>()), Times.AtLeast(2));
            sourceVoiceMock.Verify(voice => voice.SetVolume(0f, It.IsAny<uint>()), Times.Once);
            sourceVoiceMock.Verify(voice => voice.SetFrequencyRatio(It.IsAny<float>(), It.IsAny<uint>()), Times.AtLeast(2));
        }

        [TestMethod]
        public void SetPan_ClampsAndUpdatesOutputMatrix()
        {
            effect = CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            Assert.AreEqual(0f, effect.Pan, 0.01f);
            Assert.HasCount((int)MockChannels, effect.GetOutputMatrix());

            effect.SetPan(2f);
            Assert.AreEqual(1f, effect.Pan, 0.01f);

            effect.SetPan(-2f);
            Assert.AreEqual(-1f, effect.Pan, 0.01f);
            Assert.HasCount((int)MockChannels, effect.GetOutputMatrix());
        }

        [TestMethod]
        public void SetReverb_TogglesReverbPathOnSourceVoice()
        {
            effect = CreateEffect(new GameAudioEffectParameters());

            Assert.AreEqual(GameAudioReverbPresets.Default, effect.GetReverb());

            Assert.IsTrue(effect.SetReverb(null));
            Assert.IsNull(effect.GetReverb());

            Assert.IsTrue(effect.SetReverb(GameAudioReverbPresets.Default));
            Assert.AreEqual(GameAudioReverbPresets.Default, effect.GetReverb());

            deviceMock.Verify(device => device.CreateSubmixVoice(MockChannels, MockSampleRate), Times.Once);
            sourceVoiceMock.Verify(voice => voice.SetOutputVoices(It.IsAny<IAudioDestinationVoice[]>()), Times.AtLeast(3));
        }

        [TestMethod]
        public void Dispose_StopsAndDestroysVoiceAndPlaybackControlsStayInert()
        {
            effect = CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });
            effect.Dispose();

            effect.Play();
            effect.Play(TimeSpan.FromMilliseconds(50));
            effect.Pause();
            effect.Resume();
            effect.Stop();
            effect.Reset();

            Assert.AreEqual(GameAudioState.Stopped, effect.State);

            sourceVoiceMock.Verify(voice => voice.Stop(0), Times.Once);
            sourceVoiceMock.Verify(voice => voice.DestroyVoice(), Times.Once);
            sourceVoiceMock.Verify(voice => voice.Dispose(), Times.Once);
        }

        private GameAudioEffect CreateEffect(GameAudioEffectParameters parameters)
        {
            return CreateEffect(waveFile, parameters);
        }

        private GameAudioEffect CreateEffect(string fileName, GameAudioEffectParameters parameters)
        {
            return new GameAudioEffect(gameAudio, fileName, parameters);
        }

        private static void DeleteWaveFile(string fileName)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    if (File.Exists(fileName))
                    {
                        File.Delete(fileName);
                    }

                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(50);
                }
            }
        }

        private static bool WaitUntil(Func<bool> condition, TimeSpan timeout)
        {
            var stopwatch = Stopwatch.StartNew();

            while (!condition())
            {
                if (stopwatch.Elapsed >= timeout)
                {
                    return false;
                }

                Thread.Sleep(10);
            }

            return true;
        }

        private static void WriteWaveFile(string fileName, int sampleFrameCount)
        {
            const int channels = 1;
            const int sampleRate = 48000;
            const int bitsPerSample = 16;
            int bytesPerSampleFrame = channels * (bitsPerSample / 8);
            int dataSize = sampleFrameCount * bytesPerSampleFrame;

            using var stream = File.Create(fileName);
            using var writer = new BinaryWriter(stream);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((ushort)1);
            writer.Write((ushort)channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * bytesPerSampleFrame);
            writer.Write((ushort)bytesPerSampleFrame);
            writer.Write((ushort)bitsPerSample);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);
            writer.Write(new byte[dataSize]);
        }
    }
}
