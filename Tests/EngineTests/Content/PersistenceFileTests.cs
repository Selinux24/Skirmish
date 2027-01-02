using Engine;
using Engine.Content;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Threading.Tasks;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for the content persistence descriptors.
    /// </summary>
    /// <remarks>
    /// Loader registration is static, so every extension used here must be unique to avoid polluting the other tests.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class PersistenceFileTests
    {
        private string tempFolder;

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");

            tempFolder = Path.Combine(Path.GetTempPath(), "PersistenceFileTests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(tempFolder);
        }

        [TestCleanup]
        public void CleanupTest()
        {
            if (Directory.Exists(tempFolder))
            {
                Directory.Delete(tempFolder, true);
            }
        }

        /// <summary>
        /// Loader capturing the arguments and returning canned content data.
        /// </summary>
        private class CapturingLoader : ILoader
        {
            private readonly string[] extensions;
            private readonly ContentData[] data;

            internal CapturingLoader(string[] extensions, ContentData[] data)
            {
                this.extensions = extensions;
                this.data = data;
            }

            internal string LoadedFolder { get; private set; }

            internal ContentDataFile LoadedDescriptor { get; private set; }

            /// <inheritdoc/>
            public Func<ILoader> GetLoaderDelegate() => () => this;

            /// <inheritdoc/>
            public string[] GetExtensions() => extensions;

            /// <inheritdoc/>
            public Task<ContentData[]> Load(string contentFolder, ContentDataFile content)
            {
                LoadedFolder = contentFolder;
                LoadedDescriptor = content;

                return Task.FromResult(data);
            }
        }

        [TestMethod()]
        public void AnimationClip_ShouldKeepTheDeclaration()
        {
            var clip = new AnimationClipFile("walk", 4, 12, "skeleton");

            Assert.AreEqual("walk", clip.Name, "The clip name must be kept");
            Assert.AreEqual(4, clip.From, "The first frame must be kept");
            Assert.AreEqual(12, clip.To, "The last frame must be kept");
            Assert.AreEqual("skeleton", clip.Skeleton, "The skeleton name must be kept");
        }

        [TestMethod()]
        public void AnimationClip_ShouldAllowANullSkeleton()
        {
            var clip = new AnimationClipFile("idle", 0, 0);

            Assert.IsNull(clip.Skeleton, "The skeleton is optional");
            Assert.AreEqual(0, clip.From, "The first frame can be zero");
        }

        [TestMethod()]
        public void AnimationClip_ShouldRejectAEmptyName()
        {
            var exception = Assert.Throws<ArgumentException>(() => new AnimationClipFile(" ", 0, 1));

            Assert.AreEqual("name", exception.ParamName, "The clip name must be the reported parameter");
        }

        [TestMethod()]
        public void AnimationClip_ShouldRejectANegativeFrom()
        {
            var exception = Assert.Throws<ArgumentException>(() => new AnimationClipFile("walk", -1, 4));

            Assert.AreEqual("from", exception.ParamName, "The first frame must be the reported parameter");
        }

        [TestMethod()]
        public void AnimationClip_ShouldRejectANegativeTo()
        {
            var exception = Assert.Throws<ArgumentException>(() => new AnimationClipFile("walk", 0, -3));

            Assert.AreEqual("to", exception.ParamName, "The last frame must be the reported parameter");
        }

        [TestMethod()]
        public void Animation_ShouldAppendClips()
        {
            var animation = new AnimationFile()
            {
                TimeStep = 0.5f,
            };

            animation.AddClip("walk", 0, 10);
            animation.AddClip("run", 10, 20);

            Assert.HasCount(2, animation.Clips, "Every added clip must be stored");
            Assert.AreEqual("walk", animation.Clips[0].Name, "The first clip must be kept");
            Assert.AreEqual("run", animation.Clips[1].Name, "The last clip must be kept");
            Assert.AreEqual(20, animation.Clips[1].To, "The clip range must be kept");
            Assert.AreEqual(0.5f, animation.TimeStep, 0.0001, "The time step must be kept");
        }

        [TestMethod()]
        public void Animation_ShouldRejectAnInvalidClip()
        {
            var animation = new AnimationFile();

            Assert.Throws<ArgumentException>(() => animation.AddClip(null, 0, 4), "A clip without name cannot be added");
            Assert.IsEmpty(animation.Clips, "The rejected clip must not be stored");
        }

        [TestMethod()]
        public void Transition_ShouldKeepTheDeclaration()
        {
            var transition = new TransitionFile()
            {
                ClipFrom = "walk",
                ClipTo = "run",
                StartFrom = 0.25f,
                StartTo = 0.75f,
            };

            Assert.AreEqual("walk", transition.ClipFrom, "The source clip must be kept");
            Assert.AreEqual("run", transition.ClipTo, "The target clip must be kept");
            Assert.AreEqual(0.25f, transition.StartFrom, 0.0001, "The source start must be kept");
            Assert.AreEqual(0.75f, transition.StartTo, 0.0001, "The target start must be kept");
        }

        [TestMethod()]
        public void ParticleEmitter_ShouldUseTheDefaultValues()
        {
            var emitter = new ParticleEmitterFile();

            Assert.IsNull(emitter.Name, "The emitter name defaults to null");
            Assert.AreEqual(Vector3.Zero, emitter.Position, "The emitter position defaults to the origin");
            Assert.AreEqual(Vector3.Up, emitter.Velocity, "The emitter velocity defaults to the up direction");
            Assert.AreEqual(1f, emitter.Scale, "The particle scale defaults to one");
            Assert.AreEqual(0f, emitter.EmissionRate, "The emission rate defaults to zero");
            Assert.AreEqual(0f, emitter.Duration, "The emitter duration defaults to zero");
            Assert.IsFalse(emitter.InfiniteDuration, "An infinite duration must be opted in");
            Assert.AreEqual(0f, emitter.MaximumDistance, "The maximum distance defaults to zero");
            Assert.AreEqual(0f, emitter.Distance, "The camera distance defaults to zero");
        }

        [TestMethod()]
        public void ParticleEmitter_ShouldKeepTheSettedValues()
        {
            var emitter = new ParticleEmitterFile()
            {
                Name = "sparks",
                Position = Vector3.UnitY,
                Velocity = Vector3.ForwardLH,
                Scale = 2.5f,
                EmissionRate = 10f,
                Duration = 3f,
                InfiniteDuration = true,
                MaximumDistance = 50f,
                Distance = 25f,
            };

            Assert.AreEqual("sparks", emitter.Name, "The emitter name must be kept");
            Assert.AreEqual(Vector3.UnitY, emitter.Position, "The emitter position must be kept");
            Assert.AreEqual(Vector3.ForwardLH, emitter.Velocity, "The emitter velocity must be kept");
            Assert.AreEqual(2.5f, emitter.Scale, "The particle scale must be kept");
            Assert.AreEqual(10f, emitter.EmissionRate, "The emission rate must be kept");
            Assert.AreEqual(3f, emitter.Duration, "The emitter duration must be kept");
            Assert.IsTrue(emitter.InfiniteDuration, "The infinite duration flag must be kept");
            Assert.AreEqual(50f, emitter.MaximumDistance, "The maximum distance must be kept");
            Assert.AreEqual(25f, emitter.Distance, "The camera distance must be kept");
        }

        [TestMethod()]
        public void AnimationLibrary_ShouldAllowAnEmptyFileName()
        {
            var library = new AnimationLibContentDataFile();

            Assert.IsNull(library.AnimationFileName, "The animation file name defaults to null");

            library.AnimationFileName = "walk.json";

            Assert.AreEqual("walk.json", library.AnimationFileName, "The animation file name must be kept");
        }

        [TestMethod()]
        public void ParticleSystem_ShouldUseTheDefaultValues()
        {
            var system = new ParticleSystemFile();

            Assert.AreEqual(0, system.ParticleType, "The particle type defaults to zero");
            Assert.IsNull(system.Name, "The system name defaults to null");
            Assert.IsNull(system.ContentPath, "The content path defaults to null");
            Assert.IsNull(system.TextureName, "The texture name defaults to null");
            Assert.AreEqual(Vector3.Down, system.Gravity, "The gravity defaults to the down direction");
            Assert.AreEqual(BlendModes.None, system.BlendMode, "The blend mode defaults to none");
        }

        [TestMethod()]
        public void ParticleSystem_ShouldRoundTripThroughJson()
        {
            var system = new ParticleSystemFile()
            {
                Name = "fire",
                ParticleType = 1,
                BlendMode = BlendModes.Additive,
                Gravity = Vector3.Zero,
                MaxDuration = 2f,
            };

            string fileName = Path.Combine(tempFolder, "particles.json");

            system.SerializeJsonToFile(fileName);

            var loaded = SerializationHelper.DeserializeJsonFromFile<ParticleSystemFile>(fileName);

            Assert.AreEqual("fire", loaded.Name, "The system name must survive the round trip");
            Assert.AreEqual(1, loaded.ParticleType, "The particle type must survive the round trip");
            Assert.AreEqual(BlendModes.Additive, loaded.BlendMode, "The blend mode must be serialized as a name");
            Assert.AreEqual(Vector3.Zero, loaded.Gravity, "The gravity must survive the round trip");
            Assert.AreEqual(2f, loaded.MaxDuration, "The max duration must survive the round trip");
        }

        [TestMethod()]
        public void ContentDataFile_ShouldUseTheDefaultValues()
        {
            var content = new ContentDataFile();

            Assert.IsNull(content.ModelFileName, "The model file name defaults to null");
            Assert.AreEqual(Vector3.Zero, content.Position, "The position defaults to the origin");
            Assert.AreEqual(Quaternion.Identity, content.Rotation, "The rotation defaults to the identity");
            Assert.AreEqual(Vector3.One, content.Scale, "The scale defaults to one");
            Assert.IsNull(content.LODMeshes, "The LOD meshes default to null");
            Assert.IsNull(content.HullMeshes, "The hull meshes default to null");
            Assert.IsTrue(content.ReadAnimations, "The animations are read by default");
            Assert.IsNull(content.Animation, "The animation description defaults to null");
            Assert.IsNull(content.ArmatureName, "The armature name defaults to null");
            Assert.IsTrue(content.UseControllerTransform, "The controller transforms are used by default");
            Assert.IsTrue(content.BakeTransforms, "The transforms are baked by default");
        }

        [TestMethod()]
        public void ContentDataFile_IdentityTransform_ShouldBeTheIdentityMatrix()
        {
            Assert.AreEqual(Matrix4x4.Identity, new ContentDataFile().GetTransform(), "The default transform must be the identity matrix");
        }

        [TestMethod()]
        public void ContentDataFile_TranslationTransform_ShouldMoveTheOrigin()
        {
            var transform = new ContentDataFile()
            {
                Position = Vector3.UnitZ * 4f,
            }.GetTransform();

            Assert.AreEqual(Matrix4x4.Translation(Vector3.UnitZ * 4f), transform, "A translation must be applied to the transform");
        }

        [TestMethod()]
        public void ContentDataFile_ScaledTransform_ShouldScaleTheOrigin()
        {
            var transform = new ContentDataFile()
            {
                Scale = Vector3.One * 3f,
            }.GetTransform();

            Assert.AreEqual(Matrix4x4.Scaling(Vector3.One * 3f), transform, "A scaling must be applied to the transform");
        }

        [TestMethod()]
        public async Task ReadContentData_WithAModelFile_ShouldDelegateToTheLoader()
        {
            var data = new ContentData();
            var loader = new CapturingLoader([".pft-model"], [data]);

            Assert.IsTrue(GameResourceManager.RegisterLoaderForFile(".pft-model", loader.GetLoaderDelegate()), "The loader must be registered");

            ContentData[] result = await ContentDataFile.ReadContentData("folder", Path.Combine("models", "unit.pft-model"), TestContext.CancellationToken);

            Assert.HasCount(1, result, "The loader data must be reported");
            Assert.AreSame(data, result[0], "The loader data must be the reported data");
            Assert.AreEqual(Path.Combine("folder", "models"), loader.LoadedFolder, "The descriptor folder must be reported");
            Assert.AreEqual("unit.pft-model", loader.LoadedDescriptor.ModelFileName, "The file name must be built from the path");
        }

        [TestMethod()]
        public async Task ReadContentData_WithADescriptor_ShouldDelegateToTheLoader()
        {
            var content = new ContentDataFile()
            {
                ModelFileName = "unit.pft-descriptor",
            };
            var loader = new CapturingLoader([".pft-descriptor"], []);

            Assert.IsTrue(GameResourceManager.RegisterLoaderForFile(".pft-descriptor", loader.GetLoaderDelegate()), "The loader must be registered");

            ContentData[] result = await ContentDataFile.ReadContentData(null, content, TestContext.CancellationToken);

            Assert.IsEmpty(result, "The loader data must be reported");
            Assert.AreEqual(string.Empty, loader.LoadedFolder, "A missing folder must be reported as an empty string");
            Assert.AreSame(content, loader.LoadedDescriptor, "The given descriptor must be forwarded to the loader");
        }

        [TestMethod()]
        public async Task ReadContentData_WithoutALoader_ShouldThrow()
        {
            var exception = await Assert.ThrowsAsync<EngineException>(async () =>
                await ContentDataFile.ReadContentData("folder", new ContentDataFile() { ModelFileName = "unit.pft-unregistered" }, TestContext.CancellationToken));

            Assert.AreEqual("No loader found for file 'unit.pft-unregistered'", exception.Message, "The missing loader must be reported");
        }

        [TestMethod()]
        public async Task ReadContentData_WithADescriptorFile_ShouldReadTheDescriptor()
        {
            var fileName = Path.Combine(tempFolder, "descriptor.pft-json.json");
            var descriptor = new ContentDataFile()
            {
                ModelFileName = "unit.pft-json",
                Position = Vector3.UnitX,
            };

            descriptor.SerializeJsonToFile(fileName);

            var loader = new CapturingLoader([".pft-json"], []);

            Assert.IsTrue(GameResourceManager.RegisterLoaderForFile(".pft-json", loader.GetLoaderDelegate()), "The loader must be registered");

            ContentData[] result = await ContentDataFile.ReadContentData(tempFolder, fileName, TestContext.CancellationToken);

            Assert.IsEmpty(result, "The loader data must be reported");
            Assert.AreEqual("unit.pft-json", loader.LoadedDescriptor.ModelFileName, "The descriptor file name must be read from disk");
            Assert.AreEqual(Vector3.UnitX, loader.LoadedDescriptor.Position, "The descriptor position must be read from disk");
            Assert.AreEqual(tempFolder, loader.LoadedFolder, "The descriptor folder must be reported");
        }
    }
}