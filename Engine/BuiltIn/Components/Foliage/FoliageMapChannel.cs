using Engine.BuiltIn.Drawers.Foliage;
using Engine.Common;
using Engine.Mathematics;
using System;

namespace Engine.BuiltIn.Components.Foliage
{
    /// <summary>
    /// Foliage map channel
    /// </summary>
    class FoliageMapChannel : IDisposable
    {
        /// <summary>
        /// Channel index
        /// </summary>
        public int Index;
        /// <summary>
        /// Random seed
        /// </summary>
        public int Seed;
        /// <summary>
        /// Point density
        /// </summary>
        public float Density;
        /// <summary>
        /// Billboard minimum size
        /// </summary>
        public Vector2 MinSize;
        /// <summary>
        /// Billboard maximum size
        /// </summary>
        public Vector2 MaxSize;
        /// <summary>
        /// Delta
        /// </summary>
        public Vector3 Delta;
        /// <summary>
        /// Foliage textures
        /// </summary>
        public EngineShaderResourceView Textures;
        /// <summary>
        /// Foliage normal maps
        /// </summary>
        public EngineShaderResourceView NormalMaps;
        /// <summary>
        /// Foliage texture count
        /// </summary>
        public uint TextureCount;
        /// <summary>
        /// Foliage normal map count
        /// </summary>
        public uint NormalMapCount;
        /// <summary>
        /// Tint color
        /// </summary>
        public Vector4 TintColor;
        /// <summary>
        /// Foliage start radius
        /// </summary>
        public float StartRadius;
        /// <summary>
        /// Foliage end radius
        /// </summary>
        public float EndRadius;
        /// <summary>
        /// Wind effect
        /// </summary>
        public float WindEffect;
        /// <summary>
        /// Wind stiffness: scales down the wind influence, 1 ignores the wind completely
        /// </summary>
        public float WindStiffness;
        /// <summary>
        /// Geometry output count
        /// </summary>
        public BuiltInFoliageInstances Count;

        /// <summary>
        /// Destructor
        /// </summary>
        ~FoliageMapChannel()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <inheritdoc/>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        /// <summary>
        /// Resource disposal
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            // Textures and NormalMaps are owned by the global ResourceManager cache,
            // which disposes them on Game.Dispose. Disposing them here would poison
            // the cache, returning a dead SRV on subsequent scene entries.
            Textures = null;
            NormalMaps = null;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"Channel_{Index}; Seed: {Seed}; StartRadius: {StartRadius}; EndRadius: {EndRadius}; Instances: {Count}";
        }
    }
}
