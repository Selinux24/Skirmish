using System;

namespace Engine
{
    /// <summary>
    /// Object classification layers for vision and detection systems
    /// </summary>
    [Flags]
    public enum ObjectLayers
    {
        /// <summary>
        /// Not classified
        /// </summary>
        None = 0,
        /// <summary>
        /// Infantry unit
        /// </summary>
        Unit = 1,
        /// <summary>
        /// Ground vehicle
        /// </summary>
        Vehicle = 2,
        /// <summary>
        /// Aircraft
        /// </summary>
        Aircraft = 4,
        /// <summary>
        /// Building or structure
        /// </summary>
        Structure = 8,
        /// <summary>
        /// Vegetation
        /// </summary>
        Foliage = 16,
    }
}