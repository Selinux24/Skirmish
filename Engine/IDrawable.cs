using Engine.Common;

namespace Engine
{
    /// <summary>
    /// Drawable interface
    /// </summary>
    public interface IDrawable : ISceneObject
    {
        /// <summary>
        /// Visible
        /// </summary>
        bool Visible { get; set; }
        /// <summary>
        /// Gets or sets whether the engine must reorder the layer groups; the drawable sets it
        /// when the properties affecting the draw order change and the engine clears it after rebuilding
        /// </summary>
        bool ReorderRequested { get; set; }
        /// <summary>
        /// Gets or sets whether the object cast shadows or not
        /// </summary>
        ShadowCastingAlgorihtms CastShadow { get; }
        /// <summary>
        /// Gets or sets whether the object is enabled to draw with the deferred renderer
        /// </summary>
        bool DeferredEnabled { get; }
        /// <summary>
        /// Uses depth info
        /// </summary>
        bool DepthEnabled { get; }
        /// <summary>
        /// Blend mode
        /// </summary>
        BlendModes BlendMode { get; }
        /// <summary>
        /// Maximum instance count
        /// </summary>
        uint InstanceCount { get; }
        /// <summary>
        /// Gets whether the drawable must be drawn after the scene objects resolve blit, so it can sample
        /// the resolved opaque scene as a texture (e.g. water refraction). Default is false
        /// </summary>
        bool PostResolve => false;

        /// <summary>
        /// Draw shadows
        /// </summary>
        /// <param name="context">Context</param>
        /// <returns>Returns true if the draw calls the device</returns>
        bool DrawShadows(DrawContextShadows context);
        /// <summary>
        /// Draw
        /// </summary>
        /// <param name="context">Context</param>
        /// <returns>Returns true if the draw calls the device</returns>
        bool Draw(DrawContext context);
    }
}
