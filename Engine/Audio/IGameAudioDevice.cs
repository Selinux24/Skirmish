using System;

namespace Engine.Audio
{
    /// <summary>
    /// Managed seam over the XAudio2 device. Production wraps the native device; tests can mock it
    /// without an audio endpoint.
    /// </summary>
    public interface IGameAudioDevice : IDisposable
    {
        /// <summary>
        /// Starts the audio device
        /// </summary>
        void StartEngine();
        /// <summary>
        /// Stops the audio device
        /// </summary>
        void StopEngine();
        /// <summary>
        /// Commits the specified operation set
        /// </summary>
        /// <param name="operationSet">Operation set</param>
        void CommitChanges(uint operationSet);
        /// <summary>
        /// Creates a source voice
        /// </summary>
        /// <param name="waveFormat">Wave format</param>
        /// <param name="useFilter">Use filters</param>
        /// <returns>Returns the source voice</returns>
        IGameAudioSourceVoice CreateSourceVoice(GameAudioWaveFormat waveFormat, bool useFilter);
        /// <summary>
        /// Creates a submix voice
        /// </summary>
        /// <param name="inputChannelCount">Input channels</param>
        /// <param name="inputSampleRate">Input sample rate</param>
        /// <returns>Returns the submix voice</returns>
        IGameAudioSubmixVoice CreateSubmixVoice(uint inputChannelCount, uint inputSampleRate);
    }
}