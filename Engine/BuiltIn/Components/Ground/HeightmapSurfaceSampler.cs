using Engine.Mathematics;
using System;

namespace Engine.BuiltIn.Components.Ground
{
    /// <summary>
    /// Analytical bilinear sampler over a height map surface
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="heightMap">Height map</param>
    /// <param name="cellSize">Cell size</param>
    /// <param name="maximumHeight">Maximum height</param>
    /// <param name="heightCurve">Height curve</param>
    class HeightmapSurfaceSampler(HeightMap heightMap, float cellSize, float maximumHeight, Curve heightCurve) : IGroundSampler
    {
        private readonly HeightMap heightMap = heightMap ?? throw new ArgumentNullException(nameof(heightMap));
        private readonly float cellSize = cellSize;
        private readonly float maximumHeight = maximumHeight;
        private readonly Curve heightCurve = heightCurve;

        /// <inheritdoc/>
        public bool TryGetSurfaceHeight(in Vector3 p, out float y)
        {
            return TryGetSurfaceHeight(p.X, p.Z, out y);
        }
        /// <inheritdoc/>
        public bool TryGetSurfaceHeight(in Vector2 xz, out float y)
        {
            return TryGetSurfaceHeight(xz.X, xz.Y, out y);
        }
        /// <inheritdoc/>
        public bool TryGetSurfaceHeight(float x, float z, out float y)
        {
            y = 0f;

            if (heightMap.Width <= 1 || heightMap.Depth <= 1 || cellSize <= 0f || heightCurve == null)
            {
                return false;
            }

            //Map coordinates follow the geometry builder: depth drives the X axis and width drives the Z axis
            float fd = (x + cellSize * (heightMap.Depth - 1) * 0.5f) / cellSize;
            float fw = (z + cellSize * (heightMap.Width - 1) * 0.5f) / cellSize;

            if (fd < 0f || fw < 0f || fd > heightMap.Depth - 1f || fw > heightMap.Width - 1f)
            {
                return false;
            }

            int d0 = Math.Clamp((int)MathF.Floor(fd), 0, (int)heightMap.Depth - 2);
            int w0 = Math.Clamp((int)MathF.Floor(fw), 0, (int)heightMap.Width - 2);

            float td = fd - d0;
            float tw = fw - w0;

            float h00 = heightMap.GetCellHeight(d0, w0, heightCurve);
            float h10 = heightMap.GetCellHeight(d0 + 1, w0, heightCurve);
            float h01 = heightMap.GetCellHeight(d0, w0 + 1, heightCurve);
            float h11 = heightMap.GetCellHeight(d0 + 1, w0 + 1, heightCurve);

            float lerpDepth = h00 + (h10 - h00) * td;
            float lerpWidth = h01 + (h11 - h01) * td;

            y = (lerpDepth + (lerpWidth - lerpDepth) * tw) * maximumHeight;

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetSurfaceNormal(in Vector3 p, out Vector3 normal)
        {
            return TryGetSurfaceNormal(p.X, p.Z, out normal);
        }
        /// <inheritdoc/>
        public bool TryGetSurfaceNormal(in Vector2 xz, out Vector3 normal)
        {
            return TryGetSurfaceNormal(xz.X, xz.Y, out normal);
        }
        /// <inheritdoc/>
        public bool TryGetSurfaceNormal(float x, float z, out Vector3 normal)
        {
            normal = Vector3.UnitY;

            //Central differences over a half-cell window
            float e = cellSize * 0.5f;

            if (!TryGetSurfaceHeight(x - e, z, out float hx0) ||
                !TryGetSurfaceHeight(x + e, z, out float hx1) ||
                !TryGetSurfaceHeight(x, z - e, out float hz0) ||
                !TryGetSurfaceHeight(x, z + e, out float hz1))
            {
                return false;
            }

            var tangentDepth = new Vector3(2f * e, hx1 - hx0, 0f);
            var tangentWidth = new Vector3(0f, hz1 - hz0, 2f * e);

            normal = Vector3.Normalize(Vector3.Cross(tangentWidth, tangentDepth));

            return true;
        }
    }
}