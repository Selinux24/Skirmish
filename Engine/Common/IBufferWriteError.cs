
namespace Engine.Common
{
    /// <summary>
    /// Observable buffer write state for components that request buffer writes
    /// </summary>
    /// <remarks>
    /// When a buffer write cannot be produced (buffer not allocated, manager not initialized,
    /// device context unavailable, ...), the component must be flagged as dirty so the
    /// application can observe the problem and react (retry, log, or exit the execution)
    /// </remarks>
    public interface IBufferWriteError
    {
        /// <summary>
        /// Gets whether the last buffer write could not be produced
        /// </summary>
        bool IsWriteError { get; }
        /// <summary>
        /// Gets the descriptive text of the write problem, when there is one
        /// </summary>
        string WriteError { get; }
    }
}