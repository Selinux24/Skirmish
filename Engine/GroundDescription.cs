using Engine.Collections;
using Engine.Collections.Generic;
using Engine.Content;
using Engine.Mathematics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Engine
{
    /// <summary>
    /// Ground description
    /// </summary>
    public abstract class GroundDescription : SceneObjectDescription
    {
        /// <summary>
        /// Content
        /// </summary>
        public ContentDescription Content { get; set; }
        /// <summary>
        /// Content list
        /// </summary>
        public ContentDescription[] ContentList { get; set; }
        /// <summary>
        /// Quadtree
        /// </summary>
        public QuadTreeOptions? Quadtree { get; set; } = new(4);
        /// <summary>
        /// Use anisotropic filtering
        /// </summary>
        public bool UseAnisotropic { get; set; } = true;

        /// <summary>
        /// Constructor
        /// </summary>
        protected GroundDescription()
            : base()
        {
            BlendMode = BlendModes.Opaque;
            CastShadow = ShadowCastingAlgorihtms.All;
        }

        /// <summary>
        /// Reads the content data from description
        /// </summary>
        public virtual async Task<ContentData[]> ReadContentData(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return await Task.FromResult<ContentData[]>([]);

            // Read model content
            if (Content != null)
            {
                return await Content.ReadContentData(cancellationToken);
            }
            else if (ContentList != null && ContentList.Length > 0)
            {
                var tasks = ContentList.Select(c => c.ReadContentData(cancellationToken));

                var res = await Task.WhenAll(tasks);

                return [.. res.SelectMany(r => r)];
            }
            else
            {
                throw new EngineException("No geometry found in description.");
            }
        }
        /// <summary>
        /// Reads the content library from description
        /// </summary>
        public virtual async Task<ContentLibrary> ReadContentLibrary(CancellationToken cancellationToken)
        {
            return new(await ReadContentData(cancellationToken));
        }
        /// <summary>
        /// Reads a quadtree from description
        /// </summary>
        /// <typeparam name="T">Quadtree item type</typeparam>
        /// <param name="items">Quadtree items</param>
        public virtual PickingQuadTree<T> ReadQuadTree<T>(T[] items) where T : IVertexList, IRayIntersectable
        {
            if (Quadtree != null)
            {
                return new(items, Quadtree.Value);
            }

            return null;
        }
    }
}
