using Engine.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Threading;

namespace Engine.AudioTests
{
    /// <summary>
    /// Playback orchestration: effect, engine and voice cooperate across the playback thread.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    [OSCondition(OperatingSystems.Windows)]
    public class RegresionTests
    {
        public TestContext TestContext { get; set; }

        [TestMethod]
        public void Play_SubmitsSourceBuffersAndFiresAudioEnd()
        {
            using var fixture = new AudioMockFixture();

            // A long file keeps the playback thread busy, so the Playing state is stable.
            string longWaveFile = AudioTestSupport.CreateWaveFile(50000);
            try
            {
                using var effect = fixture.CreateEffect(longWaveFile, new GameAudioEffectParameters { ReverbPreset = null });

                Assert.AreEqual(GameAudioState.Stopped, effect.State);
                fixture.SourceVoice.Verify(voice => voice.SetOutputVoices(It.IsAny<IGameAudioDestinationVoice[]>()), Times.Once);

                using var audioEnd = new ManualResetEventSlim();
                effect.AudioEnd += (sender, args) => audioEnd.Set();

                effect.Play();

                Assert.AreEqual(GameAudioState.Playing, effect.State);
                Assert.IsTrue(audioEnd.Wait(TimeSpan.FromSeconds(10), TestContext.CancellationToken), "The playback thread did not report the audio end.");
                Assert.IsTrue(AudioTestSupport.WaitUntil(() => effect.State == GameAudioState.Stopped && effect.DueToDispose, TimeSpan.FromSeconds(5)),
                    "The effect did not stop after the audio end.");
                Assert.AreEqual(TimeSpan.Zero, effect.Position);

                fixture.SourceVoice.Verify(voice => voice.SubmitSourceBuffer(It.IsAny<GameAudioAudioBuffer>(), It.IsAny<uint[]>()), Times.AtLeastOnce);
            }
            finally
            {
                // The playback thread keeps the wave file open until the effect is disposed.
                AudioTestSupport.DeleteWaveFile(longWaveFile);
            }
        }

        [TestMethod]
        public void Play_WithStartPosition_PlaysFromRequestedPosition()
        {
            using var fixture = new AudioMockFixture();

            // A long file keeps the playback thread busy, so the Playing state is stable.
            string longWaveFile = AudioTestSupport.CreateWaveFile(50000);
            try
            {
                using var effect = fixture.CreateEffect(longWaveFile, new GameAudioEffectParameters { ReverbPreset = null });

                using var audioEnd = new ManualResetEventSlim();
                effect.AudioEnd += (sender, args) => audioEnd.Set();

                effect.Play(TimeSpan.FromMilliseconds(50));

                Assert.AreEqual(GameAudioState.Playing, effect.State);
                Assert.IsTrue(audioEnd.Wait(TimeSpan.FromSeconds(10), TestContext.CancellationToken), "The playback thread did not report the audio end.");
                Assert.IsTrue(AudioTestSupport.WaitUntil(() => effect.State == GameAudioState.Stopped, TimeSpan.FromSeconds(5)),
                    "The effect did not stop after the audio end.");
                Assert.AreEqual(TimeSpan.Zero, effect.Position);

                fixture.SourceVoice.Verify(voice => voice.Start(0), Times.Once);
            }
            finally
            {
                // The playback thread keeps the wave file open until the effect is disposed.
                AudioTestSupport.DeleteWaveFile(longWaveFile);
            }
        }

        [TestMethod]
        public void Play_WhenLooped_FiresLoopEndAndKeepsPlaying()
        {
            using var fixture = new AudioMockFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters { IsLooped = true, ReverbPreset = null });

            using var loopEnd = new ManualResetEventSlim();
            effect.LoopEnd += (sender, args) => loopEnd.Set();

            effect.Play();

            Assert.IsTrue(loopEnd.Wait(TimeSpan.FromSeconds(10), TestContext.CancellationToken), "The looped playback did not report a loop end.");
            Assert.AreEqual(GameAudioState.Playing, effect.State);
            Assert.IsFalse(effect.DueToDispose);

            effect.Stop();
            Assert.AreEqual(GameAudioState.Stopped, effect.State);
        }

        [TestMethod]
        public void PauseResume_WhileBufferQueueIsFull_TransitionsState()
        {
            using var fixture = new AudioMockFixture();
            string largeWaveFile = AudioTestSupport.CreateWaveFile(50000);

            int submittedBuffers = 0;
            using var queueFull = new ManualResetEventSlim();

            fixture.SourceVoice.Setup(voice => voice.SubmitSourceBuffer(It.IsAny<GameAudioAudioBuffer>(), It.IsAny<uint[]>()))
                .Callback(() =>
                {
                    if (Interlocked.Increment(ref submittedBuffers) >= AudioMockFixture.BufferQueueLimit)
                    {
                        queueFull.Set();
                    }
                });
            fixture.SourceVoice.Setup(voice => voice.BuffersQueued)
                .Returns(() => (uint)Math.Min(Volatile.Read(ref submittedBuffers), AudioMockFixture.BufferQueueLimit));

            try
            {
                using var effect = fixture.CreateEffect(largeWaveFile, new GameAudioEffectParameters { ReverbPreset = null });

                effect.Play();

                Assert.IsTrue(queueFull.Wait(TimeSpan.FromSeconds(10), TestContext.CancellationToken), "The playback thread did not fill the source voice buffer queue.");
                Assert.AreEqual(GameAudioState.Playing, effect.State);

                effect.Pause();
                Assert.AreEqual(GameAudioState.Paused, effect.State);

                effect.Resume();
                Assert.AreEqual(GameAudioState.Playing, effect.State);

                effect.Stop();
                Assert.AreEqual(GameAudioState.Stopped, effect.State);

                fixture.SourceVoice.Verify(voice => voice.Stop(), Times.Once);
                fixture.SourceVoice.Verify(voice => voice.Start(), Times.Once);
            }
            finally
            {
                // The playback thread keeps the wave file open until the effect is disposed.
                AudioTestSupport.DeleteWaveFile(largeWaveFile);
            }
        }

