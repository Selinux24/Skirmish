using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.Sprites
{
    /// <summary>
    /// Texture sprite batch pixel shader
    /// </summary>
    public class SpriteBatchTexturePs : IShader<EnginePixelShader>
    {
        /// <summary>
        /// Texture
        /// </summary>
        private EngineShaderResourceView texture;
        /// <summary>
        /// Texture sampler
        /// </summary>
        private readonly EngineSamplerState textureSampler;

        /// <inheritdoc/>
        public EnginePixelShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public SpriteBatchTexturePs()
        {
            Shader = BuiltInShaders.CompilePixelShader<SpriteBatchTexturePs>("main", UIRenderingResources.SpriteBatchTexture_ps);

            textureSampler = BuiltInShaders.GetSamplerLinear();
        }
        /// <summary>
        /// Sets the sprite batch texture
        /// </summary>
        /// <param name="texture">Texture</param>
        public void SetTextureResourceView(EngineShaderResourceView texture)
        {
            this.texture = texture;
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
            dc.SetPixelShaderResourceView(0, texture);

            dc.SetPixelShaderSampler(0, textureSampler);
        }
    }
}