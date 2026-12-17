
namespace Engine.Audio
{
    /// <summary>
    /// A voice that can receive output sends (mastering or reverb submix voice).
    /// </summary>
    public interface IGameAudioDestinationVoice
    {
        /// <summary>
        /// Input channel count
        /// </summary>
        uint InputChannels { get; }
    }
}