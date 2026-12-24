using System;
using Vortice.Direct3D11;

namespace Engine.Common
{
    /// <summary>
    /// Unordered access view
    /// </summary>
    public class EngineUnorderedAccessView : IDisposable
    {
        /// <summary>
        /// Unordered access view
        /// </summary>
        private ID3D11UnorderedAccessView uav = null;
        /// <summary>
        /// Name
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name</param>
        public EngineUnorderedAccessView(string name)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name), "An unordered access view name must be specified.");
        }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name</param>
        /// <param name="view">Unordered access view</param>
        public EngineUnorderedAccessView(string name, ID3D11UnorderedAccessView view)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name), "An unordered access view name must be specified.");

            SetResource(view);
        }
        /// <summary>
        /// Destructor
        /// </summary>
        ~EngineUnorderedAccessView()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <summary>
        /// Dispose resources
        /// </summary>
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
                uav?.Dispose();
                uav = null;
            }
        }

        /// <summary>
        /// Get the internal unordered access view
        /// </summary>
        /// <returns>Returns the internal unordered access view</returns>
        internal ID3D11UnorderedAccessView GetResource()
        {
            return uav;
        }
        /// <summary>
        /// Sets the internal unordered access view
        /// </summary>
        /// <param name="view">Unordered access view</param>
        internal void SetResource(ID3D11UnorderedAccessView view)
        {
            uav = view ?? throw new ArgumentNullException(nameof(view), "An unordered access view must be specified.");

            uav.DebugName = Name;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"{nameof(EngineUnorderedAccessView)} {Name}";
        }
    }
}