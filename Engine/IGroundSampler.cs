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
        /// Tries to get the surface height at the specified coordinates
        /// </summary>
        /// <param name="p">Position</param>
        /// <param name="y">Surface height</param>
        /// <returns>True when the surface height is available</returns>
        bool TryGetSurfaceHeight(in Vector3 p, out float y);
        /// <summary>
        /// Tries to get the surface height at the specified ground coordinates
        /// </summary>
        /// <param name="xz">Ground coordinates</param>
        /// <param name="y">Surface height</param>
        /// <returns>True when the surface height is available</returns>
        bool TryGetSurfaceHeight(in Vector2 xz, out float y);
        /// <summary>
        /// Tries to get the surface height at the specified ground coordinates
        /// </summary>
        /// <param name="x">X coordinate</param>
        /// <param name="z">Z coordinate</param>
        /// <param name="y">Surface height</param>
        /// <returns>True when the surface height is available</returns>
        bool TryGetSurfaceHeight(float x, float z, out float y);

        /// <summary>
        /// Tries to get the surface normal at the specified position
        /// </summary>
        /// <param name="p">Position</param>
        /// <param name="normal">Surface normal</param>
        /// <returns>True when the surface normal is available</returns>
        bool TryGetSurfaceNormal(in Vector3 p, out Vector3 normal);
        /// <summary>
        /// Tries to get the surface normal at the specified ground coordinates
        /// </summary>
        /// <param name="xz">Ground coordinates</param>
        /// <param name="normal">Surface normal</param>
        /// <returns>True when the surface normal is available</returns>
        bool TryGetSurfaceNormal(in Vector2 xz, out Vector3 normal);
        /// <summary>
        /// Tries to get the surface normal at the specified ground coordinates
        /// </summary>
        /// <param name="x">X coordinate</param>
        /// <param name="z">Z coordinate</param>
        /// <param name="normal">Surface normal</param>
        /// <returns>True when the surface normal is available</returns>
        bool TryGetSurfaceNormal(float x, float z, out Vector3 normal);
    }
}