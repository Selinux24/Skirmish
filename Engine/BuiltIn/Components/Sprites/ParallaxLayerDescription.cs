using Engine.Mathematics;

namespace Engine.BuiltIn.Components.Sprites
{
    /// <summary>
    /// Parallax layer description
    /// </summary>
    public class ParallaxLayerDescription
    {
        /// <summary>
        /// Texture file name inside the content folder. Each layer texture is loaded as a slice of the
        /// texture array and drawn tiled
        /// </summary>
        public string Texture { get; set; }
        /// <summary>
        /// Parallax factor relative to the reference position. Zero keeps the layer static, one moves it
        /// with the reference, values between them create depth
        /// </summary>
        public Vector2 Factor { get; set; } = Vector2.One;
        /// <summary>
        /// Tile size, in pixels
        /// </summary>
        public Vector2 TileSize { get; set; } = new Vector2(256f, 256f);
        /// <summary>
        /// Tint color applied to the whole layer
        /// </summary>
        public Color4 Color { get; set; } = Color4.White;
    }
}