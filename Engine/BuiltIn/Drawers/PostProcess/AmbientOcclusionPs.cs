using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Ambient occlusion pixel shader
    /// </summary>
    public class AmbientOcclusionPs : IShader<EnginePixelShader>
    {
        /// <summary>
        /// Per pass constant buffer
        /// </summary>
        private IEngineConstantBuffer cbPerPass;
        /// <summary>
        /// G-buffer world position map resource view
        /// </summary>
        private EngineShaderResourceView positionMap;
        /// <summary>
        /// G-buffer world normal map resource view
        /// </summary>
        private EngineShaderResourceView normalMap;
        /// <summary>
        /// Point sampler
        /// </summary>
        private EngineSamplerState samplerPoint;

        /// <inheritdoc/>
        public EnginePixelShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public AmbientOcclusionPs()
        {
            Shader = BuiltInShaders.CompilePixelShader<AmbientOcclusionPs>("main", PostProcessResources.AmbientOcclusion_ps);

            samplerPoint = BuiltInShaders.GetSamplerPoint();
        }

        /// <summary>
        /// Sets per pass constant buffer
        /// </summary>
        /// <param name="constantBuffer">Constant buffer</param>
        public void SetPerPassConstantBuffer(IEngineConstantBuffer constantBuffer)
        {
            cbPerPass = constantBuffer;
        }
        /// <summary>
        /// Sets the g-buffer textures
        /// </summary>
        /// <param name="positionMap">World position map</param>
        /// <param name="normalMap">World normal map</param>
        public void SetTextures(EngineShaderResourceView positionMap, EngineShaderResourceView normalMap)
        {
            this.positionMap = positionMap;
            this.normalMap = normalMap;
        }
        /// <summary>
        /// Sets the sampler state
        /// </summary>
        /// <param name="samplerPoint">Point sampler</param>
        public void SetPointSampler(EngineSamplerState samplerPoint)
        {
            this.samplerPoint = samplerPoint;
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
            var cb = new[]
            {
                BuiltInShaders.GetPerFrameConstantBuffer(),
                cbPerPass,
            };

            dc.SetPixelShaderConstantBuffers(0, cb);

            var rv = new[]
            {
                positionMap,
                normalMap,
            };

            dc.SetPixelShaderResourceViews(0, rv);

            dc.SetPixelShaderSampler(0, samplerPoint);
        }
    }
}