using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.Sprites
{
    /// <summary>
    /// Texture sprite batch vertex shader
    /// </summary>
    public class SpriteBatchTextureVs : IShader<EngineVertexShader>
    {
        /// <inheritdoc/>
        public EngineVertexShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public SpriteBatchTextureVs()
        {
            Shader = BuiltInShaders.CompileVertexShader<SpriteBatchTextureVs>("main", UIRenderingResources.SpriteBatchTexture_vs);
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
            dc.SetVertexShaderConstantBuffers(0, [BuiltInShaders.GetPerFrameConstantBuffer()]);
        }
    }
}