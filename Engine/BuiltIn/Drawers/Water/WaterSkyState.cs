using Engine.Mathematics;

namespace Engine.BuiltIn.Drawers.Water
{
    /// <summary>
    /// Water sky scattering state
    /// </summary>
    /// <remarks>
    /// Carries the parameters needed to replicate a scattering sky inside the water reflections.
    /// The light direction is passed separately to the drawer update, like the sky drawer does.
    /// </remarks>
    public struct WaterSkyState
    {
        /// <summary>
        /// True when a scattering sky is present and the real sky must be used
        /// </summary>
        public bool Enabled { get; set; }
        /// <summary>
        /// Planet radius
        /// </summary>
        public float PlanetRadius { get; set; }
        /// <summary>
        /// Planet atmosphere radius from surface
        /// </summary>
        public float PlanetAtmosphereRadius { get; set; }
        /// <summary>
        /// Sphere inner radius
        /// </summary>
        public float SphereInnerRadius { get; set; }
        /// <summary>
        /// Sphere outer radius
        /// </summary>
        public float SphereOuterRadius { get; set; }
        /// <summary>
        /// Rayleigh scattering constant value
        /// </summary>
        public float RayleighScattering { get; set; }
        /// <summary>
        /// Rayleigh scattering * 4 * PI
        /// </summary>
        public float RayleighScattering4PI { get; set; }
        /// <summary>
        /// Rayleigh scale depth value
        /// </summary>
        public float RayleighScaleDepth { get; set; }
        /// <summary>
        /// Mie scattering constant value
        /// </summary>
        public float MieScattering { get; set; }
        /// <summary>
        /// Mie scattering * 4 * PI
        /// </summary>
        public float MieScattering4PI { get; set; }
        /// <summary>
        /// Sky brightness
        /// </summary>
        public float Brightness { get; set; }
        /// <summary>
        /// Inverse wave length
        /// </summary>
        public Color3 InvWaveLength { get; set; }
        /// <summary>
        /// Scattering scale (1 over the atmosphere thickness)
        /// </summary>
        public float Scale { get; set; }
        /// <summary>
        /// Back color (the fog color used by the sky)
        /// </summary>
        public Color4 BackColor { get; set; }
        /// <summary>
        /// HDR exposure
        /// </summary>
        public float HdrExposure { get; set; }
        /// <summary>
        /// Number of samples
        /// </summary>
        public uint Samples { get; set; }
    }
}