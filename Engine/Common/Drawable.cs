using Engine.Mathematics;
using System;
using System.Threading.Tasks;

namespace Engine.Common
{
    /// <summary>
    /// Drawable object
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="scene">Scene</param>
    /// <param name="id">Id</param>
    /// <param name="name">Name</param>
    public abstract class Drawable<T>(Scene scene, string id, string name) : BaseSceneObject<T>(scene, id, name), IUpdatable, IDrawable, ICullable, IBufferWriteError, IDisposable where T : SceneObjectDescription
    {
        /// <summary>
        /// Backing field for the visible state
        /// </summary>
        private bool visible;

        /// <summary>
        /// Buffer manager
        /// </summary>
        protected BufferManager BufferManager { get { return Game.BufferManager; } }

        /// <inheritdoc/>
        public bool IsWriteError
        {
            get
            {
                return WriteError != null;
            }
        }
        /// <inheritdoc/>
        public virtual string WriteError { get; protected set; }

        /// <summary>
        /// Marks the component as dirty because a buffer write could not be produced
        /// </summary>
        /// <param name="details">Descriptive text of the write problem</param>
        /// <remarks>
        /// Repeated identical errors are logged only once: the state is kept until a
        /// successful write clears it or a new (different) problem replaces it
        /// </remarks>
        protected void MarkWriteError(string details)
        {
            if (string.Equals(WriteError, details))
            {
                return;
            }

            WriteError = details;

            Game.Logger.WriteWarning(this, $"Buffer write error: {details}");
        }
        /// <summary>
        /// Clears the write error state after a successful buffer write
        /// </summary>
        protected void ClearWriteError()
        {
            if (WriteError != null)
            {
                WriteError = null;
            }
        }

        /// <inheritdoc/>
        public virtual bool Visible
        {
            get => visible;
            set
            {
                //Setting the same value has no effect on the draw order
                if (visible == value)
                {
                    return;
                }

                visible = value;
                ReorderRequested = true;
            }
        }
        /// <inheritdoc/>
        public bool ReorderRequested { get; set; }
        /// <inheritdoc/>
        public override int Layer
        {
            get => base.Layer;
            set
            {
                //Setting the same value has no effect on the draw order
                if (base.Layer == value)
                {
                    return;
                }

                base.Layer = value;
                ReorderRequested = true;
            }
        }
        /// <inheritdoc/>
        public virtual ShadowCastingAlgorihtms CastShadow { get; protected set; }
        /// <inheritdoc/>
        public virtual bool DeferredEnabled { get; protected set; }
        /// <inheritdoc/>
        public virtual bool DepthEnabled { get; protected set; }
        /// <inheritdoc/>
        public virtual BlendModes BlendMode { get; protected set; }
        /// <inheritdoc/>
        public virtual uint InstanceCount { get; protected set; }
        /// <inheritdoc/>
        public virtual bool PostResolve { get; protected set; }

        /// <summary>
        /// Destructor
        /// </summary>
        ~Drawable()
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
            Active = Visible = false;
        }

        /// <inheritdoc/>
        public override async Task ReadAssets(T description)
        {
            await base.ReadAssets(description);

            Visible = description.StartsVisible;
            CastShadow = description.CastShadow;
            DeferredEnabled = description.DeferredEnabled;
            DepthEnabled = description.DepthEnabled;
            BlendMode = description.BlendMode;
            PostResolve = description.PostResolve;
            InstanceCount = 1;
        }

        /// <inheritdoc/>
        public virtual void EarlyUpdate(UpdateContext context)
        {

        }
        /// <inheritdoc/>
        public virtual void Update(UpdateContext context)
        {

        }
        /// <inheritdoc/>
        public virtual void LateUpdate(UpdateContext context)
        {

        }

        /// <inheritdoc/>
        public virtual bool DrawShadows(DrawContextShadows context)
        {
            return false;
        }
        /// <inheritdoc/>
        public virtual bool Draw(DrawContext context)
        {
            return false;
        }

        /// <inheritdoc/>
        public virtual bool Cull(int cullIndex, ICullingVolume volume, out float distance)
        {
            distance = float.MaxValue;

            return false;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return $"{Id}";
        }
    }
}
