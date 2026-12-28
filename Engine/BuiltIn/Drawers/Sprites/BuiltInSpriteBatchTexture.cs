using Engine.Common;

namespace Engine.BuiltIn.Drawers.Sprites
{
    /// <summary>
    /// Sprite batch drawer
    /// </summary>
    /// <remarks>Draws many textured sprites with a single instanced draw call</remarks>
    public class BuiltInSpriteBatchTexture : BuiltInDrawer
    {
        /// <summary>
        /// Constructor
        /// </summary>
        public BuiltInSpriteBatchTexture(Game game) : base(game)
        {
            SetVertexShader<SpriteBatchTextureVs>();
            SetPixelShader<SpriteBatchTexturePs>();
        }

        /// <summary>
        /// Updates the sprite batch drawer state
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="texture">Texture array with all the batch textures</param>
        public void UpdateBatch(EngineShaderResourceView texture)
        {
            GetPixelShader<SpriteBatchTexturePs>()?.SetTextureResourceView(texture);
        }
    }
}