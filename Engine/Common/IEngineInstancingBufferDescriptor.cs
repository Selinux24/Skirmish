
namespace Engine.Common
{
    /// <summary>
    /// Engine instancing buffer descriptor interface
    /// </summary>
    public interface IEngineInstancingBufferDescriptor : IEngineDescriptor
    {
        /// <summary>
        /// Instances
        /// </summary>
        uint Instances { get; set; }
        /// <summary>
        /// Vertex buffer binding index in the manager list
        /// </summary>
        int BufferBindingIndex { get; set; }

        /// <summary>
        /// Gets whether the instancing data is of the specified type
        /// </summary>
        /// <param name="instancingData">Instancing data</param>
        bool OfType<TData>() where TData : struct, IInstacingData;

        /// <summary>
        /// Gets the input element collection
        /// </summary>
        /// <returns></returns>
        EngineInputElement[] GetInput();

        /// <summary>
        /// Copies the descriptor
        /// </summary>
        IEngineInstancingBufferDescriptor Copy();
    }
}
