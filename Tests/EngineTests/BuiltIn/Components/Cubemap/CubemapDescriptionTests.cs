using Engine.BuiltIn.Components.Cubemap;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EngineTests.BuiltIn.Components.Cubemap
{
    /// <summary>
    /// Tests for the cube map description and its face layout
    /// </summary>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class CubemapDescriptionTests
    {
        /// <summary>
        /// Asserts a face rectangle in the cross layout
        /// </summary>
        static void AssertFace(Engine.Mathematics.RectI face, int x, int y, int size)
        {
            Assert.AreEqual(x, face.X, "The face left must match the cross layout");
            Assert.AreEqual(y, face.Y, "The face top must match the cross layout");
            Assert.AreEqual(size, face.Width, "The face width must match the face size");
            Assert.AreEqual(size, face.Height, "The face height must match the face size");
        }
        /// <summary>
        /// A new description must expose the documented defaults
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldExposeDefaults()
        {
            // Arrange && Act
            var description = new CubemapDescription();

            // Assert
            Assert.IsFalse(description.DepthEnabled, "The depth must be disabled for cube maps");
            Assert.IsTrue(description.IsCubic, "A single cubic texture is assumed by default");
            Assert.IsNull(description.CubicTexture, "The texture must default to null");
            Assert.IsNull(description.PlainTextures, "The plain textures must default to null");
            Assert.AreEqual(CubeMapGeometry.Sphere, description.Geometry, "The sphere is the default geometry");
            Assert.IsFalse(description.ReverseFaces, "The faces are not reversed by default");
            Assert.AreEqual(0f, description.Radius, "The radius must default to zero");
            Assert.IsEmpty(description.Faces, "No faces are computed by default");
        }
        /// <summary>
        /// Building a cubic box must carry the texture and the radius
        /// </summary>
        [TestMethod()]
        public void Box_WithoutFaceSize_ShouldBuildCubicBox()
        {
            // Arrange && Act
            var description = CubemapDescription.Box("sky.cubemap", 25f);

            // Assert
            Assert.AreEqual("sky.cubemap", description.CubicTexture, "The texture must carry through");
            Assert.AreEqual(CubeMapGeometry.Box, description.Geometry, "The box geometry must be used");
            Assert.AreEqual(25f, description.Radius, "The radius must carry through");
            Assert.IsTrue(description.IsCubic, "The box must be cubic");
            Assert.IsEmpty(description.Faces, "A single texture needs no face layout");
        }
        /// <summary>
        /// Building a cubic box from a cross texture must compute the face layout
        /// </summary>
        [TestMethod()]
        public void Box_WithFaceSize_ShouldComputeTheFaceLayout()
        {
            // Arrange && Act
            var description = CubemapDescription.Box("cross.dds", 32, 25f);

            // Assert
            Assert.AreEqual(CubeMapGeometry.Box, description.Geometry, "The box geometry must be used");
            Assert.AreEqual(25f, description.Radius, "The radius must carry through");
            Assert.HasCount(6, description.Faces, "A cross texture has six faces");

            AssertFace(description.Faces[0], 64, 32, 32);
            AssertFace(description.Faces[1], 0, 32, 32);
            AssertFace(description.Faces[2], 32, 0, 32);
            AssertFace(description.Faces[3], 32, 64, 32);
            AssertFace(description.Faces[4], 32, 32, 32);
            AssertFace(description.Faces[5], 96, 32, 32);
        }
        /// <summary>
        /// Building a cubic sphere must keep the cubic texture without faces
        /// </summary>
        [TestMethod()]
        public void Sphere_WithoutFaceSize_ShouldBuildCubicSphere()
        {
            // Arrange && Act
            var description = CubemapDescription.Sphere("sky.cubemap", 10f);

            // Assert
            Assert.AreEqual("sky.cubemap", description.CubicTexture, "The texture must carry through");
            Assert.AreEqual(CubeMapGeometry.Sphere, description.Geometry, "The sphere geometry must be used");
            Assert.AreEqual(10f, description.Radius, "The radius must carry through");
            Assert.IsTrue(description.IsCubic, "The sphere must be cubic");
            Assert.IsEmpty(description.Faces, "A single texture needs no face layout");
        }
        /// <summary>
        /// Building a cubic sphere from a cross texture must compute the face layout
        /// </summary>
        [TestMethod()]
        public void Sphere_WithFaceSize_ShouldComputeTheFaceLayout()
        {
            // Arrange && Act
            var description = CubemapDescription.Sphere("cross.dds", 8, 10f);

            // Assert
            Assert.AreEqual(CubeMapGeometry.Sphere, description.Geometry, "The sphere geometry must be used");
            Assert.HasCount(6, description.Faces, "A cross texture has six faces");
            AssertFace(description.Faces[4], 8, 8, 8);
            AssertFace(description.Faces[5], 24, 8, 8);
        }
        /// <summary>
        /// Building a hemispheric cube map from a single texture must wrap it
        /// </summary>
        [TestMethod()]
        public void Hemispheric_WithATexture_ShouldWrapIt()
        {
            // Arrange && Act
            var description = CubemapDescription.Hemispheric("horizon.dds", 5f);

            // Assert
            Assert.HasCount(1, description.PlainTextures, "The single texture must be wrapped");
            Assert.AreEqual("horizon.dds", description.PlainTextures[0], "The texture must carry through");
            Assert.AreEqual(CubeMapGeometry.Hemispheric, description.Geometry, "The hemispheric geometry must be used");
            Assert.AreEqual(5f, description.Radius, "The radius must carry through");
            Assert.IsFalse(description.IsCubic, "The hemispheric map is not cubic");
            Assert.IsNull(description.CubicTexture, "The cubic texture must stay empty");
        }
        /// <summary>
        /// Building a hemispheric cube map must keep the whole texture list
        /// </summary>
        [TestMethod()]
        public void Hemispheric_WithTextures_ShouldKeepThem()
        {
            // Arrange
            string[] textures = ["a.dds", "b.dds"];

            // Act
            var description = CubemapDescription.Hemispheric(textures, 3f);

            // Assert
            Assert.HasCount(2, description.PlainTextures, "Every texture must be kept");
            Assert.AreEqual("a.dds", description.PlainTextures[0], "The first texture must be kept");
            Assert.AreEqual("b.dds", description.PlainTextures[1], "The second texture must be kept");
            Assert.IsFalse(description.IsCubic, "The hemispheric map is not cubic");
        }
        /// <summary>
        /// The face layout must scale with the face size
        /// </summary>
        [TestMethod()]
        public void ComputeCubemapFaces_ShouldScaleWithTheFaceSize()
        {
            // Arrange && Act
            var faces = CubemapDescription.ComputeCubemapFaces(16);

            // Assert
            Assert.HasCount(6, faces, "A cross texture has six faces");
            AssertFace(faces[0], 32, 16, 16);
            AssertFace(faces[1], 0, 16, 16);
            AssertFace(faces[2], 16, 0, 16);
            AssertFace(faces[3], 16, 32, 16);
            AssertFace(faces[4], 16, 16, 16);
            AssertFace(faces[5], 48, 16, 16);
        }
        /// <summary>
        /// A single pixel face size must still produce a valid layout
        /// </summary>
        [TestMethod()]
        public void ComputeCubemapFaces_WithASinglePixel_ShouldBuildTinyFaces()
        {
            // Arrange && Act
            var faces = CubemapDescription.ComputeCubemapFaces(1);

            // Assert
            Assert.HasCount(6, faces, "A cross texture has six faces");
            AssertFace(faces[0], 2, 1, 1);
            AssertFace(faces[5], 3, 1, 1);
        }
    }
}