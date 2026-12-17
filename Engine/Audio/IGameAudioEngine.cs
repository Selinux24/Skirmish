
namespace Engine.Audio
{
    /// <summary>
    /// Engine audio surface consumed by the effect implementation so playback logic can be
    /// exercised with mocks and no audio device.
    /// </summary>
    public interface IGameAudioEngine
    {
        /// <summary>
        /// Current operation set id
        /// </summary>
        uint OperationSet { get; }
        /// <summary>
        /// Output channel count
        /// </summary>
        uint InputChannelCount { get; }
        /// <summary>
        /// Use redirect to LFE
        /// </summary>
        bool UseRedirectToLFE { get; }
        /// <summary>
        /// Speaker channel mask
        /// </summary>
        uint SpeakerMask { get; }
        /// <summary>
        /// Calculates the 3D audio effect
        /// </summary>
        /// <param name="listener">Listener</param>
        /// <param name="emitter">Emitter</param>
        /// <param name="flags">Calculate flags</param>
        /// <param name="elapsedSeconds">Elapsed seconds</param>
        /// <param name="sourceChannels">Source channel count</param>
        /// <returns>Returns the DSP settings</returns>
        GameAudioDspSettings Calculate3D(IGameAudioListener listener, IGameAudioEmitter emitter, GameAudioCalculateFlags flags, float elapsedSeconds, uint sourceChannels);
        /// <summary>
        /// Mastering destination voice
        /// </summary>
        IGameAudioDestinationVoice MasteringDestination { get; }
        /// <summary>
        /// Creates the source voice used by an effect
        /// </summary>
        /// <param name="waveFormat">Wave format</param>
        /// <param name="useFilter">Use filters</param>
        /// <returns>Returns the source voice seam</returns>
        IGameAudioSourceVoice CreateEffectSourceVoice(GameAudioWaveFormat waveFormat, bool useFilter);
        /// <summary>
        /// Creates the reverb voice used by an effect
        /// </summary>
        /// <returns>Returns the reverb voice seam</returns>
        IGameAudioSubmixVoice CreateEffectReverbVoice();
    }
}