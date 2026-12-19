using Engine.Audio;
using Moq;
using System;
using System.Threading;

namespace Engine.AudioTests
{
    /// <summary>
    /// Mocked device, mastering voice, submix voice and source voice so AudioEngine and AudioEffect
    /// run without an audio endpoint.
    /// </summary>
    sealed class AudioMockFixture : IDisposable
    {
        public const uint SampleRate = 48000;
        public const uint Channels = 2;
        public const int BufferQueueLimit = 3;

        private readonly AudioEngine audio;
        private readonly string waveFile;

        public AudioMockFixture()
        {
            Device = new Mock<IGameAudioDevice>();
            MasteringVoice = new Mock<IGameAudioMasteringVoice>();
            SubmixVoice = new Mock<IGameAudioSubmixVoice>();
            SourceVoice = new Mock<IGameAudioSourceVoice>();

            // Keeping BuffersQueued below the queue limit prevents WaitBufferEnd from blocking.
            SourceVoice.Setup(voice => voice.BuffersQueued).Returns(0);
            SourceVoice.Setup(voice => voice.InputChannels).Returns(1);
            SourceVoice.Setup(voice => voice.Volume).Returns(1f);

            // Pace buffer submission at the real audio consumption rate, like a device draining
            // buffers in real time. Without this the mocked voice accepts the whole file almost
            // instantly, so the playback thread can reach the stopped state before an assertion
            // observes the Playing state (a race the longer wave file alone cannot prevent).
            SourceVoice
                .Setup(voice => voice.SubmitSourceBuffer(It.IsAny<GameAudioAudioBuffer>(), It.IsAny<uint[]>()))
                .Callback<GameAudioAudioBuffer, uint[]>((buffer, _) => Thread.Sleep(PlaybackDelay(buffer)));

            SubmixVoice.Setup(voice => voice.InputChannels).Returns(Channels);

            MasteringVoice.SetupProperty(voice => voice.Volume, 1f);
            MasteringVoice.Setup(voice => voice.InputChannels).Returns(Channels);
            MasteringVoice.Setup(voice => voice.InputSampleRate).Returns(SampleRate);
            MasteringVoice.Setup(voice => voice.ChannelMask).Returns((int)AudioSpeakers.Stereo);

            Device.Setup(device => device.CreateSourceVoice(It.IsAny<GameAudioWaveFormat>(), It.IsAny<bool>())).Returns(SourceVoice.Object);
            Device.Setup(device => device.CreateSubmixVoice(It.IsAny<uint>(), It.IsAny<uint>())).Returns(SubmixVoice.Object);

            audio = new AudioEngine(Device.Object, MasteringVoice.Object);
            waveFile = AudioTestSupport.CreateWaveFile();
        }

        public Mock<IGameAudioDevice> Device { get; }
        public Mock<IGameAudioMasteringVoice> MasteringVoice { get; }
        public Mock<IGameAudioSubmixVoice> SubmixVoice { get; }
        public Mock<IGameAudioSourceVoice> SourceVoice { get; }

        public AudioEngine Audio => audio;
        public string WaveFile => waveFile;

        /// <summary>
        /// Creates an effect playing the fixture wave file.
        /// </summary>
        public AudioEffect CreateEffect(GameAudioEffectParameters parameters)
            => new(audio, waveFile, parameters);

        /// <summary>
        /// Creates an effect playing the given wave file.
        /// </summary>
        public AudioEffect CreateEffect(string fileName, GameAudioEffectParameters parameters)
            => new(audio, fileName, parameters);

        /// <summary>
        /// Simulated real-time playback delay for a submitted buffer. The fixture wave files are
        /// mono 16-bit, so each sample frame occupies two bytes.
        /// </summary>
        static TimeSpan PlaybackDelay(GameAudioAudioBuffer buffer)
        {
            double sampleFrames = buffer.AudioBytes / 2.0;
            return TimeSpan.FromSeconds(sampleFrames / SampleRate);
        }

        public void Dispose()
        {
            audio.Dispose();
            AudioTestSupport.DeleteWaveFile(waveFile);
        }
    }
}