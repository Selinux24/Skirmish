using Engine;
using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Drawers.PostProcess;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.PostProcess
{
    /// <summary>
    /// Tests for the ambient occlusion shader wrappers and drawer construction
    /// </summary>
    /// <remarks>
    /// The wrappers compile the HLSL embedded in the post-process resources, so building them verifies
    /// that the resources are wired and the shaders (including the temporal accumulation pass) compile.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class AmbientOcclusionDrawerTests
    {
        static Game game;

        [TestInitialize()]
        public void Setup()
        {
            WindowsExtensions.Startup();

            //The game owns the D3D device and the shader compiler, so it is built once per class and reused
            game ??= new Game("Ambient occlusion unit testing game");
        }
        /// <summary>
        /// The temporal accumulation wrapper must compile its shader
        /// </summary>
        [TestMethod()]
        public void AmbientOcclusionTemporalPs_ShouldCompileTheShader()
        {
            // Act
            var shader = new AmbientOcclusionTemporalPs();

            // Assert
            Assert.IsNotNull(shader.Shader, "The temporal accumulation shader must compile from the embedded resource");
        }
        /// <summary>
        /// The apply wrapper must compile the edge-aware blur shader
        /// </summary>
        [TestMethod()]
        public void AmbientOcclusionApplyPs_ShouldCompileTheShader()
        {
            // Act
            var shader = new AmbientOcclusionApplyPs();

            // Assert
            Assert.IsNotNull(shader.Shader, "The apply shader must compile from the embedded resource");
        }
        /// <summary>
        /// The ambient occlusion generation wrapper must compile its shader
        /// </summary>
        [TestMethod()]
        public void AmbientOcclusionPs_ShouldCompileTheShader()
        {
            // Act
            var shader = new AmbientOcclusionPs();

            // Assert
            Assert.IsNotNull(shader.Shader, "The ambient occlusion shader must compile from the embedded resource");
        }
        /// <summary>
        /// The drawer must build with the temporal accumulation constant buffer and shader
        /// </summary>
        [TestMethod()]
        public void BuiltInAmbientOcclusion_ShouldBeConstructible()
        {
            // Act
            var drawer = BuiltInShaders.GetDrawer<BuiltInAmbientOcclusion>(false);

            // Assert
            Assert.IsNotNull(drawer);
        }
    }
}