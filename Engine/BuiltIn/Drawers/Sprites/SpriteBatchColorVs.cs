using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.Sprites
{
    /// <summary>
    /// Color sprite batch vertex shader
    /// </summary>
    public class SpriteBatchColorVs : IShader<EngineVertexShader>
    {
        /// <inheritdoc/>
        public EngineVertexShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public SpriteBatchColorVs()
        {
            Shader = BuiltInShaders.CompileVertexShader<SpriteBatchColorVs>("main", UIRenderingResources.SpriteBatchColor_vs);
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
            dc.SetVertexShaderConstantBuffers(0, [BuiltInShaders.GetPerFrameConstantBuffer()]);
        }
    }
}