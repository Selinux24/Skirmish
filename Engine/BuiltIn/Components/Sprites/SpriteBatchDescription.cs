using Engine.Mathematics;

namespace Engine.BuiltIn.Components.Sprites
{
    /// <summary>
    /// Sprite batch description
    /// </summary>
    public class SpriteBatchDescription : SceneObjectDescription
    {
        /// <summary>
        /// Gets a sprite batch description
        /// </summary>
        /// <param name="textures">Texture file names</param>
        /// <param name="capacity">Maximum number of sprites in the batch</param>
        public static SpriteBatchDescription Default(string[] textures, int capacity = 256)
        {
            return new()
            {
                Textures = textures,
                Capacity = capacity,
            };
        }
        /// <summary>
        /// Gets a color sprite batch description
        /// </summary>
        /// <param name="capacity">Maximum number of sprites in the batch</param>
        /// <remarks>The batch draws colored sprites, without textures</remarks>
        public static SpriteBatchDescription Default(int capacity = 256)
        {
            return new()
            {
                Capacity = capacity,
            };
        }

        /// <summary>
        /// Content path
        /// </summary>
        public string ContentPath { get; set; } = "Resources";
        /// <summary>
        /// Batch textures. Each texture is a slice of the texture array
        /// </summary>
        /// <remarks>When the list is empty, the batch draws colored sprites only</remarks>
        public string[] Textures { get; set; } = [];
        /// <summary>
        /// Maximum number of sprites drawn by the batch
        /// </summary>
        public int Capacity { get; set; } = 256;
        /// <summary>
        /// Color used by the sprites that do not specify one
        /// </summary>
        public Color4 DefaultColor { get; set; } = Color4.White;

        /// <summary>
        /// Constructor
        /// </summary>
        public SpriteBatchDescription()
            : base()
        {
            DepthEnabled = false;
            BlendMode = BlendModes.Alpha;
        }
    }
}