        [TestMethod]
        public void Reset_StopsAndPlaysAgain()
        {
            using var fixture = new AudioMockFixture();

            // A long file keeps the playback thread busy, so the playing state is stable.
            string longWaveFile = AudioTestSupport.CreateWaveFile(50000);
            try
            {
                using var effect = fixture.CreateEffect(longWaveFile, new GameAudioEffectParameters { ReverbPreset = null });

                effect.Reset();

                Assert.AreEqual(GameAudioState.Playing, effect.State);

                effect.Stop();
                Assert.AreEqual(GameAudioState.Stopped, effect.State);

                // The playback thread can advance the position once more before noticing the stop.
                Assert.IsLessThanOrEqualTo(TimeSpan.FromMilliseconds(1), effect.Position, "The position must return to the start after stopping");
            }
            finally
            {
                AudioTestSupport.DeleteWaveFile(longWaveFile);
            }
        }

        [TestMethod]
        public void Play_CompletesNonLoopedSound_FiresAudioEndAndMarksDispose()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = false,
                ReverbPreset = null,
            });

            using var endEvent = new ManualResetEventSlim(false);
            effect.AudioEnd += (_, _) => endEvent.Set();

            effect.Play();

            Assert.IsTrue(endEvent.Wait(TimeSpan.FromSeconds(10), TestContext.CancellationToken), "AudioEnd should fire when playback completes.");

            // AudioEnd is raised before the playback thread stops the effect, so wait for the state.
            Assert.IsTrue(AudioTestSupport.WaitUntil(() => effect.State == GameAudioState.Stopped && effect.DueToDispose, TimeSpan.FromSeconds(5)),
                "The effect did not stop after the audio end.");
            Assert.AreEqual(GameAudioState.Stopped, effect.State);
            Assert.IsTrue(effect.DueToDispose);
        }

        [TestMethod]
        public void Play_LoopedSound_FiresLoopEndAndStaysPlaying()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                ReverbPreset = null,
            });

            using var loopEvent = new ManualResetEventSlim(false);
            effect.LoopEnd += (_, _) => loopEvent.Set();

            effect.Play();

            Assert.IsTrue(loopEvent.Wait(TimeSpan.FromSeconds(10), TestContext.CancellationToken), "LoopEnd should fire when a loop completes.");
            Assert.AreEqual(GameAudioState.Playing, effect.State);

            effect.Stop();
            Assert.AreEqual(GameAudioState.Stopped, effect.State);
        }

        [TestMethod]
        public void Play_WhileAlreadyPlaying_DoesNotChangeState()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                ReverbPreset = null,
            });

            effect.Play();
            Assert.AreEqual(GameAudioState.Playing, effect.State);

            effect.Play();
            Assert.AreEqual(GameAudioState.Playing, effect.State);

            effect.Stop();
        }

        [TestMethod]
        public void Pause_ThenResume_ReturnsEffectToPlaying()
        {
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                ReverbPreset = null,
            });

            effect.Play();
            effect.Pause();
            Assert.AreEqual(GameAudioState.Paused, effect.State);

            effect.Resume();
            Assert.AreEqual(GameAudioState.Playing, effect.State);

            effect.Stop();
            Assert.AreEqual(GameAudioState.Stopped, effect.State);
        }

        [TestMethod]
        public void Reset_ReplaysSoundFromBeginning()
        {
            // Loop so the background playback thread does not auto-stop (which could race
            // against Reset's Play and clobber the Playing state).
            using var fixture = new AudioDeviceFixture();
            using var effect = fixture.CreateEffect(new GameAudioEffectParameters
            {
                IsLooped = true,
                ReverbPreset = null,
            });

            effect.Play();
            effect.Reset();

            Assert.AreEqual(GameAudioState.Playing, effect.State);

            effect.Stop();
        }

        [TestMethod]
        public void Play_WithStartPosition_SeeksAndPlays()
        {
            using var fixture = new AudioDeviceFixture();

            // A long file keeps the playback thread busy, so the Playing state is stable.
            string longWaveFile = AudioTestSupport.CreateWaveFile(50000);
            try
            {
                using var effect = fixture.CreateEffect(longWaveFile, new GameAudioEffectParameters
                {
                    IsLooped = false,
                    ReverbPreset = null,
                });

                effect.Play(TimeSpan.FromMilliseconds(50));

                Assert.AreEqual(GameAudioState.Playing, effect.State);

                effect.Stop();
            }
            finally
            {
                // The playback thread keeps the wave file open until the effect is disposed.
                AudioTestSupport.DeleteWaveFile(longWaveFile);
            }
        }
    }
}