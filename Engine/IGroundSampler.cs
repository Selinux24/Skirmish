using Engine.Mathematics;

namespace Engine
{
    /// <summary>
    /// Ground surface sampling interface
    /// </summary>
    /// <remarks>
    /// Ground components that can answer surface queries analytically, without ray tests.
    /// Implementations must sample the same shaped surface the renderer builds, so queries land exactly on the rendered geometry
    /// </remarks>
    public interface IGroundSampler
    {
        /// <summary>
        /// Tries to get the surface height at the specified ground coordinates
        /// </summary>
        /// <param name="xz">Ground coordinates</param>
        /// <param name="y">Surface height</param>
        /// <returns>True when the surface height is available</returns>
        bool TryGetSurfaceHeight(Vector2 xz, out float y);
        /// <summary>
        /// Tries to get the surface normal at the specified ground coordinates
        /// </summary>
        /// <param name="xz">Ground coordinates</param>
        /// <param name="normal">Surface normal</param>
        /// <returns>True when the surface normal is available</returns>
        bool TryGetSurfaceNormal(Vector2 xz, out Vector3 normal);
    }
}