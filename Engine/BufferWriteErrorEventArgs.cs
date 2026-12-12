using System;

namespace Engine
{
    /// <summary>
    /// Reason of a buffer write error
    /// </summary>
    public enum BufferWriteErrorReason
    {
        /// <summary>
        /// Device context was not available
        /// </summary>
        NoDeviceContext,
        /// <summary>
        /// Buffer descriptor was not ready for use (no valid buffer description index)
        /// </summary>
        DescriptorNotReady,
        /// <summary>
        /// Buffer manager was not initialized. A retry on next frame may succeed
        /// </summary>
        ManagerNotInitialized,
        /// <summary>
        /// No GPU buffer was allocated for the requested buffer description
        /// </summary>
        BufferNotAllocated,
        /// <summary>
        /// GPU buffer write (map or copy) failed
        /// </summary>
        GpuWriteFailed,
        /// <summary>
        /// The font map could not be loaded: text cannot be drawn
        /// </summary>
        FontMapNotLoaded
    }
    /// <summary>
    /// Buffer write error event arguments
    /// </summary>
    public class BufferWriteErrorEventArgs : EventArgs
    {
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="bufferId">Buffer descriptor Id, when available</param>
        /// <param name="bufferDescriptionIndex">Buffer description index in the buffer manager</param>
        /// <param name="reason">Reason of the write error</param>
        /// <param name="details">Extra details of the error</param>
        public BufferWriteErrorEventArgs(string bufferId, int bufferDescriptionIndex, BufferWriteErrorReason reason, string details)
        {
            BufferId = bufferId;
            BufferDescriptionIndex = bufferDescriptionIndex;
            Reason = reason;
            Details = details;
        }
        /// <summary>
        /// Buffer descriptor Id, when available
        /// </summary>
        public string BufferId { get; }
        /// <summary>
        /// Buffer description index in the buffer manager
        /// </summary>
        public int BufferDescriptionIndex { get; }
        /// <summary>
        /// Reason of the write error
        /// </summary>
        public BufferWriteErrorReason Reason { get; }
        /// <summary>
        /// Extra details of the error
        /// </summary>
        public string Details { get; }
    }
}