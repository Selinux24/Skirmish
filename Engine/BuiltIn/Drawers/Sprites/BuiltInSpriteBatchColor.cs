
namespace Engine.BuiltIn.Drawers.Sprites
{
    /// <summary>
    /// Color sprite batch drawer
    /// </summary>
    /// <remarks>Draws many colored sprites with a single instanced draw call, without textures</remarks>
    public class BuiltInSpriteBatchColor : BuiltInDrawer
    {
        /// <summary>
        /// Constructor
        /// </summary>
        public BuiltInSpriteBatchColor(Game game) : base(game)
        {
            SetVertexShader<SpriteBatchColorVs>();
            SetPixelShader<SpriteBatchColorPs>();
        }
    }
}