using System;

namespace Engine.BuiltIn.Components.Sprites
{
    /// <summary>
    /// Parallax component description
    /// </summary>
    public class ParallaxDescription : SceneObjectDescription
    {
        /// <summary>
        /// Creates a default parallax description with the given layers
        /// </summary>
        /// <param name="layers">Parallax layers to draw</param>
        public static ParallaxDescription Default(ParallaxLayerDescription[] layers)
        {
            ArgumentNullException.ThrowIfNull(layers);
            return new ParallaxDescription() { Layers = layers };
        }

        /// <summary>
        /// Content folder that contains the layer textures, relative to the project content directory
        /// </summary>
        public string ContentPath { get; set; } = "Resources";

        /// <summary>
        /// Parallax layers to draw, ordered from far to near. Each texture is loaded as a slice of the
        /// texture array using its position in this collection
        /// </summary>
        public ParallaxLayerDescription[] Layers { get; set; } = [];

        /// <summary>
        /// Class constructor
        /// </summary>
        public ParallaxDescription() : base()
        {
            DepthEnabled = false;
            BlendMode = BlendModes.Alpha;
        }
    }
}