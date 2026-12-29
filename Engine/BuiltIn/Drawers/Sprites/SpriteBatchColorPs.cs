using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.Sprites
{
    /// <summary>
    /// Color sprite batch pixel shader
    /// </summary>
    public class SpriteBatchColorPs : IShader<EnginePixelShader>
    {
        /// <inheritdoc/>
        public EnginePixelShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public SpriteBatchColorPs()
        {
            Shader = BuiltInShaders.CompilePixelShader<SpriteBatchColorPs>("main", UIRenderingResources.SpriteBatchColor_ps);
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
        }
    }
}