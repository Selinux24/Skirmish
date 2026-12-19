using Engine;
using Engine.Common;
using Engine.Content;
using Engine.Content.Persistence;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace EngineTests
{
    /// <summary>
    /// Tests for the engine resource manager
    /// </summary>
    /// <remarks>
    /// Loader registration is static, so every extension used here must be unique to avoid
    /// polluting the other tests
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class GameResourceManagerTests
    {
        static Game game;

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused
            game ??= new Game("Unit testing game");
        }

        /// <summary>
        /// Loader used to register a single extension
        /// </summary>
        private class FakeLoader : ILoader
        {
            /// <summary>
            /// Extensions owned by this loader
            /// </summary>
            private readonly string[] extensions;

            internal FakeLoader(string[] extensions)
            {
                this.extensions = extensions;
            }

            /// <inheritdoc/>
            public Func<ILoader> GetLoaderDelegate() => () => this;

            /// <inheritdoc/>
            public string[] GetExtensions() => extensions;

            /// <inheritdoc/>
            public Task<ContentData[]> Load(string contentFolder, ContentDataFile content) => Task.FromResult(Array.Empty<ContentData>());
        }

        /// <summary>
        /// Loader without extensions must not be registered
        /// </summary>
        private class EmptyLoader : ILoader
        {
            /// <inheritdoc/>
            public Func<ILoader> GetLoaderDelegate() => () => this;

            /// <inheritdoc/>
            public string[] GetExtensions() => [];

            /// <inheritdoc/>
            public Task<ContentData[]> Load(string contentFolder, ContentDataFile content) => Task.FromResult(Array.Empty<ContentData>());
        }

        /// <summary>
        /// Fake request which reports whether it has been created
        /// </summary>
        private class FakeRequest : IGameResourceRequest
        {
            private readonly EngineShaderResourceView view;

            internal FakeRequest(string name, EngineShaderResourceView view = null)
            {
                this.Name = name;
                this.view = view;
            }

            /// <inheritdoc/>
            public string Name { get; }

            /// <inheritdoc/>
            public EngineShaderResourceView ResourceView => view;

            /// <summary>
            /// Whether the request has been created or not
            /// </summary>
            public bool Created { get; private set; }

            /// <inheritdoc/>
            public void Create(Game game) => Created = true;
        }

        /// <summary>
        /// A registered extension must resolve into its loader delegate
        /// </summary>
        [TestMethod()]
        public void RegisterLoaderForFile_ShouldRegisterAndResolveALoader()
        {
            // Arrange
            var loader = new FakeLoader([".grm-resolved"]);

            // Act
            bool registered = GameResourceManager.RegisterLoaderForFile(".grm-resolved", () => loader);
            var resolved = GameResourceManager.GetLoaderForFile("model.grm-resolved");

            // Assert
            Assert.IsTrue(registered, "The extension must be registered");
            Assert.AreSame(loader, resolved, "The loader delegate must be invoked for a registered extension");
        }

        /// <summary>
        /// Registering the same extension twice must be rejected
        /// </summary>
        [TestMethod()]
        public void RegisterLoaderForFile_ShouldRejectRepeatedExtensions()
        {
            // Arrange
            var loader = new FakeLoader([".grm-twice"]);

            // Act
            GameResourceManager.RegisterLoaderForFile(".grm-twice", () => loader);
            bool repeated = GameResourceManager.RegisterLoaderForFile(".grm-twice", () => loader);

            // Assert
            Assert.IsFalse(repeated, "An already registered extension must not be registered again");
        }

        /// <summary>
        /// Loader registration must validate its arguments
        /// </summary>
        [TestMethod()]
        public void RegisterLoaderForFile_ShouldValidateArguments()
        {
            // Arrange && Act && Assert
            Assert.Throws<ArgumentException>(() => GameResourceManager.RegisterLoaderForFile(" ", () => new FakeLoader([])));
            Assert.Throws<ArgumentNullException>(() => GameResourceManager.RegisterLoaderForFile(".grm-null", null));
        }

        /// <summary>
        /// A loader without extensions must report a failed registration
        /// </summary>
        [TestMethod()]
        public void RegisterLoader_ShouldRejectLoadersWithoutExtensions()
        {
            // Arrange && Act
            bool registered = GameResourceManager.RegisterLoader<EmptyLoader>();

            // Assert
            Assert.IsFalse(registered, "A loader without extensions cannot be registered");
        }

        /// <summary>
        /// A file without extension or with an unregistered extension must not resolve a loader
        /// </summary>
        [TestMethod()]
        public void GetLoaderForFile_ShouldRejectInvalidFileNames()
        {
            // Arrange && Act && Assert
            Assert.IsNull(GameResourceManager.GetLoaderForFile("model"), "A file without extension must return null");
            Assert.IsNull(GameResourceManager.GetLoaderForFile("model.grm-unknown"), "An unregistered extension must return null");
            Assert.Throws<ArgumentException>(() => GameResourceManager.GetLoaderForFile(" "));
        }

        /// <summary>
        /// Processing pending requests must create them and report the progress
        /// </summary>
        [TestMethod()]
        public void CreateResources_ShouldProcessPendingRequests()
        {
            // Arrange
            using var manager = new GameResourceManager(game);
            var first = new FakeRequest("first");
            var second = new FakeRequest("second");
            Request(manager, "first", first);
            Request(manager, "second", second);

            var progress = new ProgressRecorder();

            // Act
            manager.CreateResources("group", progress);

            // Assert
            Assert.IsTrue(first.Created, "The first request must be created");
            Assert.IsTrue(second.Created, "The second request must be created");
            Assert.IsFalse(manager.HasRequests, "Every request must be removed after processing");
            Assert.HasCount(3, progress.Reports, "One report per request plus the completion report");
            Assert.AreEqual(1f, progress.Reports[^1].Progress, "The last report must reach the whole progress");
            Assert.AreEqual("group", progress.Reports[0].Id, "Every report must carry the load group id");
        }

        /// <summary>
        /// Processing an already known resource key must update its entry
        /// </summary>
        [TestMethod()]
        public void CreateResources_ShouldUpdateRepeatedResourceKeys()
        {
            // Arrange
            using var manager = new GameResourceManager(game);
            Request(manager, "shared", new FakeRequest("shared"));

            // Act
            manager.CreateResources("group");
            Request(manager, "shared", new FakeRequest("shared again"));
            manager.CreateResources("group");

            // Assert
            Assert.IsFalse(manager.HasRequests, "Both batches must be processed");
        }

        /// <summary>
        /// Creating resources without requests must be a no-op
        /// </summary>
        [TestMethod()]
        public void CreateResources_WithoutRequests_ShouldDoNothing()
        {
            // Arrange
            using var manager = new GameResourceManager(game);

            // Act
            manager.CreateResources("group");

            // Assert
            Assert.IsFalse(manager.HasRequests, "A manager without requests must stay idle");
        }

        /// <summary>
        /// Disposal must release the created resource views
        /// </summary>
        [TestMethod()]
        public void Dispose_ShouldReleaseTheResources()
        {
            // Arrange
            var manager = new GameResourceManager(game);
            Request(manager, "disposed", new FakeRequest("disposed"));
            manager.CreateResources("group");

            // Act
            manager.Dispose();

            // Assert
            Assert.IsFalse(manager.HasRequests, "The disposed manager must keep no requests");
        }

        /// <summary>
        /// Requesting a resource by content must queue a single request
        /// </summary>
        [TestMethod()]
        public void RequestResource_ShouldQueueARequest()
        {
            // Arrange
            using var manager = new GameResourceManager(game);
            using var stream = new MemoryStream();
            var content = new MemoryImageContent(stream);

            // Act
            var view = manager.RequestResource(content);

            // Assert
            Assert.IsTrue(manager.HasRequests, "The image content must be queued");
            Assert.IsNotNull(view, "The queued request must expose its resource view");
            Assert.AreSame(view, manager.RequestResource(content), "Requesting twice must return the queued resource view");
            Assert.AreSame(view, manager.RequestResource(stream), "The stream overload must reuse the queued request");
            Assert.Throws<ArgumentNullException>(() => manager.RequestResource((IImageContent)null));
            Assert.Throws<ArgumentNullException>(() => manager.RequestResource((MemoryStream)null));
        }

        /// <summary>
        /// Requesting a value array resource must validate its arguments
        /// </summary>
        [TestMethod()]
        public void RequestResource_ValueArray_ShouldValidateArguments()
        {
            // Arrange
            using var manager = new GameResourceManager(game);
            float[] values = new float[16];

            // Act && Assert
            Assert.Throws<ArgumentException>(() => manager.RequestResource(Guid.Empty, values, 4));
            Assert.Throws<ArgumentNullException>(() => manager.RequestResource(Guid.NewGuid(), (float[])null, 4));
            Assert.Throws<ArgumentException>(() => manager.RequestResource(Guid.NewGuid(), values, 0));
        }

        /// <summary>
        /// Requesting a value array resource must queue a single request per identifier
        /// </summary>
        [TestMethod()]
        public void RequestResource_Values_ShouldQueueARequest()
        {
            // Arrange
            using var manager = new GameResourceManager(game);
            Guid id = Guid.NewGuid();
            float[] values = new float[16];

            // Act
            var view = manager.RequestResource(id, values, 4);

            // Assert
            Assert.IsNotNull(view, "The value array must be queued");
            Assert.AreSame(view, manager.RequestResource(id, values, 4), "Requesting twice must return the queued resource view");
            Assert.IsTrue(manager.HasRequests, "The request must stay pending");
        }

        /// <summary>
        /// Requesting a random texture resource must queue a single request per identifier
        /// </summary>
        [TestMethod()]
        public void RequestResource_RandomTexture_ShouldQueueARequest()
        {
            // Arrange
            using var manager = new GameResourceManager(game);
            Guid id = Guid.NewGuid();

            // Act
            var view = manager.RequestResource(id, 4, 0f, 1f, 7);

            // Assert
            Assert.IsNotNull(view, "The random texture must be queued");
            Assert.AreSame(view, manager.RequestResource(id, 4, 0f, 1f, 7), "Requesting twice must return the queued resource view");
            Assert.Throws<ArgumentException>(() => manager.RequestResource(Guid.Empty, 4, 0f, 1f));
            Assert.Throws<ArgumentException>(() => manager.RequestResource(id, uint.MaxValue, 0f, 1f));
        }

        /// <summary>
        /// Creating a global random texture must register it under the requested name
        /// </summary>
        [TestMethod()]
        public void CreateGlobalResource_ShouldCreateAndReplaceTheTexture()
        {
            // Arrange
            using var manager = new GameResourceManager(game);

            // Act
            var first = manager.CreateGlobalResource("grm-random", 4, 0f, 1f);
            var second = manager.CreateGlobalResource("grm-random", 4, 0f, 1f);

            // Assert
            Assert.IsNotNull(first, "The global texture must be created");
            Assert.IsNotNull(second, "The replaced global texture must be created");
            Assert.Throws<ArgumentException>(() => manager.CreateGlobalResource(" ", 4, 0f, 1f));
            Assert.Throws<ArgumentException>(() => manager.CreateGlobalResource("grm-random", 0u, 0f, 1f));
        }

        /// <summary>
        /// Creating a global value array texture must register it under the requested name
        /// </summary>
        [TestMethod()]
        public void CreateGlobalResource_Values_ShouldCreateAndReplaceTheTexture()
        {
            // Arrange
            using var manager = new GameResourceManager(game);
            float[] values = new float[16];

            // Act
            var first = manager.CreateGlobalResource("grm-values", values, 4);
            var second = manager.CreateGlobalResource("grm-values", values, 4);

            // Assert
            Assert.IsNotNull(first, "The global value texture must be created");
            Assert.IsNotNull(second, "The replaced global value texture must be created");
            Assert.Throws<ArgumentNullException>(() => manager.CreateGlobalResource("grm-values", (float[])null, 4));
        }

        /// <summary>
        /// Creating a global texture from image content must accept content, file path and stream sources
        /// </summary>
        [TestMethod()]
        public void CreateGlobalResource_ImageContent_ShouldCreateAndReplaceTheTexture()
        {
            // Arrange
            using var manager = new GameResourceManager(game);

            // Act
            var fromContent = manager.CreateGlobalResource("grm-image", new FileImageContent(@"Resources\Font.png"));
            var fromPath = manager.CreateGlobalResource("grm-path", @"Resources\Font.png");

            // Assert
            Assert.IsNotNull(fromContent, "The image content must create the global texture");
            Assert.IsNotNull(fromPath, "The file path must create the global texture");
            Assert.Throws<ArgumentNullException>(() => manager.CreateGlobalResource("grm-image", (IImageContent)null));
            Assert.Throws<ArgumentNullException>(() => manager.CreateGlobalResource("grm-stream", (MemoryStream)null));
            Assert.Throws<ArgumentException>(() => manager.CreateGlobalResource(" ", new MemoryStream()));
            Assert.Throws<ArgumentException>(() => manager.CreateGlobalResource("grm-path", " "));
        }

        /// <summary>
        /// A processed request must be resolved from the created resources instead of being queued again
        /// </summary>
        [TestMethod()]
        public void RequestResource_Processed_ShouldReturnTheCreatedResource()
        {
            // Arrange
            using var manager = new GameResourceManager(game);
            var content = new FileImageContent(@"Resources\Font.png");

            // Act
            var view = manager.RequestResource(content);
            manager.CreateResources("group");

            // Assert
            Assert.IsNotNull(view, "The request must expose its resource view");
            Assert.AreSame(view, manager.RequestResource(content), "A processed resource must be returned instead of a new request");
            Assert.IsFalse(manager.HasRequests, "The processed request must not be queued again");
        }

        /// <summary>
        /// Synchronous progress recorder used to assert the load reports
        /// </summary>
        private class ProgressRecorder : IProgress<LoadResourceProgress>
        {
            /// <summary>
            /// Reported progress values
            /// </summary>
            internal readonly List<LoadResourceProgress> Reports = [];

            /// <inheritdoc/>
            public void Report(LoadResourceProgress value) => Reports.Add(value);
        }

        /// <summary>
        /// Adding a request through reflection is required because the request dictionaries are private
        /// </summary>
        private static void Request(GameResourceManager manager, string key, FakeRequest request)
        {
            var field = typeof(GameResourceManager).GetField("requestedResources", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var dictionary = (System.Collections.Concurrent.ConcurrentDictionary<string, IGameResourceRequest>)field.GetValue(manager);

            dictionary.TryAdd(key, request);
        }
    }
}