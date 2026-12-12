using Engine;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace EngineTests.Foliage
{
    /// <summary>
    /// Tests for the foliage map channel and patch components
    /// </summary>
    /// <remarks>
    /// The foliage map channel and patch types are internal to the engine, so they are exercised
    /// through reflection. The behaviors covered are the ones tied to the recent fixes:
    /// - FoliageMapChannel.Dispose must null its resource references without disposing the
    ///   shader resource views (they are owned by the ResourceManager cache), so re-entering a
    ///   scene keeps returning live textures.
    /// - FoliagePatch.Channel must be publicly assignable so the planting path can bind the
    ///   patch to its own map channel.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FoliageComponentTests
    {
        public TestContext TestContext { get; set; }

        static Game game;

        static readonly Type channelType = typeof(Game).Assembly.GetType("Engine.BuiltIn.Components.Foliage.FoliageMapChannel", true);
        static readonly Type patchType = typeof(Game).Assembly.GetType("Engine.BuiltIn.Components.Foliage.FoliagePatch", true);
        static readonly Type foliageType = typeof(Engine.BuiltIn.Components.Foliage.Foliage);

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");
        }

        /// <summary>
        /// A shader resource view that records whether its managed dispose ran
        /// </summary>
        sealed class TrackingShaderResourceView(string name) : EngineShaderResourceView(name)
        {
            public bool DisposeCalled;

            protected override void Dispose(bool disposing)
            {
                DisposeCalled = true;
                base.Dispose(disposing);
            }
        }

        static object CreateChannel()
        {
            return Activator.CreateInstance(channelType);
        }

        static object CreatePatch(Engine.Collections.QuadTreeNode node)
        {
            return Activator.CreateInstance(patchType, node);
        }

        static void SetField(object instance, string name, object value)
        {
            var field = instance.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, $"Field {name} not found");

            field.SetValue(instance, value);
        }

        static object GetField(object instance, string name)
        {
            var field = instance.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(field, $"Field {name} not found");

            return field.GetValue(instance);
        }

        static object GetProperty(object instance, string name)
        {
            var prop = instance.GetType().GetProperty(name);

            Assert.IsNotNull(prop, $"Property {name} not found");

            return prop.GetValue(instance);
        }

        static void SetProperty(object instance, string name, object value)
        {
            var prop = instance.GetType().GetProperty(name);

            Assert.IsNotNull(prop, $"Property {name} not found");

            prop.SetValue(instance, value);
        }
        /// <summary>
        /// Disposing a channel must null its texture references without disposing the shader
        /// resource views, so the shared ResourceManager cache is not poisoned
        /// </summary>
        [TestMethod()]
        public void DisposeChannelNullsReferencesWithoutDisposingResources()
        {
            var channel = CreateChannel();
            var textures = new TrackingShaderResourceView("tex");
            var normalMaps = new TrackingShaderResourceView("normal");

            SetField(channel, "Textures", textures);
            SetField(channel, "NormalMaps", normalMaps);

            ((IDisposable)channel).Dispose();

            Assert.IsNull(GetField(channel, "Textures"));
            Assert.IsNull(GetField(channel, "NormalMaps"));

            //The cached resources must stay alive (not disposed by the channel)
            Assert.IsFalse(textures.DisposeCalled);
            Assert.IsFalse(normalMaps.DisposeCalled);
        }
        /// <summary>
        /// Disposing a channel more than once must not throw
        /// </summary>
        [TestMethod()]
        public void DisposeChannelIsIdempotent()
        {
            var channel = CreateChannel();

            ((IDisposable)channel).Dispose();
            ((IDisposable)channel).Dispose();

            Assert.IsNull(GetField(channel, "Textures"));
        }
        /// <summary>
        /// The channel string representation must include the index and radii
        /// </summary>
        [TestMethod()]
        public void ChannelToStringIncludesIndexAndRadii()
        {
            var channel = CreateChannel();

            SetField(channel, "Index", 2);
            SetField(channel, "Seed", 7);
            SetField(channel, "StartRadius", 1f);
            SetField(channel, "EndRadius", 50f);

            var text = channel.ToString();

            Assert.Contains("Channel_2", text);
            Assert.Contains("StartRadius: 1", text);
            Assert.Contains("EndRadius: 50", text);
        }
        /// <summary>
        /// The patch channel setter must be publicly assignable so planting can bind the patch
        /// to its own map channel
        /// </summary>
        [TestMethod()]
        public void PatchChannelSetterIsPublic()
        {
            var patch = CreatePatch(new Engine.Collections.QuadTreeNode(null));

            var setter = patch.GetType().GetProperty("Channel").GetSetMethod(false);

            Assert.IsNotNull(setter, "Channel setter must be public");

            SetProperty(patch, "Channel", 3);

            Assert.AreEqual(3, (int)GetProperty(patch, "Channel"));
        }
        /// <summary>
        /// Constructing a patch without a node must throw
        /// </summary>
        [TestMethod()]
        public void PatchNullNodeThrows()
        {
            var ex = Assert.ThrowsExactly<TargetInvocationException>(() => Activator.CreateInstance(patchType, [null]), "A null node must throw");
            Assert.IsInstanceOfType<ArgumentNullException>(ex.InnerException);
        }
        /// <summary>
        /// A patch reports data presence from its internal data count
        /// </summary>
        [TestMethod()]
        public void PatchHasDataReflectsCount()
        {
            var patch = CreatePatch(new Engine.Collections.QuadTreeNode(null));

            Assert.IsFalse((bool)GetProperty(patch, "HasData"));

            SetField(patch, "foliageCount", 2);

            Assert.IsTrue((bool)GetProperty(patch, "HasData"));
        }
        /// <summary>
        /// A patch is not ready for drawing when it lacks an assigned buffer, even if planted
        /// </summary>
        [TestMethod()]
        public void PatchNotReadyForDrawingWithoutBuffer()
        {
            var patch = CreatePatch(new Engine.Collections.QuadTreeNode(null));

            SetProperty(patch, "Planted", true);
            SetField(patch, "foliageCount", 2);

            Assert.IsFalse((bool)GetProperty(patch, "ReadyForDrawing"));
        }
        /// <summary>
        /// A patch is not ready for drawing when it has no data, even if planted
        /// </summary>
        [TestMethod()]
        public void PatchNotReadyForDrawingWithoutData()
        {
            var patch = CreatePatch(new Engine.Collections.QuadTreeNode(null));

            SetProperty(patch, "Planted", true);

            Assert.IsFalse((bool)GetProperty(patch, "ReadyForDrawing"));
        }
        /// <summary>
        /// A patch without data must return an empty data set
        /// </summary>
        [TestMethod()]
        public void PatchGetDataEmptyWhenNoData()
        {
            var patch = CreatePatch(new Engine.Collections.QuadTreeNode(null));

            var data = (VertexBillboard[])patch.GetType().GetMethod("GetData").Invoke(patch, []);

            Assert.IsEmpty(data);
        }
        /// <summary>
        /// Assigning a buffer to a patch must store it
        /// </summary>
        [TestMethod()]
        public void PatchSetBufferAssignsBuffer()
        {
            var patch = CreatePatch(new Engine.Collections.QuadTreeNode(null));
            var buffer = Activator.CreateInstance(
                typeof(Game).Assembly.GetType("Engine.BuiltIn.Components.Foliage.FoliageBuffer", true),
                game, "PatchBuffer");

            patch.GetType().GetMethod("SetBuffer").Invoke(patch, [buffer]);

            Assert.AreSame(buffer, GetProperty(patch, "Buffer"));
        }
        /// <summary>
        /// Writing a patch without a buffer must skip the write and succeed
        /// </summary>
        [TestMethod()]
        public void PatchWriteDataWithoutBufferSucceeds()
        {
            var patch = CreatePatch(new Engine.Collections.QuadTreeNode(null));

            var result = (bool)patch.GetType().GetMethod("WriteData").Invoke(patch, [null]);

            Assert.IsTrue(result);
        }
        /// <summary>
        /// The patch string representation must include the id and channel
        /// </summary>
        [TestMethod()]
        public void PatchToStringIncludesIdAndChannel()
        {
            var patch = CreatePatch(new Engine.Collections.QuadTreeNode(null));

            SetProperty(patch, "Channel", 1);

            var text = patch.ToString();

            Assert.Contains("Channel_1", text);
            Assert.Contains("Planted:", text);
        }
        /// <summary>
        /// The foliage buffer and patch capacity constants must match the drawing design
        /// </summary>
        [TestMethod()]
        public void FoliageCapacityConstants()
        {
            Assert.AreEqual(32, foliageType.GetField("MaxFoliageBuffers").GetValue(null));
            Assert.AreEqual(64, foliageType.GetField("MaxFoliagePatches").GetValue(null));
        }
        /// <summary>
        /// A freshly constructed foliage component keeps its default point-of-view and wind settings
        /// </summary>
        [TestMethod()]
        public void FoliageDefaults()
        {
            var scene = new Mock<Scene>(game);
            var foliage = new Engine.BuiltIn.Components.Foliage.Foliage(scene.Object, "Vegetation", "Vegetation");

            Assert.IsTrue(foliage.UseCameraAsPointOfView);
            Assert.AreEqual(5f, foliage.NodeSortingSeconds);
            Assert.AreEqual(0f, foliage.WindStrength);
        }
    }
}