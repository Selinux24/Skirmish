using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.Water
{
    /// <summary>
    /// Water pixel shader
    /// </summary>
    public class WaterPs : IShader<EnginePixelShader>
    {
        /// <summary>
        /// Per water constant buffer
        /// </summary>
        private IEngineConstantBuffer cbPerWater;

        /// <summary>
        /// Per water sky constant buffer
        /// </summary>
        private IEngineConstantBuffer cbWaterSky;
        /// <summary>
        /// Refraction target texture: resolved opaque scene, null to fall back to the procedural water
        /// </summary>
        private EngineShaderResourceView refractionTarget;
        /// <summary>
        /// Refraction sampler
        /// </summary>
        private readonly EngineSamplerState samplerRefraction;

        /// <inheritdoc/>
        public EnginePixelShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public WaterPs()
        {
            Shader = BuiltInShaders.CompilePixelShader<WaterPs>("main", ForwardRenderingResources.Water_ps);

            var samplerDesc = EngineSamplerStateDescription.Default();
            samplerDesc.Filter = Filter.MinMagMipLinear;
            samplerDesc.AddressU = TextureAddressMode.Clamp;
            samplerDesc.AddressV = TextureAddressMode.Clamp;

            samplerRefraction = BuiltInShaders.GetSamplerCustom($"{nameof(WaterPs)}.RefractionSampler", samplerDesc);
        }

        /// <summary>
        /// Sets per water constant buffer
        /// </summary>
        public void SetPerWaterConstantBuffer(IEngineConstantBuffer constantBuffer)
        {
            cbPerWater = constantBuffer;
        }

        /// <summary>
        /// Sets per water sky constant buffer
        /// </summary>
        public void SetWaterSkyConstantBuffer(IEngineConstantBuffer constantBuffer)
        {
            cbWaterSky = constantBuffer;
        }
        /// <summary>
        /// Sets the refraction target texture, null to fall back to the procedural water
        /// </summary>
        public void SetRefractionTarget(EngineShaderResourceView target)
        {
            refractionTarget = target;
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
            var cb = new[]
            {
                BuiltInShaders.GetPerFrameConstantBuffer(),
                BuiltInShaders.GetDirectionalsConstantBuffer(),
                cbPerWater,
                cbWaterSky,
            };

            dc.SetPixelShaderConstantBuffers(0, cb);

            if (refractionTarget != null)
            {
                dc.SetPixelShaderResourceViews(0, [refractionTarget]);
                dc.SetPixelShaderSampler(0, samplerRefraction);
            }
        }
    }
}
