using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.PostProcess
{
    /// <summary>
    /// Ambient occlusion measurement compute shader
    /// </summary>
    public class AmbientOcclusionMeasureCs : IShader<EngineComputeShader>
    {
        /// <summary>
        /// Ambient occlusion map resource view
        /// </summary>
        private EngineShaderResourceView aoMap;
        /// <summary>
        /// G-buffer world position map resource view
        /// </summary>
        private EngineShaderResourceView positionMap;

        /// <inheritdoc/>
        public EngineComputeShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public AmbientOcclusionMeasureCs()
        {
            Shader = BuiltInShaders.CompileComputeShader<AmbientOcclusionMeasureCs>("main", PostProcessResources.AmbientOcclusionMeasure_cs, "cs_5_0");
        }
        /// <summary>
        /// Sets the input textures
        /// </summary>
        /// <param name="aoMap">Ambient occlusion map</param>
        /// <param name="positionMap">World position map</param>
        public void SetTextures(EngineShaderResourceView aoMap, EngineShaderResourceView positionMap)
        {
            this.aoMap = aoMap;
            this.positionMap = positionMap;
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
            dc.SetComputeShaderResourceViews(0,
            [
                aoMap,
                positionMap,
            ]);
        }
    }
}