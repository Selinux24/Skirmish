using Engine.Mathematics;

namespace Engine.BuiltIn.Drawers.Water
{
    /// <summary>
    /// Water drawer state
    /// </summary>
    public struct BuiltInWaterState
    {
        /// <summary>
        /// Base color
        /// </summary>
        public Color3 BaseColor { get; set; }
        /// <summary>
        /// Water color (with alpha component)
        /// </summary>
        public Color4 WaterColor { get; set; }
        /// <summary>
        /// Wave heigth
        /// </summary>
        public float WaveHeight { get; set; }
        /// <summary>
        /// Wave choppy
        /// </summary>
        public float WaveChoppy { get; set; }
        /// <summary>
        /// Wave speed
        /// </summary>
        public float WaveSpeed { get; set; }
        /// <summary>
        /// Wave frequency
        /// </summary>
        public float WaveFrequency { get; set; }
        /// <summary>
        /// Shader steps
        /// </summary>
        public uint Steps { get; set; }
        /// <summary>
        /// Geometry iterations
        /// </summary>
        public uint GeometryIterations { get; set; }
        /// <summary>
        /// Color iterations
        /// </summary>
        public uint ColorIterations { get; set; }
        /// <summary>
        /// True when a resolved scene texture is available for the refraction effect
        /// </summary>
        public bool RefractionEnabled { get; set; }
        /// <summary>
        /// True when a planar reflection texture is available
        /// </summary>
        public bool PlanarReflectionEnabled { get; set; }
        /// <summary>
        /// True when the camera is below the water plane and the underwater shading applies
        /// </summary>
        public bool Underwater { get; set; }
    }
}
