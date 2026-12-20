using Engine;
using Engine.BuiltIn.Components.ShadowMapping;
using Engine.BuiltIn.Drawers.Shadows;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace EngineTests.BuiltIn.Components.ShadowMapping
{
    /// <summary>
    /// Tests for the shadow map base class binding and drawer selection
    /// </summary>
    /// <remarks>
    /// The map variants only build their textures, so these tests drive the shared base behavior:
    /// the viewport and depth map binding and the drawer selection per vertex format.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ShadowMapTests
    {
        static Game game;
        static Scene scene;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device, so it is built once per class and reused;
            //the scene is fresh to keep each test isolated
            game ??= new Game("Shadow map unit testing game");

            scene = new Scene(game);
        }

        static ShadowMapSpot CreateSpot(string name = "spot")
        {
            return new ShadowMapSpot(scene, name, 256, 256, 2);
        }

        /// <summary>
        /// Binding must set the map viewports and the light depth map
        /// </summary>
        [TestMethod()]
        public void Bind_ShouldBindTheViewportsAndTheLightDepthMap()
        {
            // Arrange
            using var map = CreateSpot();
            var light = new Mock<ISceneLight>();
            light.SetupGet(l => l.ShadowMapIndex).Returns(1);
            map.LightSource = light.Object;
            var device = new Mock<IEngineDeviceContext>();

            // Act
            map.Bind(device.Object);

            // Assert
            device.Verify(d => d.SetViewports(It.IsAny<Viewport[]>()), Times.Once, "The map viewports must be bound");
            device.Verify(d => d.SetRenderTargets(null, false, Color.Transparent, It.IsAny<EngineDepthStencilView>(), true, false, true), Times.Once, "The light depth map must be bound without render target");
        }

        /// <summary>
        /// Binding without a light source must bind a null depth map
        /// </summary>
        [TestMethod()]
        public void Bind_WithoutLightSource_ShouldBindANullDepthMap()
        {
            // Arrange
            using var map = CreateSpot();
            var device = new Mock<IEngineDeviceContext>();

            // Act
            map.Bind(device.Object);

            // Assert
            device.Verify(d => d.SetRenderTargets(null, false, Color.Transparent, null, true, false, true), Times.Once, "Without a light source the depth map must stay null");
        }

        /// <summary>
        /// The opaque drawer selection must follow the vertex type and the instancing flag
        /// </summary>
        [TestMethod()]
        public void GetDrawer_ShouldSelectTheOpaqueShadowDrawer()
        {
            // Arrange
            using var map = CreateSpot();

            // Act && Assert
            Assert.IsInstanceOfType<BuiltInPosition>(map.GetDrawer<VertexPosition>(false, false), "A plain position vertex must use the point shadow drawer");
            Assert.IsInstanceOfType<BuiltInPositionInstanced>(map.GetDrawer<VertexPosition>(true, false), "An instanced position vertex must use the instanced drawer");
            Assert.IsInstanceOfType<BuiltInPositionSkinned>(map.GetDrawer<VertexSkinnedPosition>(false, false), "A skinned vertex must use the skinned drawer");
            Assert.IsInstanceOfType<BuiltInPositionSkinnedInstanced>(map.GetDrawer<VertexSkinnedPosition>(true, false), "An instanced skinned vertex must use the instanced skinned drawer");
        }

        /// <summary>
        /// The transparent drawer selection must follow the vertex type and the instancing flag
        /// </summary>
        [TestMethod()]
        public void GetDrawer_ShouldSelectTheTransparentShadowDrawer()
        {
            // Arrange
            using var map = CreateSpot();

            // Act && Assert
            Assert.IsInstanceOfType<BuiltInTransparentPosition>(map.GetDrawer<VertexPositionTexture>(false, true), "A textured vertex with alpha must use the transparent drawer");
            Assert.IsInstanceOfType<BuiltInTransparentPositionInstanced>(map.GetDrawer<VertexPositionTexture>(true, true), "An instanced textured vertex must use the instanced transparent drawer");
            Assert.IsInstanceOfType<BuiltInTransparentPositionSkinned>(map.GetDrawer<VertexSkinnedPositionTexture>(false, true), "A skinned textured vertex must use the skinned transparent drawer");
            Assert.IsInstanceOfType<BuiltInTransparentPositionSkinnedInstanced>(map.GetDrawer<VertexSkinnedPositionTexture>(true, true), "An instanced skinned textured vertex must use the instanced skinned transparent drawer");
        }

        /// <summary>
        /// A textured vertex without the alpha request must keep the opaque drawer
        /// </summary>
        [TestMethod()]
        public void GetDrawer_WithoutTextureAlpha_ShouldKeepTheOpaqueDrawer()
        {
            // Arrange
            using var map = CreateSpot();

            // Act && Assert
            Assert.IsInstanceOfType<BuiltInPosition>(map.GetDrawer<VertexPositionTexture>(false, false), "The texture channel alone must not request the transparent drawer");
        }

        /// <summary>
        /// The mesh overload must resolve the drawer from the mesh vertex type
        /// </summary>
        [TestMethod()]
        public void GetDrawer_FromMesh_ShouldUseTheMeshVertexType()
        {
            // Arrange
            using var map = CreateSpot();
            var texturedMesh = new Mock<IMesh>();
            texturedMesh.Setup(m => m.GetVertexType()).Returns(default(VertexPositionTexture));
            var plainMesh = new Mock<IMesh>();
            plainMesh.Setup(m => m.GetVertexType()).Returns(default(VertexPosition));

            // Act && Assert
            Assert.IsInstanceOfType<BuiltInTransparentPosition>(map.GetDrawer(texturedMesh.Object, false, true), "The mesh vertex type must drive the transparent drawer");
            Assert.IsInstanceOfType<BuiltInPosition>(map.GetDrawer(plainMesh.Object, false, false), "The mesh vertex type must drive the opaque drawer");
        }
    }
}