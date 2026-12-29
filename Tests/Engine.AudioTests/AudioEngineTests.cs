using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.IO;
using Vortice.XAPO;
using Vortice.XAudio2;

namespace Engine.AudioTests
{
    [TestClass]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class AudioEngineTests
    {
        [TestMethod]
        public void AudioState_ConfiguresFromMasteringVoiceWithoutAudioEndpoint()
        {
            using var fixture = new AudioMockFixture();

            Assert.AreEqual(AudioMockFixture.SampleRate, fixture.Audio.InputSampleRate);
            Assert.AreEqual(AudioMockFixture.Channels, fixture.Audio.InputChannelCount);
            Assert.AreEqual(AudioSpeakers.Stereo, fixture.Audio.GetAudioSpeakers());
            Assert.IsFalse(fixture.Audio.Running);
            Assert.IsFalse(fixture.Audio.UseMasteringLimiter);
            Assert.AreEqual((uint)XAudio2.CommitNow, fixture.Audio.OperationSet);

            fixture.MasteringVoice.Verify(voice => voice.SetVolume(1f), Times.Once);
        }

        [TestMethod]
        public void MasterVolume_ClampsRequestedValue()
        {
            using var fixture = new AudioMockFixture();

            Assert.AreEqual(1f, fixture.Audio.MasterVolume, 0.01f);

            fixture.Audio.MasterVolume = 2f;
            Assert.AreEqual(1f, fixture.Audio.MasterVolume, 0.01f);

            fixture.Audio.MasterVolume = -1f;
            Assert.AreEqual(0f, fixture.Audio.MasterVolume, 0.01f);
        }

        [TestMethod]
        public void StartAndStop_ForwardCallsToAudioDevice()
        {
            using var fixture = new AudioMockFixture();

            fixture.Audio.Start();
            Assert.IsTrue(fixture.Audio.Running);

            fixture.Audio.Stop();
            Assert.IsFalse(fixture.Audio.Running);

            fixture.Device.Verify(device => device.StartEngine(), Times.Once);
            fixture.Device.Verify(device => device.StopEngine(), Times.Once);
        }

        [TestMethod]
        public void OperationSet_TracksActiveOperationSet()
        {
            using var fixture = new AudioMockFixture();

            uint operationSet = fixture.Audio.StartOperationSet();

            Assert.AreEqual(operationSet, fixture.Audio.OperationSet);
            Assert.AreEqual(operationSet, fixture.Audio.StartOperationSet());

            fixture.Audio.CommitOperation(operationSet);

            Assert.AreEqual((uint)XAudio2.CommitNow, fixture.Audio.OperationSet);
            fixture.Device.Verify(device => device.CommitChanges(operationSet), Times.Once);
        }

        [TestMethod]
        public void EnableMasteringLimiter_ValidatesParameters()
        {
            using var fixture = new AudioMockFixture();

            Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Audio.EnableMasteringLimiter(0, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Audio.EnableMasteringLimiter(100, 0));

            Assert.IsFalse(fixture.Audio.UseMasteringLimiter);
            Assert.AreEqual((uint)0, fixture.Audio.ReleaseLimit);

            fixture.Audio.DisableMasteringLimiter();
            Assert.IsFalse(fixture.Audio.UseMasteringLimiter);
        }

        [TestMethod]
        public void CreateEffectSourceVoice_UsesDeviceSeam()
        {
            using var fixture = new AudioMockFixture();

            Assert.AreSame(fixture.SourceVoice.Object, fixture.Audio.CreateEffectSourceVoice(default, true));
            fixture.Device.Verify(device => device.CreateSourceVoice(It.IsAny<GameAudioWaveFormat>(), true), Times.Once);

            Assert.AreSame(fixture.SubmixVoice.Object, fixture.Audio.CreateEffectReverbVoice());
            fixture.Device.Verify(device => device.CreateSubmixVoice(AudioMockFixture.Channels, AudioMockFixture.SampleRate), Times.Once);
        }

        [TestMethod]
        public void Constructor_InitializesDefaultValuesCorrectly()
        {
            using var audio = AudioTestSupport.Create();

            Assert.AreEqual(1.0f, audio.MasterVolume, "Master volume should initialize to 1.0.");
            Assert.IsFalse(audio.UseMasteringLimiter, "Mastering limiter should start disabled.");
        }

        [TestMethod]
        public void AudioProperties_ExposeRequestedConfiguration()
        {
            using var audio = AudioTestSupport.Create();

            Assert.AreEqual(48000u, audio.InputSampleRate);
            Assert.AreEqual(2u, audio.InputChannelCount);
            Assert.IsFalse(audio.UseRedirectToLFE);
            Assert.AreEqual((uint)XAudio2.CommitNow, audio.OperationSet);
        }

        [TestMethod]
        public void StartAndStop_CallsEngineMethods()
        {
            using var audio = AudioTestSupport.Create();

            audio.Start();
            Assert.IsTrue(audio.Running);

            audio.Stop();
            Assert.IsFalse(audio.Running);
        }

        [TestMethod]
        public void CreateEffect_WithValidWaveFile_CreatesEffectWithRequestedParameters()
        {
            string fileName = AudioTestSupport.CreateWaveFile();

            using var audio = AudioTestSupport.Create();
            try
            {
                var parameters = new GameAudioEffectParameters
                {
                    IsLooped = true,
                    Volume = 0.4f,
                    ReverbPreset = null,
                };

                using IGameAudioEffect effect = audio.CreateEffect(fileName, parameters);

                Assert.IsNotNull(effect);
                Assert.IsGreaterThan(TimeSpan.Zero, effect.Duration);
                Assert.AreEqual(GameAudioState.Stopped, effect.State);
                Assert.IsTrue(effect.IsLooped);
                Assert.AreEqual(0.4f, effect.Volume, 0.01f);
                Assert.IsNull(effect.GetReverb());
            }
            finally
            {
                AudioTestSupport.DeleteWaveFile(fileName);
            }
        }

        [TestMethod]
        public void CreateEffect_WithOggFile_CreatesEffectWithRequestedParameters()
        {
            // Committed asset, so it is not deleted after the test.
            string fileName = AudioTestSupport.OggFile("sine-mono.ogg");

            using var audio = AudioTestSupport.Create();

            var parameters = new GameAudioEffectParameters
            {
                IsLooped = true,
                Volume = 0.4f,
                ReverbPreset = null,
            };

            using IGameAudioEffect effect = audio.CreateEffect(fileName, parameters);

            Assert.IsNotNull(effect);
            Assert.IsGreaterThan(TimeSpan.Zero, effect.Duration);
            Assert.AreEqual(GameAudioState.Stopped, effect.State);
            Assert.IsTrue(effect.IsLooped);
            Assert.AreEqual(0.4f, effect.Volume, 0.01f);
        }

        [TestMethod]
        public void CreateEffect_WithMissingFile_ThrowsFileNotFoundException()
        {
            using var audio = AudioTestSupport.Create();

            Assert.Throws<FileNotFoundException>(
                () => audio.CreateEffect(Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav"),
                    new GameAudioEffectParameters()));
        }

        [TestMethod]
        public void MasterVolume_SetAndGetCorrectlyClampsValue()
        {
            using var audio = AudioTestSupport.Create();

            float expectedVolume = 0.5f;
            audio.MasterVolume = expectedVolume;
            Assert.AreEqual(expectedVolume, audio.MasterVolume, "Master volume should be 0.5.");

            audio.MasterVolume = 5.0f;
            Assert.AreEqual(1.0f, audio.MasterVolume, "Volume should clamp at 1.0 when set too high.");

            audio.MasterVolume = -2.0f;
            Assert.AreEqual(0.0f, audio.MasterVolume, "Volume should clamp at 0.0 when set too low.");
        }

        [TestMethod]
        public void UseMasteringLimiter_TogglingChangesState()
        {
            using var audio = AudioTestSupport.Create();

            Assert.IsFalse(audio.UseMasteringLimiter, "Initial limiter state must be false.");

            audio.EnableMasteringLimiter(1, 1);
            Assert.IsTrue(audio.UseMasteringLimiter, "UseMasteringLimiter flag must be true after enabling.");

            audio.DisableMasteringLimiter();
            Assert.IsFalse(audio.UseMasteringLimiter, "UseMasteringLimiter flag must be false after disabling.");
        }

        [TestMethod]
        public void StartOperationSet_CommitOperation_TracksActiveOperationSet()
        {
            using var audio = AudioTestSupport.Create();

            audio.CommitOperation(XAudio2.CommitNow);
            Assert.AreEqual((uint)XAudio2.CommitNow, audio.OperationSet);

            uint operationSet = audio.StartOperationSet();
            Assert.AreEqual(operationSet, audio.OperationSet);
            Assert.AreEqual(operationSet, audio.StartOperationSet());

            audio.CommitOperation(operationSet);
            Assert.AreEqual((uint)XAudio2.CommitNow, audio.OperationSet);

            uint nextOperationSet = audio.StartOperationSet();
            Assert.AreEqual(operationSet + 1, nextOperationSet);
        }

        [TestMethod]
        [DataRow((uint)XAPO.MinRelease, (uint)XAPO.MinLoudness)]
        [DataRow(10u, 50u)]
        [DataRow((uint)XAPO.MaxRelease, (uint)XAPO.MaxLoudness)]
        public void SetMasteringLimit_ValidParameters_DoesNotThrow(uint release, uint loudness)
        {
            using var audio = AudioTestSupport.Create();

            audio.EnableMasteringLimiter(release, loudness);

            Assert.IsTrue(audio.UseMasteringLimiter);
            Assert.AreEqual(release, audio.ReleaseLimit);
            Assert.AreEqual(loudness, audio.LoudnessLimit);
        }

        [TestMethod]
        [DataRow(0u, 50u)]
        [DataRow(XAPO.MaxRelease + 1u, 50u)]
        public void SetMasteringLimit_InvalidRelease_ThrowsArgumentOutOfRangeException(uint invalidRelease, uint validLoudness)
        {
            using var audio = AudioTestSupport.Create();

            Assert.Throws<ArgumentOutOfRangeException>(
                () => audio.EnableMasteringLimiter(invalidRelease, validLoudness));
        }

        [TestMethod]
        [DataRow(10u, XAPO.MinLoudness - 1u)]
        [DataRow(10u, XAPO.MaxLoudness + 1u)]
        public void SetMasteringLimit_InvalidLoudness_ThrowsArgumentOutOfRangeException(uint validRelease, uint invalidLoudness)
        {
            using var audio = AudioTestSupport.Create();

            Assert.Throws<ArgumentOutOfRangeException>(
                () => audio.EnableMasteringLimiter(validRelease, invalidLoudness));
        }
    }
}