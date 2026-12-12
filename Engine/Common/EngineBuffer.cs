using System;

namespace Engine.Common
{
    using Buffer = Vortice.Direct3D11.ID3D11Buffer;

    /// <summary>
    /// Engine buffer
    /// </summary>
    public class EngineBuffer : IDisposable
    {
        /// <summary>
        /// Buffer
        /// </summary>
        private readonly Buffer buffer;

        /// <summary>
        /// Name
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Buffer size in bytes
        /// </summary>
        public uint Size { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name</param>
        /// <param name="buffer">Buffer</param>
        /// <param name="sizeInBytes">Buffer size in bytes</param>
        internal EngineBuffer(string name, Buffer buffer, uint sizeInBytes = 0)
        {
            Name = name;
            Size = sizeInBytes;
            this.buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));

            this.buffer.DebugName = name;
        }
        /// <summary>
        /// Destructor
        /// </summary>
        ~EngineBuffer()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <inheritdoc/>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        /// <summary>
        /// Dispose resources
        /// </summary>
        /// <param name="disposing">Free managed resources</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                buffer?.Dispose();
            }
        }

        /// <summary>
        /// Gets the internal buffer
        /// </summary>
        internal Buffer GetBuffer()
        {
            return buffer;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return Name;
        }
    }
}
