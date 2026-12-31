using Engine.Common;

namespace Engine
{
    /// <summary>
    /// Structured buffer resource request
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    public class GameResourceStructuredBuffer<T>(string name, T[] values) : IGameResourceRequest where T : unmanaged
    {
        /// <summary>
        /// Values
        /// </summary>
        private readonly T[] values = values;

        /// <inheritdoc/>
        public string Name { get; private set; } = name;
        /// <inheritdoc/>
        public EngineShaderResourceView ResourceView { get; private set; } = new EngineShaderResourceView(name);

        /// <inheritdoc/>
        public void Create(Game game)
        {
            var srv = game.Graphics.CreateStructuredBufferResourceView(Name, values);
            if (srv != null)
            {
                ResourceView.SetResource(srv.GetResource());
            }
        }
    }
}