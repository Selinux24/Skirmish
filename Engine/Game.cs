using Engine.Common;
using Engine.Mathematics;
using Engine.UI;
using Logger;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Engine
{
    /// <summary>
    /// Game class
    /// </summary>
    public class Game : IDisposable
    {
        private const string LogLineString = "**************************************************************************";
        private const string NoIdString = "no-id";

        private static int loadResourceId = 0;
        private static int GetLoadResourceId()
        {
            return ++loadResourceId;
        }

        /// <summary>
        /// Images helper static instance
        /// </summary>
        private static IImages images;
        /// <summary>
        /// Images helper
        /// </summary>
        public static IImages Images
        {
            get
            {
                images ??= EngineServiceFactory.Instance<IImages>();

                return images;
            }
        }
        /// <summary>
        /// Fonts helper static instance
        /// </summary>
        private static IFonts fonts;
        /// <summary>
        /// Fonts helper
        /// </summary>
        public static IFonts Fonts
        {
            get
            {
                fonts ??= EngineServiceFactory.Instance<IFonts>();

                return fonts;
            }
        }

        /// <summary>
        /// Frame performance stopwatch
        /// </summary>
        private readonly Stopwatch frameSW = new();
        /// <summary>
        /// Provides a stopwatch instance for measuring elapsed time related to input operations.
        /// </summary>
        private readonly Stopwatch inputSW = new();
        /// <summary>
        /// Provides a stopwatch instance for measuring elapsed time related to update operations.
        /// </summary>
        private readonly Stopwatch updateSW = new();
        /// <summary>
        /// Provides a stopwatch instance for measuring elapsed time related to draw operations.
        /// </summary>
        private readonly Stopwatch drawSW = new();
        /// <summary>
        /// Provides a stopwatch instance for measuring elapsed time related to present operations.
        /// </summary>
        private readonly Stopwatch presentSW = new();
        /// <summary>
        /// Resource request queue
        /// </summary>
        private readonly ConcurrentQueue<ILoadResourceGroup> resourceRequests = [];
        /// <summary>
        /// Status collected event arguments
        /// </summary>
        private readonly GameStatusCollectedEventArgs statusArgs = new();
        /// <summary>
        /// Scene list
        /// </summary>
        private readonly List<Scene> scenes = [];
        /// <summary>
        /// Next scene to load
        /// </summary>
        private Scene nextScene = null;
        /// <summary>
        /// Application exiting flag
        /// </summary>
        private bool exiting = false;
        /// <summary>
        /// Game paused
        /// </summary>
        private bool paused = false;
        /// <summary>
        /// Resource integration running flag
        /// </summary>
        private bool integratingResources = false;
        /// <summary>
        /// Buffer (re)creation requests deferred from the background integration thread
        /// </summary>
        /// <remarks>
        /// Buffer reallocation recreates GPU buffers, disposes the old ones and reassigns
        /// descriptor offsets, so it must never run concurrently with scene drawing.
        /// The background integration thread only enqueues here; the main thread processes
        /// the queue at the beginning of each frame
        /// </remarks>
        private readonly ConcurrentQueue<string> pendingBufferCreation = [];
        /// <summary>
        /// Resource groups pending to create their GPU resources on the main thread
        /// </summary>
        private readonly ConcurrentQueue<string> pendingResourceCreation = [];
        /// <summary>
        /// Write errors already raised in the current frame (deduplicates repeated errors)
        /// </summary>
        private readonly HashSet<string> raisedWriteErrors = [];
        /// <summary>
        /// Game lifetime cancellation source
        /// </summary>
        private readonly CancellationTokenSource cancellationTokenSource = new();

        /// <summary>
        /// Game cancellation token
        /// </summary>
        /// <remarks>
        /// Background work started by the game (resource integration) is tied to this token so that
        /// it is abandoned on game disposal instead of running over disposed engine resources
        /// </remarks>
        public CancellationToken CancellationToken => cancellationTokenSource.Token;

        /// <summary>
        /// Name
        /// </summary>
        public string Name { get; set; } = null;
        /// <summary>
        /// Buffer manager
        /// </summary>
        public BufferManager BufferManager { get; private set; }
        /// <summary>
        /// Resource manager
        /// </summary>
        public GameResourceManager ResourceManager { get; private set; }
        /// <summary>
        /// Game form
        /// </summary>
        public IEngineForm Form { get; private set; }
        /// <summary>
        /// Game time
        /// </summary>
        public IGameTime GameTime { get; private set; }
        /// <summary>
        /// Input helper
        /// </summary>
        public IInput Input { get; private set; }
        /// <summary>
        /// Graphics helper
        /// </summary>
        public Graphics Graphics { get; private set; }
        /// <summary>
        /// Runtime stats
        /// </summary>
        public string RuntimeText { get; private set; }
        /// <summary>
        /// Number of scenes
        /// </summary>
        public int SceneCount
        {
            get
            {
                return scenes.Count;
            }
        }
        /// <summary>
        /// Number of active scenes
        /// </summary>
        public int ActiveScenesCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < scenes.Count; i++)
                {
                    if (scenes[i].Active) count++;
                }
                return count;
            }
        }
        /// <summary>
        /// Gets or sets if the cursor is visible
        /// </summary>
        public bool VisibleMouse
        {
            get
            {
                if (Input != null)
                {
                    return Input.VisibleMouse;
                }
                else
                {
                    return true;
                }
            }
            set
            {
                Input?.VisibleMouse = value;
            }
        }
        /// <summary>
        /// Gets or sets if the cursor is locked to the screen center
        /// </summary>
        public bool LockMouse
        {
            get
            {
                if (Input != null)
                {
                    return Input.LockMouse;
                }
                else
                {
                    return false;
                }
            }
            set
            {
                Input?.LockMouse = value;
            }
        }
        /// <summary>
        /// Takes a shoot of the game status in the next frame
        /// </summary>
        public bool CollectGameStatus { get; set; }
        /// <summary>
        /// Game status
        /// </summary>
        public GameStatus GameStatus { get; set; } = new();
        /// <summary>
        /// Logger instance
        /// </summary>
        public static readonly Log Logger = new();

        /// <summary>
        /// Game status collected event
        /// </summary>
        public event GameStatusCollectedHandler GameStatusCollected;

        /// <summary>
        /// Buffer write error event.
        /// Raised when data could not be written into a GPU buffer: subscribers can retry the write on the next frame or exit the game
        /// </summary>
        public event BufferWriteErrorHandler BufferWriteError;

        /// <summary>
        /// Raises the buffer write error event and logs the error
        /// </summary>
        /// <param name="bufferId">Buffer descriptor Id, when available</param>
        /// <param name="bufferDescriptionIndex">Buffer description index in the buffer manager</param>
        /// <param name="reason">Reason of the write error</param>
        /// <param name="details">Extra details of the error</param>
        internal void RaiseBufferWriteError(string bufferId, int bufferDescriptionIndex, BufferWriteErrorReason reason, string details)
        {
            //Deduplicate repeated identical errors within the same frame to avoid flooding subscribers
            lock (raisedWriteErrors)
            {
                if (!raisedWriteErrors.Add($"{bufferId}|{bufferDescriptionIndex}|{reason}"))
                {
                    return;
                }
            }

            var errorArgs = new BufferWriteErrorEventArgs(bufferId, bufferDescriptionIndex, reason, details);

            Logger.WriteError(this, $"Buffer write error on buffer {bufferId ?? NoIdString} (description {bufferDescriptionIndex}): {reason}. {details}");

            BufferWriteError?.Invoke(this, errorArgs);
        }

        /// <summary>
        /// Processes deferred buffer (re)creation requests on the calling thread
        /// </summary>
        /// <remarks>
        /// The game loop calls this before updating and drawing the scene. Buffer reallocation
        /// recreates GPU buffers and disposes the old ones, so it must run between frames, never
        /// concurrently with drawing. It also processes any descriptor request queued outside of
        /// an integration cycle, so text and mesh buffers never stay stuck waiting for a new
        /// resource request that may never arrive
        /// </remarks>
        public void ProcessBufferCreation()
        {
            //Allow raising each distinct write error once per frame
            lock (raisedWriteErrors)
            {
                raisedWriteErrors.Clear();
            }

            //Process buffer creation requests deferred by the background integration thread
            while (pendingBufferCreation.TryDequeue(out var grId))
            {
                Logger.WriteInformation(this, $"BufferManager: Recreating deferred buffers for group {grId ?? NoIdString}");
                BufferManager.CreateBuffers(grId);
                Logger.WriteInformation(this, "BufferManager: Buffers recreated");
            }

            //Process GPU resource creation requests deferred by the background integration thread
            while (pendingResourceCreation.TryDequeue(out var resGrId))
            {
                Logger.WriteInformation(this, $"ResourceManager: Creating deferred resources for group {resGrId ?? NoIdString}");
                ResourceManager.CreateResources(resGrId);
                Logger.WriteInformation(this, "ResourceManager: Resources created");
            }

            //Process descriptor requests queued without an active integration cycle.
            //CreateBuffers is always called (it exits early when there is nothing to do) because
            //pending request counts are not visible while the buffer manager is not initialized,
            //and initializing the manager is part of the buffer creation itself
            BufferManager.CreateBuffers(nameof(ProcessBufferCreation));
        }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name, for the game form</param>
        /// <param name="vsyncEnabled">Vertical Sync</param>
        /// <param name="refreshRate">Refresh rate</param>
        /// <param name="multiSampling">Enable multi-sampling</param>
        public Game(string name, bool vsyncEnabled = true, uint refreshRate = 0, uint multiSampling = 0) :
            this(name, true, 0, 0, vsyncEnabled, refreshRate, multiSampling)
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name, for the game form</param>
        /// <param name="screenWidth">Window width</param>
        /// <param name="screenHeight">Window height</param>
        /// <param name="vsyncEnabled">Vertical Sync</param>
        /// <param name="refreshRate">Refresh rate</param>
        /// <param name="multiSampling">Enable multi-sampling</param>
        public Game(string name, int screenWidth, int screenHeight, bool vsyncEnabled = true, uint refreshRate = 0, uint multiSampling = 0) :
            this(name, false, screenWidth, screenHeight, vsyncEnabled, refreshRate, multiSampling)
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name, for the game form</param>
        /// <param name="screenWidth">Window width</param>
        /// <param name="screenHeight">Window height</param>
        /// <param name="vsyncEnabled">Vertical Sync</param>
        /// <param name="refreshRate">Refresh rate</param>
        /// <param name="multiSampling">Enable multi-sampling</param>
        public Game(string name, float screenWidth, float screenHeight, bool vsyncEnabled = true, uint refreshRate = 0, uint multiSampling = 0) :
            this(name, false, (int)screenWidth, (int)screenHeight, vsyncEnabled, refreshRate, multiSampling)
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name, for the game form</param>
        /// <param name="screenSize">Window size</param>
        /// <param name="vsyncEnabled">Vertical Sync</param>
        /// <param name="refreshRate">Refresh rate</param>
        /// <param name="multiSampling">Enable multi-sampling</param>
        public Game(string name, Vector2I screenSize, bool vsyncEnabled = true, uint refreshRate = 0, uint multiSampling = 0) :
            this(name, false, screenSize.X, screenSize.Y, vsyncEnabled, refreshRate, multiSampling)
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name, for the game form</param>
        /// <param name="screenSize">Window size</param>
        /// <param name="vsyncEnabled">Vertical Sync</param>
        /// <param name="refreshRate">Refresh rate</param>
        /// <param name="multiSampling">Enable multi-sampling</param>
        public Game(string name, Vector2 screenSize, bool vsyncEnabled = true, uint refreshRate = 0, uint multiSampling = 0) :
            this(name, false, (int)screenSize.X, (int)screenSize.Y, vsyncEnabled, refreshRate, multiSampling)
        {

        }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="name">Name, for the game form</param>
        /// <param name="fullScreen">Full screen window</param>
        /// <param name="screenWidth">Window width</param>
        /// <param name="screenHeight">Window height</param>
        /// <param name="vsyncEnabled">Vertical Sync</param>
        /// <param name="refreshRate">Refresh rate</param>
        /// <param name="multiSampling">Enable multi-sampling</param>
        private Game(string name, bool fullScreen, int screenWidth, int screenHeight, bool vsyncEnabled, uint refreshRate, uint multiSampling)
        {
            Name = name;

            GameTime = new GameTime();

            BufferManager = new BufferManager(this);

            ResourceManager = new GameResourceManager(this);

            #region Form

            bool isFullScreen = fullScreen;
            if (screenWidth == 0 || screenHeight == 0)
            {
                var coords = Graphics.GetDesktopMode();

                isFullScreen = true;
                screenWidth = coords.Width;
                screenHeight = coords.Height;
            }

            Form = EngineServiceFactory.Instance<IEngineForm>();

            Form.Initialize(name, screenWidth, screenHeight, isFullScreen);

            Form.ResizeBegin += (sender, e) =>
            {
                paused = true;
                GameTime.Pause();
            };
            Form.ResizeEnd += (sender, e) =>
            {
                paused = false;
                GameTime.Resume();
                if (Form.SizeUpdated)
                {
                    OnResize();
                }
            };
            Form.Activated += (sender, e) =>
            {
                paused = false;
                GameTime.Resume();
            };
            Form.Deactivate += (sender, e) =>
            {
                paused = true;
                GameTime.Pause();
            };
            Form.Resize += (sender, e) =>
            {
                if (Form.Resizing)
                {
                    return;
                }

                if (Form.IsMinimized)
                {
                    paused = true;
                    GameTime.Pause();
                    return;
                }

                paused = false;
                GameTime.Resume();

                if (!Form.FormModeUpdated)
                {
                    return;
                }

                OnResize();
            };

            #endregion

            Input = EngineServiceFactory.Instance<IInput>();
            Input.SetForm(Form);

            Graphics = new Graphics(Form, vsyncEnabled, refreshRate, multiSampling);

            BuiltIn.Drawers.BuiltInShaders.Initialize(this);
        }
        /// <summary>
        /// Destructor
        /// </summary>
        ~Game()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <summary>
        /// Dispose resources
        /// </summary>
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
            if (disposing)
            {
                //Remove scene reference
                nextScene = null;

                if (scenes != null)
                {
                    for (int i = 0; i < scenes.Count; i++)
                    {
                        scenes[i]?.Dispose();
                    }

                    scenes.Clear();
                }

                //Abandon pending background work before releasing engine resources
                cancellationTokenSource.Cancel();

                BuiltIn.Drawers.BuiltInShaders.DisposeResources();
                FontMapCache<BuiltIn.Format.VertexFont>.Clear();

                Input?.Dispose();
                Input = null;

                Form?.Dispose();
                Form = null;

                ResourceManager?.Dispose();
                ResourceManager = null;

                BufferManager?.Dispose();
                BufferManager = null;

                Graphics?.Dispose();
                Graphics = null;

                cancellationTokenSource.Dispose();
            }
        }

        /// <summary>
        /// Begins render loop
        /// </summary>
        public void Run()
        {
            Logger.WriteInformation(this, LogLineString);
            Logger.WriteInformation(this, "** Game started                                                         **");
            Logger.WriteInformation(this, LogLineString);

#if DEBUG
            Form.Render(() =>
            {
                try
                {
                    Frame();
                }
                catch (System.Runtime.InteropServices.SEHException ex)
                {
                    Logger.WriteError(this, ex);

                    if (Graphics.GetRemovedDeviceStatus(out string removedReason))
                    {
                        Logger.WriteError(this, $"{nameof(Frame)}: Device Removed: {removedReason}", ex);
                    }

                    string deviceErrors = Graphics.GetDebugInfo();
                    if (!string.IsNullOrWhiteSpace(deviceErrors))
                    {
                        Logger.WriteError(this, $"{nameof(Frame)}: {deviceErrors}", ex);
                    }
                }
                catch (Exception ex)
                {
                    Logger.WriteError(this, ex);

                    throw;
                }
            });
#else
            Form.Render(Frame);
#endif
        }

        /// <summary>
        /// On render form resize
        /// </summary>
        private void OnResize()
        {
            Graphics?.PrepareDevice(Form.RenderWidth, Form.RenderHeight, true);
        }

        /// <summary>
        /// Creates a new scene and sets it as the unique active scene
        /// </summary>
        /// <typeparam name="T">Type of scene</typeparam>
        /// <param name="sceneMode">Scene mode</param>
        /// <remarks>Current scenes will be removed from internal scene collection</remarks>
        public void SetScene<T>(SceneModes sceneMode = SceneModes.ForwardLigthning) where T : Scene
        {
            T scene = null;
            try
            {
                Logger.WriteInformation(this, "Game: Setting scene with the default constructor");

                scene = (T)Activator.CreateInstance(typeof(T), this);
            }
            catch (Exception ex)
            {
                Logger.WriteError(this, $"Game: Error setting scene: {ex.Message}", ex);
            }

            SetScene(scene, sceneMode);
        }
        /// <summary>
        /// Creates a new scene and sets it as the unique active scene
        /// </summary>
        /// <param name="sceneType">Type of scene</param>
        /// <param name="sceneMode">Scene mode</param>
        /// <remarks>Current scenes will be removed from internal scene collection</remarks>
        public void SetScene(Type sceneType, SceneModes sceneMode = SceneModes.ForwardLigthning)
        {
            bool isScene = typeof(Scene).IsAssignableFrom(sceneType);
            if (!isScene)
            {
                throw new ArgumentException($"The {nameof(sceneType)} argument must implement {typeof(Scene)}.", nameof(sceneType));
            }

            Scene scene = null;
            try
            {
                Logger.WriteInformation(this, "Game: Setting scene with the default constructor");

                scene = (Scene)Activator.CreateInstance(sceneType, this);
            }
            catch (Exception ex)
            {
                Logger.WriteError(this, $"Game: Error setting scene: {ex.Message}", ex);
            }

            SetScene(scene, sceneMode);
        }
        /// <summary>
        /// Sets the specified scene to next scene to load
        /// </summary>
        /// <param name="scene">Scene</param>
        /// <param name="sceneMode">Scene mode</param>
        public void SetScene(Scene scene, SceneModes sceneMode = SceneModes.ForwardLigthning)
        {
            if (scene == null)
            {
                return;
            }

            scene.SetRenderMode(sceneMode);
            scene.Order = 1;
            nextScene = scene;
        }
        /// <summary>
        /// Unloads the current scenes and loads the specified scene
        /// </summary>
        /// <param name="sceneToLoad">Scene to load</param>
        private void ChangeScene(Scene sceneToLoad)
        {
            //Deactivate scenes
            scenes.ForEach(s => s.Active = false);

            //Copy collection for disposing
            List<Scene> toDispose = [.. scenes];

            //Clear scene collection
            scenes.Clear();

            toDispose.ForEach(s => s.Dispose());
            toDispose.Clear();

            StartScene(sceneToLoad);

            scenes.Add(sceneToLoad);
            scenes.Sort((p1, p2) => p2.Order.CompareTo(p1.Order));
        }
        /// <summary>
        /// Adds a scene to the internal scene collection
        /// </summary>
        /// <param name="scene">New scene</param>
        private void StartScene(Scene scene)
        {
            Logger.WriteInformation(this, "Game: Begin StartScene");

            try
            {
                scene.Active = false;

                Logger.WriteInformation(this, "Scene: Initialize start");
                scene.Initialize();
                Logger.WriteInformation(this, "Scene: Initialize end");

                scene.Active = true;
            }
            catch (Exception ex)
            {
                Logger.WriteError(this, $"Scene: Initialize error: {ex.Message}", ex);

                throw;
            }

            Logger.WriteInformation(this, "Game: End StartScene");
        }
        /// <summary>
        /// Gets the active scene
        /// </summary>
        public Scene GetActiveScene()
        {
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].Active) return scenes[i];
            }
            return null;
        }

        /// <summary>
        /// Executes a list of resource load tasks
        /// </summary>
        /// <param name="taskGroup">Resource load tasks</param>
        public void LoadResources(ILoadResourceGroup taskGroup)
        {
            if (taskGroup == null)
            {
                return;
            }

            taskGroup.Id ??= $"{GetLoadResourceId()}_{taskGroup.GetType()}";

            resourceRequests.Enqueue(taskGroup);
        }

        /// <summary>
        /// Integrates the requested resources into the resource manager
        /// </summary>
        private void IntegrateResources()
        {
            if (integratingResources)
            {
                return;
            }

            if (resourceRequests.IsEmpty && !ResourceManager.HasRequests)
            {
                return;
            }

            integratingResources = true;

            List<ILoadResourceGroup> groups;

            try
            {
                groups = Task.Run(() => IntegrateResourcesAsync(CancellationToken), CancellationToken).ConfigureAwait(false).GetAwaiter().GetResult();
            }
            catch (OperationCanceledException)
            {
                //Game disposal abandons the pending integration instead of running it over disposed resources
                Logger.WriteWarning(this, $"{nameof(IntegrateResources)} => resource integration cancelled by game disposal");

                return;
            }

            foreach (var gr in groups)
            {
                if (gr.Owner != null && gr.Owner.Disposed)
                {
                    //The scene that requested the group can be disposed while the load runs
                    //Invoking its callbacks against a disposed scene null-references renderer state
                    Logger.WriteWarning(this, $"{nameof(IntegrateResources)} => Load group {gr.Id ?? NoIdString} skipped: owner scene was disposed");
                    continue;
                }

                gr.End();
            }
        }
        private async Task<List<ILoadResourceGroup>> IntegrateResourcesAsync(CancellationToken cancellationToken)
        {
            //Local accumulator: a fresh list per run so concurrent integration cycles
            //never mutate a list another thread is enumerating
            List<ILoadResourceGroup> integratedGroups = [];

            try
            {
                while (!cancellationToken.IsCancellationRequested && resourceRequests.TryDequeue(out var loadResourceGroup))
                {
                    string logText = $"{nameof(Game)}.{nameof(IntegrateResources)}.{loadResourceGroup.Id ?? NoIdString}";

                    await loadResourceGroup.Process();

                    //Buffer reallocation is deferred to the main thread: recreating GPU buffers here
                    //races with the drawing thread (buffers are replaced/disposed and offsets reassigned
                    //while the render thread is writing and binding them)
                    Logger.WriteInformation(this, $"{logText} => BufferManager: Buffer creation deferred to the main thread");
                    pendingBufferCreation.Enqueue(loadResourceGroup.Id);

                    //Resource creation is also deferred to the main thread: creating textures and SRVs here
                    //races with the rendering thread on the immediate device context (D3D11 contexts are not
                    //thread safe) and can produce intermittent corrupted or missing GPU resources
                    Logger.WriteInformation(this, $"{logText} => ResourceManager: Resource creation deferred to the main thread");
                    pendingResourceCreation.Enqueue(loadResourceGroup.Id);

                    integratedGroups.Add(loadResourceGroup);
                }
            }
            finally
            {
                integratingResources = false;
            }

            return integratedGroups;
        }

        /// <summary>
        /// Close game
        /// </summary>
        public void Exit()
        {
            exiting = true;
        }

        /// <summary>
        /// Per frame logic
        /// </summary>
        private void Frame()
        {
            if (exiting)
            {
                Logger.WriteInformation(this, LogLineString);
                Logger.WriteInformation(this, "** Game closed                                                          **");
                Logger.WriteInformation(this, LogLineString);

                //Exit form
                Form.Close();

                return;
            }

            if (paused)
            {
                return;
            }

            GameTime.Update();

            if (nextScene != null)
            {
                ChangeScene(nextScene);
                nextScene = null;

                return;
            }

            var activeScene = GetActiveScene();
            if (activeScene == null)
            {
                return;
            }

            FrameCounters.FrameCount++;

            Logger.WriteInformation(this, $"##### Frame {FrameCounters.FrameCount} Start ####");

            frameSW.Restart();

            FrameInput();

            ProcessBufferCreation();

            FrameSceneUpdate(activeScene);

            FrameSceneDraw(activeScene);

            FramePresent();

            frameSW.Stop();
            GameStatus.Add("TOTAL", frameSW);

            var level = Log.EvaluateTime(frameSW.ElapsedMilliseconds);
            Logger.Write(level, this, $"##### Frame {FrameCounters.FrameCount} End - {frameSW.ElapsedMilliseconds} milliseconds ####");

            if (!integratingResources && !CancellationToken.IsCancellationRequested && (!resourceRequests.IsEmpty || ResourceManager.HasRequests))
            {
                Task.Run(IntegrateResources, CancellationToken).ConfigureAwait(false);
            }

            if (ResourceManager.HasRequests)
            {
                Logger.WriteInformation(this, "ResourceManager: Creating new resources");
                ResourceManager.CreateResources($"ResourceManager.Frame({FrameCounters.FrameCount})");
                Logger.WriteInformation(this, "ResourceManager: New resources created");
            }

            FrameCounters.FramesPerSecond++;
            FrameCounters.FrameTime += GameTime.ElapsedSeconds;

            if (FrameCounters.FrameTime >= 1.0f)
            {
                FrameRefreshCounters();
            }

            if (CollectGameStatus)
            {
                FrameCollectGameStatus();
            }

            GameStatus.Clear();

            FrameCounters.ClearFrame();
        }
        /// <summary>
        /// Update input
        /// </summary>
        private void FrameInput()
        {
            inputSW.Restart();
            Input.Update(GameTime);
            inputSW.Stop();
            GameStatus.Add(nameof(FrameInput), inputSW);
        }
        /// <summary>
        /// Update scene state
        /// </summary>
        /// <param name="scene">Scene</param>
        private void FrameSceneUpdate(Scene scene)
        {
            updateSW.Restart();
            scene.Update(GameTime);
            updateSW.Stop();
            GameStatus.Add(nameof(FrameSceneUpdate), updateSW);
        }
        /// <summary>
        /// Draw scene
        /// </summary>
        /// <param name="scene">Scene</param>
        private void FrameSceneDraw(Scene scene)
        {
            drawSW.Restart();
            scene.Draw(GameTime);
            drawSW.Stop();
            GameStatus.Add(nameof(FrameSceneDraw), drawSW);
        }
        /// <summary>
        /// Present frame
        /// </summary>
        private void FramePresent()
        {
            presentSW.Restart();
            Graphics.Present();
            presentSW.Stop();
            GameStatus.Add(nameof(FramePresent), presentSW);
        }
        /// <summary>
        /// Refreshes frame counters
        /// </summary>
        private void FrameRefreshCounters()
        {
            RuntimeText = GetRuntimeText();

#if DEBUG
            Form.Text = RuntimeText;
#endif
            FrameCounters.FramesPerSecond = 0;
            FrameCounters.FrameTime = 0f;
        }
        /// <summary>
        /// Collects frame status
        /// </summary>
        private void FrameCollectGameStatus()
        {
            statusArgs.Trace = GameStatus.Copy();
            GameStatusCollected?.Invoke(this, statusArgs);
            CollectGameStatus = false;
        }

        /// <summary>
        /// Gets the runtime text with frame counters data
        /// </summary>
        public string GetRuntimeText()
        {
            var counters = FrameCounters.GetFrameCounters(-1);

            return string.Format(
                "{0} - {1} - Frame {2} FPS: {3:000} Updates: {4:00} {5} F. Time: {6:0.0000} (secs) T. Time: {7:0000} (secs)",
                Graphics.DeviceDescription,
                GetActiveScene()?.GetRenderMode() ?? SceneModes.Unknown,
                FrameCounters.FrameCount,
                FrameCounters.FramesPerSecond,
                FrameCounters.PickCounters.TransformUpdatesPerFrame,
                counters,
                GameTime.ElapsedSeconds,
                GameTime.TotalSeconds);
        }
    }
}
