using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Ambient occlusion temporal accumulation pixel shader
    /// </summary>
    public class AmbientOcclusionTemporalPs : IShader<EnginePixelShader>
    {
        /// <summary>
        /// Temporal accumulation constant buffer
        /// </summary>
        private IEngineConstantBuffer cbTemporal;
        /// <summary>
        /// Current-frame ambient occlusion resource view
        /// </summary>
        private EngineShaderResourceView currentAoMap;
        /// <summary>
        /// Previous accumulated ambient occlusion history resource view
        /// </summary>
        private EngineShaderResourceView historyAoMap;
        /// <summary>
        /// G-buffer world position map resource view
        /// </summary>
        private EngineShaderResourceView positionMap;
        /// <summary>
        /// Point sampler
        /// </summary>
        private readonly EngineSamplerState samplerPoint;

        /// <inheritdoc/>
        public EnginePixelShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public AmbientOcclusionTemporalPs()
        {
            Shader = BuiltInShaders.CompilePixelShader<AmbientOcclusionTemporalPs>("main", PostProcessResources.AmbientOcclusionTemporal_ps);

            samplerPoint = BuiltInShaders.GetSamplerPoint();
        }

        /// <summary>
        /// Sets the temporal accumulation constant buffer
        /// </summary>
        /// <param name="constantBuffer">Constant buffer</param>
        public void SetPerPassConstantBuffer(IEngineConstantBuffer constantBuffer)
        {
            cbTemporal = constantBuffer;
        }
        /// <summary>
        /// Sets the ambient occlusion and position textures
        /// </summary>
        /// <param name="currentAoMap">Current-frame ambient occlusion map</param>
        /// <param name="historyAoMap">Previous accumulated ambient occlusion history</param>
        /// <param name="positionMap">World position map</param>
        public void SetTextures(EngineShaderResourceView currentAoMap, EngineShaderResourceView historyAoMap, EngineShaderResourceView positionMap)
        {
            this.currentAoMap = currentAoMap;
            this.historyAoMap = historyAoMap;
            this.positionMap = positionMap;
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
            dc.SetPixelShaderConstantBuffers(0,
            [
                cbTemporal,
            ]);

            dc.SetPixelShaderResourceViews(0,
            [
                currentAoMap,
                historyAoMap,
                positionMap,
            ]);

            dc.SetPixelShaderSampler(0, samplerPoint);
        }
    }
}