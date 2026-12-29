using System.Collections.Generic;

namespace Engine.Common
{
    /// <summary>
    /// Caches the component grouping by layer used by the scene renderers each frame
    /// </summary>
    /// <remarks>
    /// The cache belongs to a single component stream (each renderer calls it every frame with the
    /// same subset of components, e.g. the objects pass or the UI pass). The cached groups are
    /// reused while the stream keeps the same components and none of them requests a reordering,
    /// keeping it allocation-free
    /// </remarks>
    internal sealed class LayerGroupCache
    {
        private IDrawable[][] groups = null;
        private IDrawable[] cachedComponents = null;

        /// <summary>
        /// Gets the components grouped by layer, ordered by layer ascending, caching the
        /// result until the stream changes or a component requests a reordering
        /// </summary>
        /// <param name="components">Component list</param>
        /// <returns>Returns one component array per layer, in draw order</returns>
        public IDrawable[][] Get(IEnumerable<IDrawable> components)
        {
            if (groups != null && !NeedsRebuild(components))
            {
                return groups;
            }

            return Rebuild(components);
        }
        /// <summary>
        /// Checks whether the stream changed by reference or a component requests a reordering
        /// </summary>
        /// <param name="components">Component list</param>
        /// <returns>Returns true when the cached groups must be rebuilt</returns>
        private bool NeedsRebuild(IEnumerable<IDrawable> components)
        {
            int count = 0;
            foreach (var component in components)
            {
                if (count == cachedComponents.Length || !ReferenceEquals(cachedComponents[count], component))
                {
                    return true;
                }

                if (component != null && component.ReorderRequested)
                {
                    return true;
                }

                count++;
            }

            return count != cachedComponents.Length;
        }
        /// <summary>
        /// Rebuilds the layer groups from the components and clears the reordering requests
        /// </summary>
        /// <param name="components">Component list</param>
        /// <returns>Returns one component array per layer, in draw order</returns>
        private IDrawable[][] Rebuild(IEnumerable<IDrawable> components)
        {
            cachedComponents = components as IDrawable[] ?? [.. components];

            foreach (var component in cachedComponents)
            {
                component?.ReorderRequested = false;
            }

            groups = [.. BaseSceneRenderer.GroupComponentsByLayer(cachedComponents)];

            return groups;
        }
    }
}