using System;

namespace Engine.Audio
{
    /// <summary>
    /// Managed seam over the XAudio2 source voice used to play a wave file.
    /// </summary>
    public interface IGameAudioSourceVoice : IDisposable
    {
        /// <summary>
        /// Volume
        /// </summary>
        float Volume { get; }
        /// <summary>
        /// Input channel count
        /// </summary>
        uint InputChannels { get; }
        /// <summary>
        /// Queued buffer count
        /// </summary>
        uint BuffersQueued { get; }
        /// <summary>
        /// Fired when a buffer reaches its end
        /// </summary>
        event Action BufferEnd;
        /// <summary>
        /// Starts playback
        /// </summary>
        /// <param name="flags">Start flags</param>
        void Start(uint flags);
        /// <summary>
        /// Starts playback
        /// </summary>
        void Start();
        /// <summary>
        /// Stops playback
        /// </summary>
        /// <param name="flags">Stop flags</param>
        void Stop(uint flags);
        /// <summary>
        /// Stops playback
        /// </summary>
        void Stop();
        /// <summary>
        /// Sets the volume
        /// </summary>
        /// <param name="volume">Volume value</param>
        /// <param name="operationSet">Operation set</param>
        void SetVolume(float volume, uint operationSet);
        /// <summary>
        /// Sets the frequency ratio
        /// </summary>
        /// <param name="frequencyRatio">Frequency ratio</param>
        /// <param name="operationSet">Operation set</param>
        void SetFrequencyRatio(float frequencyRatio, uint operationSet);
        /// <summary>
        /// Submits a source buffer
        /// </summary>
        /// <param name="audioBuffer">Audio buffer</param>
        /// <param name="buffers">Buffer count array</param>
        void SubmitSourceBuffer(GameAudioAudioBuffer audioBuffer, uint[] buffers);
        /// <summary>
        /// Sets the output voices
        /// </summary>
        /// <param name="destinations">Destination voices</param>
        void SetOutputVoices(IGameAudioDestinationVoice[] destinations);
        /// <summary>
        /// Sets the output matrix
        /// </summary>
        /// <param name="destination">Destination voice</param>
        /// <param name="sourceChannels">Source channels</param>
        /// <param name="destinationChannels">Destination channels</param>
        /// <param name="matrix">Matrix coefficients</param>
        void SetOutputMatrix(IGameAudioDestinationVoice destination, uint sourceChannels, uint destinationChannels, float[] matrix);
        /// <summary>
        /// Sets the output filter parameters
        /// </summary>
        /// <param name="destination">Destination voice</param>
        /// <param name="parameters">Filter parameters</param>
        /// <param name="operationSet">Operation set</param>
        void SetOutputFilterParameters(IGameAudioDestinationVoice destination, GameAudioFilterParameters parameters, uint operationSet);
        /// <summary>
        /// Destroys the voice
        /// </summary>
        void DestroyVoice();
    }
}