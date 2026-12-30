using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Engine
{
    /// <summary>
    /// Scene component collection
    /// </summary>
    public class SceneComponentCollection : IDisposable
    {
        /// <summary>
        /// Components sorting
        /// </summary>
        /// <param name="p1">First component</param>
        /// <param name="p2">Second component</param>
        /// <remarks>
        /// This sorting logic is used by the scene renderers:
        /// - First drawing layer
        /// - Then by type (drawables first)
        /// - Then blend mode (opaques first)
        /// - Then z.buffer writers (writers first)
        /// </remarks>
        private static int SortComponents(ISceneObject p1, ISceneObject p2)
        {
            //First by layer (numeric asc)
            int i = p1.ProcessingLayer.CompareTo(p2.ProcessingLayer);
            if (i != 0) return -i;

            var drawable1 = p1 as IDrawable;
            var drawable2 = p2 as IDrawable;

            //Then by type (drawables first)
            bool p1D = drawable1 != null;
            bool p2D = drawable2 != null;
            i = p1D.CompareTo(p2D);
            if (i != 0) return i;

            //For drawables
            if (p1D && p2D)
            {
                //Then by blend mode (opaques first)
                bool blendMode1 = drawable1.BlendMode.HasFlag(BlendModes.Opaque);
                bool blendMode2 = drawable2.BlendMode.HasFlag(BlendModes.Opaque);
                i = blendMode1.CompareTo(blendMode2);
                if (i != 0) return i;

                //Then by z-buffer writers (writers first)
                i = drawable1.DepthEnabled.CompareTo(drawable2.DepthEnabled);
                if (i != 0) return i;
            }

            //The by name
            return p2.Id.CompareTo(p1.Id);
        }

        /// <summary>
        /// Scene component list
        /// </summary>
        private readonly ConcurrentBag<ISceneObject> internalComponents = [];

        /// <summary>
        /// Synchronization root for mutations
        /// </summary>
        /// <remarks>
        /// Components can be added or removed concurrently from several background
        /// initialization tasks. The sort-and-rebuild strategy (snapshot, clear, re-add)
        /// is not atomic on its own: interleaved calls can drop components that were
        /// added by another thread, or insert duplicated ones
        /// </remarks>
        private readonly Lock syncRoot = new();

        /// <summary>
        /// Gets whether the collection has been disposed
        /// </summary>
        /// <remarks>
        /// A disposed collection keeps answering empty queries and ignores mutations, so that work still in flight when the owning scene is disposed finds nothing instead of throwing
        /// </remarks>
        public bool Disposed { get; private set; } = false;
        /// <summary>
        /// Gets the component count
        /// </summary>
        public int Count { get => internalComponents.Count; }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="game">Game class</param>
        public SceneComponentCollection()
        {

        }
        /// <summary>
        /// Destructor
        /// </summary>
        ~SceneComponentCollection()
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
        /// Dispose resources
        /// </summary>
        /// <param name="disposing">Free managed resources</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            Disposed = true;

            internalComponents
                .OfType<IDisposable>()
                .ToList()
                .ForEach(x => x.Dispose());

            internalComponents.Clear();
        }

        /// <summary>
        /// Adds component to collection
        /// </summary>
        /// <typeparam name="T">Component type</typeparam>
        /// <param name="component">Component</param>
        /// <param name="usage">Usage</param>
        /// <param name="layer">Processing layer</param>
        /// <param name="callback">Callback</param>
        /// <returns>Returns the added component</returns>
        public void AddComponent(ISceneObject component, SceneObjectUsages usage, int layer, Action<ISceneObject[]> callback = null)
        {
            if (component == null || Disposed)
            {
                return;
            }

            try
            {
                lock (syncRoot)
                {
                    if (internalComponents.Contains(component))
                    {
                        return;
                    }

                    if (internalComponents.Any(c => component.Id == c.Id))
                    {
                        throw new EngineException($"{nameof(SceneComponentCollection)} => The specified component id [{component.Id}] already exists.");
                    }

                    component.Usage = usage;
                    component.ProcessingLayer = layer;

                    var tmp = internalComponents.ToList();
                    tmp.Add(component);
                    tmp.Sort(SortComponents);

                    internalComponents.Clear();
                    tmp.ForEach(internalComponents.Add);
                }
            }
            finally
            {
                callback?.Invoke([component]);
            }
        }
        /// <summary>
        /// Removes and disposes the specified component
        /// </summary>
        /// <param name="component">Component</param>
        public void RemoveComponent(ISceneObject component, Action<ISceneObject[]> callback = null)
        {
            if (component == null || Disposed)
            {
                return;
            }

            if (!internalComponents.Contains(component))
            {
                return;
            }

            try
            {
                lock (syncRoot)
                {
                    if (!internalComponents.Contains(component))
                    {
                        return;
                    }

                    var tmp = internalComponents.Where(x => x != component).ToList();
                    internalComponents.Clear();
                    tmp.ForEach(internalComponents.Add);
                }
            }
            finally
            {
                callback?.Invoke([component]);
            }

            if (component is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
        /// <summary>
        /// Removes and disposes the specified component list
        /// </summary>
        /// <param name="components">List of components</param>
        public void RemoveComponents(ISceneObject[] components, Action<ISceneObject[]> callback = null)
        {
            ArgumentNullException.ThrowIfNull(components);

            if (components.Length == 0 || Disposed)
            {
                return;
            }

            try
            {
                lock (syncRoot)
                {
                    var tmp = internalComponents.Where(x => !components.Contains(x)).ToList();
                    internalComponents.Clear();
                    tmp.Sort(SortComponents);
                    tmp.ForEach(internalComponents.Add);
                }
            }
            finally
            {
                callback?.Invoke(components);
            }

            foreach (var disposable in components.OfType<IDisposable>())
            {
                disposable.Dispose();
            }
        }

        /// <summary>
        /// Gets the component collection
        /// </summary>
        /// <returns>Returns the component collection</returns>
        public ISceneObject[] Get()
        {
            return [.. internalComponents];
        }
        /// <summary>
        /// Gets the component collection which validates the predicate
        /// </summary>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the component collection which validates the predicate</returns>
        public ISceneObject[] Get(Func<ISceneObject, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            return [.. internalComponents.Where(predicate)];
        }
        /// <summary>
        /// Gets the component collection which validates the predicate
        /// </summary>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the component collection which validates the predicate</returns>
        public ISceneObject[] Get(Func<ISceneObject, int, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            return [.. internalComponents.Where(predicate)];
        }
        /// <summary>
        /// Gets the component collection which has the specified usage flag
        /// </summary>
        /// <param name="usage">Usage</param>
        /// <returns>Returns the component collection which has the specified usage flag</returns>
        public ISceneObject[] Get(SceneObjectUsages usage)
        {
            if (usage == SceneObjectUsages.None)
            {
                return Get();
            }

            return [.. internalComponents.Where(c => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage))];
        }
        /// <summary>
        /// Gets the component collection which has the specified usage flag and  validates the predicate
        /// </summary>
        /// <param name="usage">Usage</param>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the component collection which has the specified usage flag and  validates the predicate</returns>
        public ISceneObject[] Get(SceneObjectUsages usage, Func<ISceneObject, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            if (usage == SceneObjectUsages.None)
            {
                return Get(predicate);
            }

            return [.. internalComponents.Where(c => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage) && (predicate?.Invoke(c) ?? true))];
        }
        /// <summary>
        /// Gets the component collection which has the specified usage flag and  validates the predicate
        /// </summary>
        /// <param name="usage">Usage</param>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the component collection which has the specified usage flag and  validates the predicate</returns>
        public ISceneObject[] Get(SceneObjectUsages usage, Func<ISceneObject, int, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            if (usage == SceneObjectUsages.None)
            {
                return Get(predicate);
            }

            return [.. internalComponents.Where((c, i) => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage) && (predicate?.Invoke(c, i) ?? true))];
        }

        /// <summary>
        /// Gets the component collection
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <returns>Returns the component collection</returns>
        public T[] Get<T>()
        {
            return [.. internalComponents.OfType<T>()];
        }
        /// <summary>
        /// Gets the component collection which validates the predicate
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the component collection which validates the predicate</returns>
        public T[] Get<T>(Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            return [.. internalComponents.OfType<T>().Where(predicate)];
        }
        /// <summary>
        /// Gets the component collection which has the specified usage flag
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="usage">Usage</param>
        /// <returns>Returns the component collection which has the specified usage flag</returns>
        public T[] Get<T>(SceneObjectUsages usage)
        {
            if (usage == SceneObjectUsages.None)
            {
                return Get<T>();
            }

            return [.. internalComponents.Where(c => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage)).OfType<T>()];
        }
        /// <summary>
        /// Gets the component collection which has the specified usage flag and  validates the predicate
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="usage">Usage</param>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the component collection which has the specified usage flag and  validates the predicate</returns>
        public T[] Get<T>(SceneObjectUsages usage, Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            if (usage == SceneObjectUsages.None)
            {
                return Get(predicate);
            }

            return [.. internalComponents.Where(c => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage)).OfType<T>().Where(predicate)];
        }

        /// <summary>
        /// Gets the first component in the collection
        /// </summary>
        /// <returns>Returns the first component in the collection</returns>
        public ISceneObject First()
        {
            return internalComponents
                .FirstOrDefault();
        }
        /// <summary>
        /// Gets the first component in the collection which validates de predicate
        /// </summary>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the first component in the collection which validates de predicate</returns>
        public ISceneObject First(Func<ISceneObject, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            return internalComponents
                .FirstOrDefault(predicate);
        }
        /// <summary>
        /// Gets the first component in the collection which has the specified usage flag
        /// </summary>
        /// <param name="usage">Usage</param>
        /// <returns>Returns the first component in the collection which has the specified usage flag</returns>
        public ISceneObject First(SceneObjectUsages usage)
        {
            if (usage == SceneObjectUsages.None)
            {
                return First();
            }

            return internalComponents
                .FirstOrDefault(c => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage));
        }
        /// <summary>
        /// Gets the first component in the collection which has the specified usage flag, and validates de predicate
        /// </summary>
        /// <param name="usage">Usage</param>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the first component in the collection which has the specified usage flag, and validates de predicate</returns>
        public ISceneObject First(SceneObjectUsages usage, Func<ISceneObject, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            if (usage == SceneObjectUsages.None)
            {
                return First(predicate);
            }

            return internalComponents
                .FirstOrDefault(c => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage) && (predicate?.Invoke(c) ?? true));
        }

        /// <summary>
        /// Gets the first component of the specified type in the collection
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <returns>Returns the first component of the specified type in the collection</returns>
        public T First<T>()
        {
            return internalComponents
                .OfType<T>()
                .FirstOrDefault();
        }
        /// <summary>
        /// Gets the first component of the specified type in the collection which validates de predicate
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the first component of the specified type in the collection which validates de predicate</returns>
        public T First<T>(Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            return internalComponents
                .OfType<T>()
                .FirstOrDefault(predicate);
        }
        /// <summary>
        /// Gets the first component of the specified type in the collection which has the specified usage flag
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="usage">Usage</param>
        /// <returns>Returns the first component of the specified type in the collection which has the specified usage flag</returns>
        public T First<T>(SceneObjectUsages usage)
        {
            if (usage == SceneObjectUsages.None)
            {
                return First<T>();
            }

            return internalComponents
                .Where(c => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage))
                .OfType<T>()
                .FirstOrDefault();
        }
        /// <summary>
        /// Gets the first component of the specified type in the collection which has the specified usage flag, and validates de predicate
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="usage">Usage</param>
        /// <param name="predicate">Predicate</param>
        /// <returns>Returns the first component of the specified type in the collection which has the specified usage flag, and validates de predicate</returns>
        public T First<T>(SceneObjectUsages usage, Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            if (usage == SceneObjectUsages.None)
            {
                return First(predicate);
            }

            return internalComponents
                .Where(c => c.Usage != SceneObjectUsages.None && usage.HasFlag(c.Usage))
                .OfType<T>()
                .FirstOrDefault(predicate);
        }

        /// <summary>
        /// Gets the component in the collection by id
        /// </summary>
        /// <param name="id">Id</param>
        /// <returns>Returns the component in the collection by id</returns>
        public ISceneObject ById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            return internalComponents
                .FirstOrDefault(c => c.Id == id);
        }
        /// <summary>
        /// Gets the component in the collection by name
        /// </summary>
        /// <param name="name">Name</param>
        /// <returns>Returns the component in the collection by name</returns>
        public ISceneObject ByName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            return internalComponents
                .FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
        }
        /// <summary>
        /// Gets the component list in the collection by owner
        /// </summary>
        /// <param name="owner">Owner</param>
        /// <returns>Returns the component list in the collection by owner</returns>
        public IEnumerable<ISceneObject> ByOwner(ISceneObject owner)
        {
            if (owner == null)
            {
                return [];
            }

            return internalComponents
                .Where(c => c.Owner == owner)
                .AsEnumerable();
        }
    }
}
