using Engine.Mathematics;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Engine.UI
{
    /// <summary>
    /// Font map caché helper
    /// </summary>
    static class FontMapCache<T> where T : unmanaged, IVertexData
    {
        /// <summary>
        /// Font cache
        /// </summary>
        private static readonly ConcurrentBag<FontMap<T>> gCache = [];

        /// <summary>
        /// Adds a new map to the caché
        /// </summary>
        /// <param name="fMap"></param>
        public static void Add(FontMap<T> fMap)
        {
            gCache.Add(fMap);
        }
        /// <summary>
        /// Gets a font map by name
        /// </summary>
        /// <param name="fontName">Font name (case sensitive)</param>
        /// <param name="requiredKeys">Characters the caller needs; null accepts any map</param>
        /// <returns>Returns the font map</returns>
        public static FontMap<T> Get(string fontName, IEnumerable<char> requiredKeys = null)
        {
            return gCache
                .FirstOrDefault(f => f != null && string.Equals(f.FontName, fontName) && Covers(f, requiredKeys));
        }
        /// <summary>
        /// Gets a font map by family, size and style
        /// </summary>
        /// <param name="fontFamily">Font family</param>
        /// <param name="size">Size</param>
        /// <param name="style">Style</param>
        /// <param name="requiredKeys">Characters the caller needs; null accepts any map</param>
        /// <returns>Returns the font map</returns>
        public static FontMap<T> Get(string fontFamily, float size, FontMapStyles style, IEnumerable<char> requiredKeys = null)
        {
            return gCache
                .FirstOrDefault(f => f != null && string.Equals(f.FontName, fontFamily) && MathUtils.NearEqual(f.FontSize, size) && f.FontStyle == style && Covers(f, requiredKeys));
        }
        /// <summary>
        /// Gets whether a map covers all the required keycodes
        /// </summary>
        /// <param name="fMap">Cached map candidate</param>
        /// <param name="requiredKeys">Characters the caller needs</param>
        private static bool Covers(FontMap<T> fMap, IEnumerable<char> requiredKeys)
        {
            return requiredKeys == null || fMap.ContainsKeys(requiredKeys);
        }

        /// <summary>
        /// Clears and dispose font cache
        /// </summary>
        public static void Clear()
        {
            while (!gCache.IsEmpty)
            {
                if (gCache.TryTake(out FontMap<T> fmap))
                {
                    fmap.Dispose();
                }
            }
        }
    }
}
