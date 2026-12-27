using Engine.BuiltIn.Drawers.PostProcess;
using Engine.Common;
using System;

namespace Engine
{
    /// <summary>
    /// Scene renderer interface
    /// </summary>
    public interface ISceneRenderer : IScreenFitted, IDisposable
    {
        /// <summary>
        /// Gets whether the post processing drawing is enabled.
        /// </summary>
        bool PostProcessingEnabled { get; }
        /// <summary>
        /// Post-processing objects effects
        /// </summary>
        BuiltInPostProcessState PostProcessingObjectsEffects { get; set; }
        /// <summary>
        /// Post-processing UI effects
        /// </summary>
        BuiltInPostProcessState PostProcessingUIEffects { get; set; }
        /// <summary>
        /// Post-processing final effects
        /// </summary>
        BuiltInPostProcessState PostProcessingFinalEffects { get; set; }

        /// <summary>
        /// Prepares the internal command list for deferred multithreaded rendering
        /// </summary>
        /// <remarks>
        /// Enumerate each pass for each single deferred device context, used in the scene
        /// </remarks>
        void PrepareScene();

        /// <summary>
        /// Updates scene components
        /// </summary>
        /// <param name="gameTime">Game time</param>
        void Update(IGameTime gameTime);
        /// <summary>
        /// Draws scene components
        /// </summary>
        /// <param name="gameTime">Game time</param>
        void Draw(IGameTime gameTime);

        /// <summary>
        /// Clears the post-processing effect
        /// </summary>
        void ClearPostProcessingEffects();

        /// <summary>
        /// Updates the scene renderer globals
        /// </summary>
        void UpdateGlobals();

        /// <summary>
        /// Gets renderer resources
        /// </summary>
        /// <param name="result">Resource type</param>
        /// <returns>Returns renderer specified resource, if renderer produces that resource.</returns>
        EngineShaderResourceView GetResource(SceneRendererResults result);

        /// <summary>
        /// Requests rendering the specified components into a renderer result target using the given camera (planar reflection).
        /// The request is queued and processed before the scene objects are drawn.
        /// </summary>
        /// <param name="components">Components to render</param>
        /// <param name="target">Renderer result target to render into</param>
        /// <param name="camera">Camera used to render (typically a mirrored camera)</param>
        void RenderToTarget(IDrawable[] components, SceneRendererResults target, Camera camera);
    }
}
