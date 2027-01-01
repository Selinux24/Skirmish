using Engine.Common;
using Engine.Shaders.Properties;

namespace Engine.BuiltIn.Drawers.Forward
{
    /// <summary>
    /// Position normal texture tangent pixel shader
    /// </summary>
    public class PositionNormalTextureTangentPs : IShader<EnginePixelShader>
    {
        /// <summary>
        /// Diffuse map resource view
        /// </summary>
        private EngineShaderResourceView diffuseMapArray;
        /// <summary>
        /// Specular map resource view
        /// </summary>
        private EngineShaderResourceView specularMapArray;
        /// <summary>
        /// Metallic map resource view
        /// </summary>
        private EngineShaderResourceView metallicMapArray;
        /// <summary>
        /// Roughness map resource view
        /// </summary>
        private EngineShaderResourceView roughnessMapArray;
        /// <summary>
        /// Diffuse sampler
        /// </summary>
        private EngineSamplerState samplerDiffuse;
        /// <summary>
        /// Normal map resource view
        /// </summary>
        private EngineShaderResourceView normalMapArray;
        /// <summary>
        /// Normal sampler
        /// </summary>
        private EngineSamplerState samplerNormal;

        /// <inheritdoc/>
        public EnginePixelShader Shader { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public PositionNormalTextureTangentPs()
        {
            Shader = BuiltInShaders.CompilePixelShader<PositionNormalTextureTangentPs>("main", ForwardRenderingResources.PositionNormalTextureTangent_ps);

            samplerDiffuse = BuiltInShaders.GetSamplerLinear();
            samplerNormal = BuiltInShaders.GetSamplerLinear();
        }

        /// <summary>
        /// Sets the diffuse map array
        /// </summary>
        /// <param name="diffuseMapArray">Diffuse map array</param>
        public void SetDiffuseMap(EngineShaderResourceView diffuseMapArray)
        {
            this.diffuseMapArray = diffuseMapArray;
        }
        /// <summary>
        /// Sets the specular map array
        /// </summary>
        /// <param name="specularMapArray">Specular map array</param>
        public void SetSpecularMap(EngineShaderResourceView specularMapArray)
        {
            this.specularMapArray = specularMapArray;
        }
        /// <summary>
        /// Sets the metallic map array
        /// </summary>
        /// <param name="metallicMapArray">Metallic map array</param>
        public void SetMetallicMap(EngineShaderResourceView metallicMapArray)
        {
            this.metallicMapArray = metallicMapArray;
        }
        /// <summary>
        /// Sets the roughness map array
        /// </summary>
        /// <param name="roughnessMapArray">Roughness map array</param>
        public void SetRoughnessMap(EngineShaderResourceView roughnessMapArray)
        {
            this.roughnessMapArray = roughnessMapArray;
        }
        /// <summary>
        /// Sets the diffuse sampler state
        /// </summary>
        /// <param name="samplerDiffuse">Diffuse sampler</param>
        public void SetDiffseSampler(EngineSamplerState samplerDiffuse)
        {
            this.samplerDiffuse = samplerDiffuse;
        }
        /// <summary>
        /// Sets the normal map array
        /// </summary>
        /// <param name="normalMapArray">Normal map array</param>
        public void SetNormalMap(EngineShaderResourceView normalMapArray)
        {
            this.normalMapArray = normalMapArray;
        }
        /// <summary>
        /// Sets the normal sampler state
        /// </summary>
        /// <param name="samplerNormal">Normal sampler</param>
        public void SetNormalSampler(EngineSamplerState samplerNormal)
        {
            this.samplerNormal = samplerNormal;
        }

        /// <inheritdoc/>
        public void SetShaderResources(IEngineDeviceContext dc)
        {
            var cb = new[]
            {
                BuiltInShaders.GetPerFrameConstantBuffer(),
                BuiltInShaders.GetHemisphericConstantBuffer(),
                BuiltInShaders.GetDirectionalsConstantBuffer(),
                BuiltInShaders.GetSpotsConstantBuffer(),
                BuiltInShaders.GetPointsConstantBuffer(),
                BuiltInShaders.GetGlobalConstantBuffer(),
            };

            dc.SetPixelShaderConstantBuffers(0, cb);

            var rv = new[]
            {
                BuiltInShaders.GetShadowMapDirResourceView(),
                BuiltInShaders.GetShadowMapSpotResourceView(),
                BuiltInShaders.GetShadowMapPointResourceView(),
                diffuseMapArray,
                normalMapArray,
                // An unbound specular slot samples as zero and would kill the highlight, so it falls back to white
                specularMapArray ?? BuiltInShaders.GetWhiteTextureResourceView(),
                // The masks scale the metallic and roughness scalars, so a missing map falls back to white and leaves them untouched
                metallicMapArray ?? BuiltInShaders.GetWhiteTextureResourceView(),
                roughnessMapArray ?? BuiltInShaders.GetWhiteTextureResourceView(),
            };

            dc.SetPixelShaderResourceViews(0, rv);

            var ss = new[]
            {
                samplerDiffuse,
                samplerNormal,
            };

            dc.SetPixelShaderSamplers(0, ss);

            ss =
            [
                BuiltInShaders.GetSamplerComparisonLessEqualBorder(),
                BuiltInShaders.GetSamplerComparisonLessEqualClamp(),
            ];

            dc.SetPixelShaderSamplers(10, ss);
        }
    }
}
