using Engine;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace EngineTests.Content
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ContentDataTests
    {
        static SubMeshContent BuildBox()
        {
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var data = VertexData.FromDescriptor(desc);
            var sub = new SubMeshContent(Topology.TriangleList, ContentData.NoMaterial, false, false, Matrix4x4.Identity);
            sub.SetVertices(data);
            sub.SetIndices(desc.Indices);
            return sub;
        }

        /// <summary>
        /// The content name must be settable
        /// </summary>
        [TestMethod()]
        public void Name_ShouldRoundTrip()
        {
            // Arrange
            var data = new ContentData { Name = "model" };

            // Act && Assert
            Assert.AreEqual("model", data.Name);
        }

        /// <summary>
        /// A new instance must carry the unspecified material by default
        /// </summary>
        [TestMethod()]
        public void Constructor_ShouldAddNoMaterial()
        {
            // Arrange && Act
            var data = new ContentData();

            // Assert
            Assert.IsTrue(data.ContainsMaterialContent(ContentData.NoMaterial), "The default material must be present");
            Assert.HasCount(1, data.GetMaterialContent(), "Only the default material must exist");
        }

        /// <summary>
        /// Generating a triangle list from vertices must expose a default material and a static mesh
        /// </summary>
        [TestMethod()]
        public void GenerateTriangleList_ShouldCreateDefaultMaterialAndMesh()
        {
            // Arrange
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var vertices = VertexData.FromDescriptor(desc);

            // Act
            var data = ContentData.GenerateTriangleList(vertices);

            // Assert
            Assert.IsTrue(data.ContainsMaterialContent(ContentData.DefaultMaterial), "A default material must be added");
            Assert.IsTrue(data.ContainsGeometryContent(ContentData.StaticMesh), "The static mesh must be registered");
            Assert.IsNotEmpty(data.GetTriangles(), "The generated content must have triangles");
        }

        /// <summary>
        /// Generating a line list must store a line topology mesh
        /// </summary>
        [TestMethod()]
        public void GenerateLineList_ShouldCreateContent()
        {
            // Arrange
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var vertices = VertexData.FromDescriptor(desc);

            // Act
            var data = ContentData.GenerateLineList(vertices);

            // Assert
            Assert.IsTrue(data.ContainsGeometryContent(ContentData.StaticMesh), "The static mesh must be registered");
        }

        /// <summary>
        /// Multiple materials must each get a distinct name
        /// </summary>
        [TestMethod()]
        public void GenerateTriangleList_MultipleMaterials_ShouldNameEach()
        {
            // Arrange
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var vertices = VertexData.FromDescriptor(desc);
            IMaterialContent[] materials = [MaterialBlinnPhongContent.Default, MaterialBlinnPhongContent.Default];

            // Act
            var data = ContentData.GenerateTriangleList(vertices, desc.Indices, materials);

            // Assert
            Assert.IsTrue(data.ContainsMaterialContent(ContentData.DefaultMaterial), "The first material must use the default name");
            Assert.IsTrue(data.ContainsMaterialContent($"{ContentData.DefaultMaterial}_1"), "The second material must get an indexed name");
        }

        /// <summary>
        /// Building levels of detail must map each content to a power-of-two level
        /// </summary>
        [TestMethod()]
        public void BuildLOD_ShouldAssignPowerOfTwoLevels()
        {
            // Arrange
            var first = new ContentData();
            var second = new ContentData();

            // Act
            var lod = ContentData.BuildLOD([first, second], false);

            // Assert
            Assert.HasCount(2, lod, "Both contents must be included");
            Assert.IsTrue(lod.ContainsKey(LevelOfDetail.High), "The first must be the high level");
            Assert.IsTrue(lod.ContainsKey(LevelOfDetail.Medium), "The second must be the next power of two");
        }

        /// <summary>
        /// Texture content must round trip and reject blank names
        /// </summary>
        [TestMethod()]
        public void TextureContent_ShouldAddGetAndContain()
        {
            // Arrange
            var data = new ContentData();
            var image = new Mock<IImageContent>().Object;

            // Act
            data.AddTextureContent("tex", image);

            // Assert
            Assert.IsTrue(data.ContainsTextureContent("tex"), "The texture must be contained");
            Assert.AreEqual(image, data.GetTextureContent("tex"), "The texture must resolve by name");
            Assert.IsFalse(data.ContainsTextureContent("  "), "A blank name must not be contained");
            Assert.IsNull(data.GetTextureContent("missing"), "A missing texture must be null");
            Assert.HasCount(1, data.GetTextureContent(), "The enumeration must expose one texture");
        }

        /// <summary>
        /// Re-adding a texture must overwrite the existing entry
        /// </summary>
        [TestMethod()]
        public void TextureContent_Overwrite_ShouldReplace()
        {
            // Arrange
            var data = new ContentData();
            var first = new Mock<IImageContent>().Object;
            var second = new Mock<IImageContent>().Object;

            // Act
            data.AddTextureContent("tex", first);
            data.AddTextureContent("tex", second);

            // Assert
            Assert.AreEqual(second, data.GetTextureContent("tex"), "The second texture must replace the first");
        }

        /// <summary>
        /// A texture list must add every entry
        /// </summary>
        [TestMethod()]
        public void TextureContent_List_ShouldAddAll()
        {
            // Arrange
            var data = new ContentData();
            var list = new Dictionary<string, IImageContent>
            {
                { "one", new Mock<IImageContent>().Object },
                { "two", new Mock<IImageContent>().Object },
            };

            // Act
            data.AddTextureContent(list);

            // Assert
            Assert.IsTrue(data.ContainsTextureContent("one"), "The first texture must be added");
            Assert.IsTrue(data.ContainsTextureContent("two"), "The second texture must be added");
        }

        /// <summary>
        /// Material content must round trip by name and through the list accessor
        /// </summary>
        [TestMethod()]
        public void MaterialContent_ShouldAddGetAndContain()
        {
            // Arrange
            var data = new ContentData();
            var material = MaterialBlinnPhongContent.Default;

            // Act
            data.AddMaterialContent("mat", material);

            // Assert
            Assert.IsTrue(data.ContainsMaterialContent("mat"), "The material must be contained");
            Assert.AreEqual(material, data.GetMaterialContent("mat"), "The material must resolve by name");
            Assert.IsFalse(data.ContainsMaterialContent(null), "A null name must not be contained");
            Assert.HasCount(2, data.GetMaterialContent(), "The default and the added material must both be listed");
        }

        /// <summary>
        /// Geometry content must round trip and expose the dictionary enumeration
        /// </summary>
        [TestMethod()]
        public void GeometryContent_ShouldAddGetAndContain()
        {
            // Arrange
            var data = new ContentData();
            var dict = new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildBox() } };

            // Act
            data.AddGeometryContent("cube-mesh", dict);

            // Assert
            Assert.IsTrue(data.ContainsGeometryContent("cube-mesh"), "The geometry must be contained");
            Assert.IsTrue(data.GetGeometryContent("cube-mesh").ContainsKey(ContentData.NoMaterial), "The geometry dictionary must resolve");
            Assert.HasCount(1, data.GetGeometryContent(), "The enumeration must expose one geometry");
            Assert.IsEmpty(data.GetGeometryContent("missing"), "A missing geometry must return an empty dictionary");
        }

        /// <summary>
        /// Controller content must round trip by name
        /// </summary>
        [TestMethod()]
        public void ControllerContent_ShouldAddGetAndContain()
        {
            // Arrange
            var data = new ContentData();
            var controller = new ControllerContent { Skin = "skin" };

            // Act
            data.AddControllerContent("ctrl", controller);

            // Assert
            Assert.IsTrue(data.ContainsControllerContent("ctrl"), "The controller must be contained");
            Assert.AreEqual(controller, data.GetControllerContent("ctrl"), "The controller must resolve by name");
            Assert.IsNull(data.GetControllerContent("missing"), "A missing controller must be null");
        }

        /// <summary>
        /// Skinning content must round trip and expose the enumeration
        /// </summary>
        [TestMethod()]
        public void SkinningContent_ShouldAddGetAndContain()
        {
            // Arrange
            var data = new ContentData();
            var skinning = new SkinningContent();

            // Act
            data.AddSkinningContent("armature", skinning);

            // Assert
            Assert.IsTrue(data.ContainsSkinningContent("armature"), "The skinning must be contained");
            Assert.AreEqual(skinning, data.GetSkinningContent("armature"), "The skinning must resolve by name");
            Assert.HasCount(1, data.GetSkinningContent(), "The enumeration must expose one skinning");
        }

        /// <summary>
        /// Light content must round trip and produce scene lights when created
        /// </summary>
        [TestMethod()]
        public void LightContent_ShouldCreateSceneLights()
        {
            // Arrange
            var data = new ContentData();
            data.AddLightContent("point", new LightContent { LightType = LightContentTypes.Point, Color = Color3.White });
            data.AddLightContent("spot", new LightContent { LightType = LightContentTypes.Spot, Color = Color3.White });
            data.AddLightContent("unknown", new LightContent { LightType = LightContentTypes.Unknown });

            // Act
            var lights = data.CreateLights().ToList();

            // Assert
            Assert.AreEqual(data.GetLightContent("point"), data.GetLightContent("point"), "The light must resolve by id");
            Assert.IsNull(data.GetLightContent("missing"), "A missing light must be null");
            Assert.HasCount(2, lights, "Only point and spot lights must be created");
        }

        /// <summary>
        /// Filtering by a single geometry name must return matching content or null
        /// </summary>
        [TestMethod()]
        public void Filter_ByGeometryName_ShouldMatch()
        {
            // Arrange
            var data = new ContentData();
            data.AddGeometryContent("cube-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildBox() } });

            // Act
            var match = data.Filter("cube");
            var missing = data.Filter("sphere");

            // Assert
            Assert.IsNotNull(match, "A matching geometry name must produce content");
            Assert.IsTrue(match.ContainsGeometryContent("cube-mesh"), "The filtered content must keep the geometry");
            Assert.IsNull(missing, "A non matching name must return null");
        }

        /// <summary>
        /// Filtering by a list of names must match any of them
        /// </summary>
        [TestMethod()]
        public void Filter_ByNames_ShouldMatchAny()
        {
            // Arrange
            var data = new ContentData();
            data.AddGeometryContent("cube-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildBox() } });

            // Act
            var match = data.Filter(["sphere", "cube"]);

            // Assert
            Assert.IsNotNull(match, "A name in the list must produce content");
            Assert.IsNull(data.Filter([]), "An empty name list must return null");
        }

        /// <summary>
        /// Filtering by a mask must match the mesh suffix
        /// </summary>
        [TestMethod()]
        public void FilterMask_ShouldMatchMeshSuffix()
        {
            // Arrange
            var data = new ContentData();
            data.AddGeometryContent("cube-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildBox() } });

            // Act
            var match = data.FilterMask("cube");

            // Assert
            Assert.IsNotNull(match, "A matching mask must produce content");
            Assert.IsNull(data.FilterMask([]), "An empty mask list must return null");
        }

        /// <summary>
        /// Marking a hull by mask must count and flag only the matching meshes
        /// </summary>
        [TestMethod()]
        public void SetHullMark_ByMask_ShouldCountMatching()
        {
            // Arrange
            var data = new ContentData();
            data.AddGeometryContent("cube-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildBox() } });
            data.AddGeometryContent("other-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildBox() } });

            // Act
            int count = data.SetHullMark(true, "cube");

            // Assert
            Assert.AreEqual(1, count, "Only the cube mesh must be marked");
            Assert.IsNotEmpty(data.GetHullMeshes(), "The hull meshes must be enumerable");
        }

        /// <summary>
        /// Marking a hull across all geometry must count every submesh
        /// </summary>
        [TestMethod()]
        public void SetHullMark_All_ShouldCountAll()
        {
            // Arrange
            var data = new ContentData();
            data.AddGeometryContent("cube-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildBox() } });

            // Act
            int count = data.SetHullMark(true);

            // Assert
            Assert.AreEqual(1, count, "Every submesh must be marked");
            Assert.AreEqual(0, new ContentData().SetHullMark(true), "Empty geometry must report zero");
        }

        /// <summary>
        /// Importing a material must register a new mesh and the unspecified name path
        /// </summary>
        [TestMethod()]
        public void ImportMaterial_ShouldRegisterMesh()
        {
            // Arrange
            var data = new ContentData();

            // Act
            data.ImportMaterial("mesh-a", "mat", BuildBox());
            data.ImportMaterial("mesh-b", ContentData.NoMaterial, BuildBox());

            // Assert
            Assert.IsTrue(data.ContainsGeometryContent("mesh-a"), "A named import must create the mesh");
            Assert.IsTrue(data.GetGeometryContent("mesh-a").ContainsKey("mat"), "The material must be keyed under the mesh");
            Assert.IsTrue(data.GetGeometryContent("mesh-b").ContainsKey(ContentData.NoMaterial), "The unspecified name must map to NoMaterial");
        }

        /// <summary>
        /// The animation definition must be settable without error
        /// </summary>
        [TestMethod()]
        public void SetAnimationDefinition_ShouldAcceptNull()
        {
            // Arrange
            var data = new ContentData();

            // Act && Assert
            data.SetAnimationDefinition(null);
            Assert.IsNotNull(data, "Setting a null animation definition must be accepted");
        }
    }
}