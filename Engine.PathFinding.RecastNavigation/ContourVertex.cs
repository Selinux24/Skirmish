using Engine.Mathematics;
using System;

namespace Engine.PathFinding.RecastNavigation
{
    /// <summary>
    /// Contour vertex
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    public struct ContourVertex(int x, int y, int z, int flag) : IEquatable<ContourVertex>
    {
        /// <summary>
        /// Converts the specified collection
        /// </summary>
        public static Vector3I[] ToInt3List(ContourVertex[] v)
        {
            if (v == null || v.Length == 0) return [];

            int i = 0;
            Vector3I[] res = new Vector3I[v.Length];
            Array.ForEach(v, (v) => res[i++] = new(v.X, v.Y, v.Z));
            return res;
        }

        /// <summary>
        /// X
        /// </summary>
        public int X { get; set; } = x;
        /// <summary>
        /// Y
        /// </summary>
        public int Y { get; set; } = y;
        /// <summary>
        /// Z
        /// </summary>
        public int Z { get; set; } = z;
        /// <summary>
        /// Contour flag
        /// </summary>
        public int Flag { get; set; } = flag;
        /// <summary>
        /// Gets the x, y and z coordinates
        /// </summary>
        public readonly Vector3I Coords => new(X, Y, Z);
        /// <summary>
        /// Gets the vertex position
        /// </summary>
        public readonly Vector3I Position => new(X, Y, Z);

        /// <inheritdoc/>
        public override readonly string ToString()
        {
            return $"X: {X}; Y: {Y}; Z: {Z}; Flag: {Flag};";
        }

        /// <inheritdoc/>
        public override readonly int GetHashCode()
        {
            return HashCode.Combine(X, Y, Z, Flag);
        }

        /// <inheritdoc/>
        public readonly bool Equals(in ContourVertex other)
        {
            return
                other.X == X &&
                other.Y == Y &&
                other.Z == Z &&
                other.Flag == Flag;
        }
        /// <inheritdoc/>
        public readonly bool Equals(ContourVertex other)
        {
            return Equals(in other);
        }
        /// <inheritdoc/>
        public override readonly bool Equals(object obj)
        {
            if (obj is not ContourVertex strongType)
            {
                return false;
            }

            return Equals(in strongType);
        }

        /// <inheritdoc/>
        public static bool operator ==(ContourVertex left, ContourVertex right)
        {
            return left.Equals(in right);
        }
        /// <inheritdoc/>
        public static bool operator !=(ContourVertex left, ContourVertex right)
        {
            return !left.Equals(in right);
        }
    }
}
