using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Ambient occlusion apply pixel shader
    /// </summary>
    public class AmbientOcclusionApplyPs : IShader<EnginePixelShader>
    {
        /// <summary>
        /// Per pass constant buffer
        /// </summary>
        private IEngineConstantBuffer cbPerPass;
        /// <summary>
        /// Diffuse map resource view
        /// </summary>
        private EngineShaderResourceView diffuseMap;
        /// <summary>
        /// Ambient occlusion map resource view
        /// </summary>
        private EngineShaderResourceView ambientOcclusionMap;
        /// <summary>
        /// Emissive map resource view (g-buffer mat2), used to keep emissive materials unaffected by AO
        /// </summary>
        private EngineShaderResourceView emissiveMap;
        /// <summary>
        /// G-buffer world position map resource view, used for the edge-aware blur
        /// </summary>
        private EngineShaderResourceView positionMap;
        /// <summary>
        /// G-buffer world normal map resource view, used for the edge-aware blur
        /// </summary>
        private EngineShaderResourceView normalMap;
        /// <summary>
        /// Linear sampler
        /// </summary>
        private EngineSamplerState samplerLinear;
        /// <summary>
        /// Point sampler
        /// </summary>
        private EngineSamplerState samplerPoint;

        /// <inheritdoc/>
        public EnginePixelShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public AmbientOcclusionApplyPs()
        {
            Shader = BuiltInShaders.CompilePixelShader<AmbientOcclusionApplyPs>("main", PostProcessResources.AmbientOcclusionApply_ps);

            samplerLinear = BuiltInShaders.GetSamplerLinear();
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
        /// Sets the textures
        /// </summary>
        /// <param name="diffuseMap">Diffuse map</param>
        /// <param name="ambientOcclusionMap">Ambient occlusion map</param>
        /// <param name="emissiveMap">Emissive map (g-buffer mat2)</param>
        /// <param name="positionMap">World position map</param>
        /// <param name="normalMap">World normal map</param>
        public void SetTextures(EngineShaderResourceView diffuseMap, EngineShaderResourceView ambientOcclusionMap, EngineShaderResourceView emissiveMap, EngineShaderResourceView positionMap, EngineShaderResourceView normalMap)
        {
            this.diffuseMap = diffuseMap;
            this.ambientOcclusionMap = ambientOcclusionMap;
            this.emissiveMap = emissiveMap;
            this.positionMap = positionMap;
            this.normalMap = normalMap;
        }
        /// <summary>
        /// Sets the sampler state
        /// </summary>
        /// <param name="samplerLinear">Linear sampler</param>
        public void SetLinearSampler(EngineSamplerState samplerLinear)
        {
            this.samplerLinear = samplerLinear;
        }
        /// <summary>
        /// Sets the point sampler state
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
                diffuseMap,
                ambientOcclusionMap,
                emissiveMap,
                positionMap,
                normalMap,
            };

            dc.SetPixelShaderResourceViews(0, rv);

            dc.SetPixelShaderSamplers(0, [samplerLinear, samplerPoint]);
        }
    }
}