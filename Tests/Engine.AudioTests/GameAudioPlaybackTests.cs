using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;

namespace Engine.AudioTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class GameAudioPlaybackTests
    {
        private IGameAudio _gameAudio;
        private IGameAudioEffect _effect;
        private string _waveFile;

        [TestInitialize]
        public void Setup()
        {
            _gameAudio = new GameAudioLoader().GetDelegate(48000)();
            _waveFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav");
            WriteWaveFile(_waveFile);
        }

        [TestCleanup]
        public void Teardown()
        {
            _effect?.Dispose();
            _gameAudio?.Dispose();

            if (File.Exists(_waveFile))
            {
                File.Delete(_waveFile);
            }
        }

        [TestMethod]
        public void Play_CompletesNonLoopedSound_FiresAudioEndAndMarksDispose()
        {
            _effect = CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = false,
                ReverbPreset = null,
            });

            using var endEvent = new ManualResetEventSlim(false);
            _effect.AudioEnd += (_, _) => endEvent.Set();

            _effect.Play();

            Assert.IsTrue(endEvent.Wait(TimeSpan.FromSeconds(10), TestContext.CancellationToken), "AudioEnd should fire when playback completes.");
            Assert.AreEqual(GameAudioState.Stopped, _effect.State);
            Assert.IsTrue(_effect.DueToDispose);
        }

        [TestMethod]
        public void Play_LoopedSound_FiresLoopEndAndStaysPlaying()
        {
            _effect = CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                ReverbPreset = null,
            });

            using var loopEvent = new ManualResetEventSlim(false);
            _effect.LoopEnd += (_, _) => loopEvent.Set();

            _effect.Play();

            Assert.IsTrue(loopEvent.Wait(TimeSpan.FromSeconds(10), TestContext.CancellationToken), "LoopEnd should fire when a loop completes.");
            Assert.AreEqual(GameAudioState.Playing, _effect.State);

            _effect.Stop();
            Assert.AreEqual(GameAudioState.Stopped, _effect.State);
        }

        [TestMethod]
        public void Play_WhileAlreadyPlaying_DoesNotChangeState()
        {
            _effect = CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                ReverbPreset = null,
            });

            _effect.Play();
            Assert.AreEqual(GameAudioState.Playing, _effect.State);

            _effect.Play();
            Assert.AreEqual(GameAudioState.Playing, _effect.State);

            _effect.Stop();
        }

        [TestMethod]
        public void Pause_ThenResume_ReturnsEffectToPlaying()
        {
            _effect = CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                ReverbPreset = null,
            });

            _effect.Play();
            _effect.Pause();
            Assert.AreEqual(GameAudioState.Paused, _effect.State);

            _effect.Resume();
            Assert.AreEqual(GameAudioState.Playing, _effect.State);

            _effect.Stop();
            Assert.AreEqual(GameAudioState.Stopped, _effect.State);
        }

        [TestMethod]
        public void Reset_ReplaysSoundFromBeginning()
        {
            // Loop so the background playback thread does not auto-stop (which could race
            // against Reset's Play and clobber the Playing state).
            _effect = CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                ReverbPreset = null,
            });

            _effect.Play();
            _effect.Reset();

            Assert.AreEqual(GameAudioState.Playing, _effect.State);

            _effect.Stop();
        }

        [TestMethod]
        public void Play_WithStartPosition_SeeksAndPlays()
        {
            _effect = CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = false,
                ReverbPreset = null,
            });

            _effect.Play(TimeSpan.FromMilliseconds(50));

            Assert.AreEqual(GameAudioState.Playing, _effect.State);

            _effect.Stop();
        }

        [TestMethod]
        public void SetReverb_AppliesPresetThenRemovesIt()
        {
            _effect = CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            Assert.IsTrue(_effect.SetReverb(GameAudioReverbPresets.Cave));
            Assert.AreEqual(GameAudioReverbPresets.Cave, _effect.GetReverb());

            Assert.IsTrue(_effect.SetReverb(GameAudioReverbPresets.Plate));
            Assert.AreEqual(GameAudioReverbPresets.Plate, _effect.GetReverb());

            Assert.IsTrue(_effect.SetReverb(null));
            Assert.IsNull(_effect.GetReverb());
        }

        [TestMethod]
        public void Update_WithAudio3D_UpdatesEffectWithoutThrowing()
        {
            _effect = CreateEffect(new GameAudioEffectParameters
            {
                UseAudio3D = true,
                ReverbPreset = GameAudioReverbPresets.Default,
            });

            Assert.IsNotNull(_effect.Emitter);
            Assert.IsNotNull(_effect.Listener);

            _effect.Update(new GameTime());
            _effect.Update(new GameTime());

            Assert.IsNotNull(_effect.GetOutputMatrix());
        }

        [TestMethod]
        public void SetPan_UpdatesPanValueAndOutputMatrix()
        {
            _effect = CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            _effect.SetPan(-1f);
            Assert.AreEqual(-1f, _effect.Pan);

            _effect.SetPan(1f);
            Assert.AreEqual(1f, _effect.Pan);

            // Setting the same value again is a no-op early return.
            _effect.SetPan(1f);
            Assert.AreEqual(1f, _effect.Pan);
        }

        private IGameAudioEffect CreateEffect(GameAudioEffectParameters parameters)
        {
            return _gameAudio.CreateEffect(_waveFile, parameters);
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

        public TestContext TestContext { get; set; }
    }
}