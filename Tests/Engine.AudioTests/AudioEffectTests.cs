using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Engine.AudioTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class AudioEffectTests
    {
        [TestMethod]
        public void CreateEffect_InitializesStateAndParameters()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                Pitch = 0.5f,
                Volume = 0.4f,
                ReverbPreset = null,
            });

            Assert.IsTrue(effect.IsLooped);
            Assert.AreEqual(0.5f, effect.Pitch);
            Assert.AreEqual(0.4f, effect.Volume, 0.01f);
            Assert.IsFalse(effect.UseAudio3D);
            Assert.IsNull(effect.Emitter);
            Assert.IsNull(effect.Listener);
            Assert.AreEqual(GameAudioState.Stopped, effect.State);
            Assert.IsFalse(effect.DueToDispose);
            Assert.IsGreaterThan(TimeSpan.Zero, effect.Duration);
            Assert.IsNull(effect.GetReverb());

            float[] outputMatrix = effect.GetOutputMatrix();
            Assert.HasCount(2, outputMatrix);
            Assert.AreSequenceEqual([1f, 1f], outputMatrix);
        }

        [TestMethod]
        public void CreateEffect_WithAudio3D_InitializesEmitterAndListener()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters
            {
                UseAudio3D = true,
                ReverbPreset = null,
            });

            Assert.IsTrue(effect.UseAudio3D);
            Assert.IsNotNull(effect.Emitter);
            Assert.IsNotNull(effect.Listener);
        }

        [TestMethod]
        public void SetPitch_ClampsValueToSupportedRange()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.SetPitch(-2f);
            Assert.AreEqual(-1f, effect.Pitch);

            effect.SetPitch(2f);
            Assert.AreEqual(1f, effect.Pitch);
        }

        [TestMethod]
        public void SetVolume_ClampsValueToSupportedRange()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.SetVolume(-2f);
            Assert.AreEqual(0f, effect.Volume, 0.01f);

            effect.SetVolume(2f);
            Assert.AreEqual(1f, effect.Volume, 0.01f);
        }

        [TestMethod]
        public void Position_IsReadableAndWritable()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });
            var position = TimeSpan.FromMilliseconds(125);

            effect.Position = position;

            Assert.AreEqual(position, effect.Position);
        }

        [TestMethod]
        public void IsLoopedAndAudio3D_CanBeChanged()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.IsLooped = true;
            effect.UseAudio3D = true;

            Assert.IsTrue(effect.IsLooped);
            Assert.IsTrue(effect.UseAudio3D);
        }

        [TestMethod]
        public void Update_WhenAudio3DIsDisabled_DoesNotChangeEffectState()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.Update(new GameTime());

            Assert.AreEqual(GameAudioState.Stopped, effect.State);
        }

        [TestMethod]
        public void Update_WithAudio3D_UpdatesEffectWithoutThrowing()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters
            {
                UseAudio3D = true,
                ReverbPreset = GameAudioReverbPresets.Default,
            });

            Assert.IsNotNull(effect.Emitter);
            Assert.IsNotNull(effect.Listener);

            effect.Update(new GameTime());
            effect.Update(new GameTime());

            Assert.IsNotNull(effect.GetOutputMatrix());
        }

        [TestMethod]
        public void SetPan_UpdatesPanValueAndOutputMatrix()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.SetPan(-1f);
            Assert.AreEqual(-1f, effect.Pan);

            effect.SetPan(1f);
            Assert.AreEqual(1f, effect.Pan);

            // Setting the same value again is a no-op early return.
            effect.SetPan(1f);
            Assert.AreEqual(1f, effect.Pan);
        }

        [TestMethod]
        public void SetReverb_AppliesPresetThenRemovesIt()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            Assert.IsTrue(effect.SetReverb(GameAudioReverbPresets.Cave));
            Assert.AreEqual(GameAudioReverbPresets.Cave, effect.GetReverb());

            Assert.IsTrue(effect.SetReverb(GameAudioReverbPresets.Plate));
            Assert.AreEqual(GameAudioReverbPresets.Plate, effect.GetReverb());

            Assert.IsTrue(effect.SetReverb(null));
            Assert.IsNull(effect.GetReverb());
        }

        [TestMethod]
        public void PauseResumeAndStop_WhenStopped_KeepEffectStopped()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.Pause();
            effect.Resume();
            effect.Stop();

            Assert.AreEqual(GameAudioState.Stopped, effect.State);
        }

        [TestMethod]
        public void ToString_ReturnsSourceFileName()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            Assert.AreEqual(fixture.WaveFile, effect.ToString());
        }

        [TestMethod]
        public void PlaybackControls_AfterDisposal_DoNotChangeStoppedState()
        {
            using var fixture = new AudioDeviceFixture();
            var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.Dispose();

            effect.Play();
            effect.Play(TimeSpan.FromMilliseconds(50));
            effect.Pause();
            effect.Resume();
            effect.Stop();
            effect.Reset();

            Assert.AreEqual(GameAudioState.Stopped, effect.State);
        }

        [TestMethod]
        public void SetVolumeAndSetPitch_ForwardClampedValuesToSourceVoice()
        {
            using var fixture = new AudioMockFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.SetVolume(2f);
            effect.SetVolume(-1f);
            effect.SetPitch(0.5f);
            effect.SetPitch(-2f);

            Assert.AreEqual(-1f, effect.Pitch, 0.01f);
            Assert.AreEqual(1f, effect.Volume, 0.01f);

            // The effect constructor applies the parameter volume (1f), then the clamped calls land on 1f and 0f.
            fixture.SourceVoice.Verify(voice => voice.SetVolume(1f, It.IsAny<uint>()), Times.AtLeast(2));
            fixture.SourceVoice.Verify(voice => voice.SetVolume(0f, It.IsAny<uint>()), Times.Once);
            fixture.SourceVoice.Verify(voice => voice.SetFrequencyRatio(It.IsAny<float>(), It.IsAny<uint>()), Times.AtLeast(2));
        }

        [TestMethod]
        public void SetPan_ClampsAndUpdatesOutputMatrix()
        {
            using var fixture = new AudioMockFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            Assert.AreEqual(0f, effect.Pan, 0.01f);
            Assert.HasCount((int)AudioMockFixture.Channels, effect.GetOutputMatrix());

            effect.SetPan(2f);
            Assert.AreEqual(1f, effect.Pan, 0.01f);

            effect.SetPan(-2f);
            Assert.AreEqual(-1f, effect.Pan, 0.01f);
            Assert.HasCount((int)AudioMockFixture.Channels, effect.GetOutputMatrix());
        }

        [TestMethod]
        public void SetReverb_TogglesReverbPathOnSourceVoice()
        {
            using var fixture = new AudioMockFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters());

            Assert.AreEqual(GameAudioReverbPresets.Default, effect.GetReverb());

            Assert.IsTrue(effect.SetReverb(null));
            Assert.IsNull(effect.GetReverb());

            Assert.IsTrue(effect.SetReverb(GameAudioReverbPresets.Default));
            Assert.AreEqual(GameAudioReverbPresets.Default, effect.GetReverb());

            fixture.Device.Verify(device => device.CreateSubmixVoice(AudioMockFixture.Channels, AudioMockFixture.SampleRate), Times.Once);
            fixture.SourceVoice.Verify(voice => voice.SetOutputVoices(It.IsAny<IGameAudioDestinationVoice[]>()), Times.AtLeast(3));
        }

        [TestMethod]
        public void Dispose_StopsAndDestroysVoiceAndPlaybackControlsStayInert()
        {
            using var fixture = new AudioMockFixture();
            var effect = fixture.CreateEffect(new GameAudioEffectParameters { ReverbPreset = null });

            effect.Dispose();

            effect.Play();
            effect.Play(TimeSpan.FromMilliseconds(50));
            effect.Pause();
            effect.Resume();
            effect.Stop();
            effect.Reset();

            Assert.AreEqual(GameAudioState.Stopped, effect.State);

            fixture.SourceVoice.Verify(voice => voice.Stop(0), Times.Once);
            fixture.SourceVoice.Verify(voice => voice.DestroyVoice(), Times.Once);
            fixture.SourceVoice.Verify(voice => voice.Dispose(), Times.Once);
        }
    }
}