using Engine.Audio;
using System;

namespace Engine.AudioTests
{
    /// <summary>
    /// Audio engine backed by the real audio device, with a temporary wave file for effects.
    /// </summary>
    internal sealed class AudioDeviceFixture : IDisposable
    {
        private readonly IGameAudio audio;
        private readonly string waveFile;

        public AudioDeviceFixture()
        {
            audio = AudioTestSupport.Create();
            waveFile = AudioTestSupport.CreateWaveFile();
        }

        public IGameAudio Audio => audio;
        public string WaveFile => waveFile;

        /// <summary>
        /// Creates an effect playing the fixture wave file.
        /// </summary>
        public IGameAudioEffect CreateEffect(GameAudioEffectParameters parameters)
            => audio.CreateEffect(waveFile, parameters);

        /// <summary>
        /// Creates an effect playing the given wave file.
        /// </summary>
        public IGameAudioEffect CreateEffect(string fileName, GameAudioEffectParameters parameters)
            => audio.CreateEffect(fileName, parameters);

        public void Dispose()
        {
            audio.Dispose();
            AudioTestSupport.DeleteWaveFile(waveFile);
        }
    }
}