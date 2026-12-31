using Engine.BuiltIn.Drawers.Common;
using Engine.Common;

namespace Engine.BuiltIn.Drawers.Deferred
{
    /// <summary>
    /// Skinned position-normal-texture instanced drawer
    /// </summary>
    public class BuiltInPositionNormalTextureSkinnedInstanced : BuiltInDrawer
    {
        /// <summary>
        /// Per material constant buffer
        /// </summary>
        private readonly EngineConstantBuffer<PerMaterialTexture> cbPerMaterial;
        /// <summary>
        /// Linear sampler
        /// </summary>
        private readonly EngineSamplerState linear;
        /// <summary>
        /// Anisotropic sampler
        /// </summary>
        private readonly EngineSamplerState anisotropic;

        /// <summary>
        /// Constructor
        /// </summary>
        public BuiltInPositionNormalTextureSkinnedInstanced(Game game) : base(game)
        {
            SetVertexShader<PositionNormalTextureSkinnedVsI>();
            SetPixelShader<PositionNormalTexturePs>();

            cbPerMaterial = BuiltInShaders.GetConstantBuffer<PerMaterialTexture>();

            linear = BuiltInShaders.GetSamplerLinear();
            anisotropic = BuiltInShaders.GetSamplerAnisotropic();
        }

        /// <inheritdoc/>
        public override void UpdateMaterial(IEngineDeviceContext dc, BuiltInDrawerMaterialState state)
        {
            dc.UpdateConstantBuffer(cbPerMaterial, PerMaterialTexture.Build(state));

            var vertexShader = GetVertexShader<PositionNormalTextureSkinnedVsI>();
            vertexShader?.SetPerMaterialConstantBuffer(cbPerMaterial);

            var pixelShader = GetPixelShader<PositionNormalTexturePs>();
            pixelShader?.SetDiffuseMap(state.Material?.DiffuseTexture);
            pixelShader?.SetSpecularMap(state.Material?.SpecularTexture);
            pixelShader?.SetMetallicMap(state.Material?.MetallicTexture);
            pixelShader?.SetRoughnessMap(state.Material?.RoughnessTexture);
            pixelShader?.SetDiffseSampler(state.UseAnisotropic ? anisotropic : linear);
        }
    }
}
