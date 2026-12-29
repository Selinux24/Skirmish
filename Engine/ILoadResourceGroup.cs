using System.Threading.Tasks;

namespace Engine
{
    /// <summary>
    /// Load resource group interface
    /// </summary>
    public interface ILoadResourceGroup
    {
        /// <summary>
        /// Group identifier
        /// </summary>
        string Id { get; set; }
        /// <summary>
        /// Gets or sets the scene that requested the group
        /// </summary>
        Scene Owner { get; set; }
        /// <summary>
        /// Process the load resource group
        /// </summary>
        Task Process();
        /// <summary>
        /// Ends the load resource group
        /// </summary>
        Task End();
    }
}
