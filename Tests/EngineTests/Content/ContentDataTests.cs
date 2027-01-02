using Engine;
using Engine.Animation;
using Engine.Common;
using Engine.Content;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace EngineTests.Content
{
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

        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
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
        /// A submesh without a position channel must not add a null mesh to the collection
        /// </summary>
        [TestMethod()]
        public async Task CreateGeometry_WithoutPositions_ShouldNotStoreANullMesh()
        {
            // Arrange
            var withoutPositions = new SubMeshContent(Topology.TriangleList, "empty-mat", false, false, Matrix4x4.Identity);

            withoutPositions.SetVertices([
                new VertexData { Texture = Vector2.Zero },
                new VertexData { Texture = new Vector2(1f, 0f) },
                new VertexData { Texture = new Vector2(0f, 1f) },
            ]);

            var withPositions = new SubMeshContent(Topology.TriangleList, "valid-mat", false, false, Matrix4x4.Identity);

            withPositions.SetVertices([
                new VertexData { Position = Vector3.Zero },
                new VertexData { Position = Vector3.UnitX },
                new VertexData { Position = Vector3.UnitY },
            ]);

            var data = new ContentData();

            data.AddGeometryContent("mesh", new Dictionary<string, SubMeshContent>
            {
                { "empty-mat", withoutPositions },
                { "valid-mat", withPositions },
            });

            // Act
            var result = await data.CreateGeometry(false, false, null, TestContext.CancellationToken);

            // Assert
            Assert.HasCount(1, result, "The mesh group must be reported");
            Assert.HasCount(1, result["mesh"].GetNames(), "Only the submesh with positions must be stored");
            Assert.AreEqual("valid-mat", result["mesh"].GetNames().Single(), "The drawable submesh must be the stored one");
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
            Assert.HasCount(1, data.GetControllerContent(), "The enumeration must expose one controller");
            Assert.AreEqual("ctrl", data.GetControllerContent().Single().Name, "The enumeration must expose the controller name");
            Assert.IsFalse(data.ContainsControllerContent(" "), "A blank name is never contained");
        }

        /// <summary>
        /// Empty content collections must enumerate without entries
        /// </summary>
        [TestMethod()]
        public void Enumerations_WhenEmpty_ShouldReportNoEntries()
        {
            // Arrange
            var data = new ContentData();

            // Assert
            Assert.IsEmpty(data.GetControllerContent(), "No controller must be enumerated");
            Assert.IsEmpty(data.GetGeometryContent(), "No geometry must be enumerated");
            Assert.IsEmpty(data.GetSkinningContent(), "No skinning must be enumerated");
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

        /// <summary>
        /// The animation content dictionary is private, so it is read through reflection to assert the filtering
        /// </summary>
        private static Dictionary<string, IEnumerable<AnimationContent>> Animations(ContentData data)
        {
            var field = typeof(ContentData).GetField("animationContent", BindingFlags.Instance | BindingFlags.NonPublic);

            return (Dictionary<string, IEnumerable<AnimationContent>>)field.GetValue(data);
        }
        /// <summary>
        /// Builds a skeleton with a root and a child joint
        /// </summary>
        private static Skeleton BuildSkeleton()
        {
            var child = new Joint("child", "bone-child", null, Matrix4x4.Identity, Matrix4x4.Identity);
            var root = new Joint("root", "bone-root", null, Matrix4x4.Identity, Matrix4x4.Identity) { Childs = [child] };

            return new Skeleton("armature", root);
        }
        /// <summary>
        /// Builds a submesh with the specified material name
        /// </summary>
        private static SubMeshContent BuildSubMesh(string materialName)
        {
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var sub = new SubMeshContent(Topology.TriangleList, materialName, false, false, Matrix4x4.Identity);
            sub.SetVertices(VertexData.FromDescriptor(desc));
            sub.SetIndices(desc.Indices);

            return sub;
        }

        /// <summary>
        /// Generating from an explicit index list and material list must keep both
        /// </summary>
        [TestMethod()]
        public void GenerateTriangleList_ShouldUseTheIndicesAndMaterialList()
        {
            // Arrange
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var vertices = VertexData.FromDescriptor(desc);

            // Act
            var withMaterial = ContentData.GenerateTriangleList(vertices, desc.Indices, MaterialBlinnPhongContent.Default);
            var withoutMaterials = ContentData.GenerateTriangleList(vertices, desc.Indices, []);

            // Assert
            Assert.IsTrue(withMaterial.ContainsMaterialContent(ContentData.DefaultMaterial), "The given material must be added");
            Assert.IsTrue(withMaterial.ContainsGeometryContent(ContentData.StaticMesh), "The generated mesh must be registered");
            Assert.IsTrue(withoutMaterials.GetGeometryContent(ContentData.StaticMesh).ContainsKey(ContentData.NoMaterial), "Without materials the submesh must use the unspecified material");
        }

        /// <summary>
        /// Generating from a geometry descriptor must convert the vertices and keep the indices
        /// </summary>
        [TestMethod()]
        public void GenerateTriangleList_FromGeometry_ShouldConvertTheDescriptor()
        {
            // Arrange
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));

            // Act
            var single = ContentData.GenerateTriangleList(desc, MaterialBlinnPhongContent.Default);
            var multiple = ContentData.GenerateTriangleList(desc, [MaterialBlinnPhongContent.Default, MaterialBlinnPhongContent.Default]);

            // Assert
            Assert.IsTrue(single.ContainsMaterialContent(ContentData.DefaultMaterial), "The single material overload must add the material");
            Assert.IsTrue(multiple.ContainsMaterialContent($"{ContentData.DefaultMaterial}_1"), "The material list overload must index the extra materials");
            Assert.IsNotEmpty(single.GetTriangles(), "The generated content must expose triangles");
        }

        /// <summary>
        /// Importing a material texture must assign a generated image name
        /// </summary>
        [TestMethod()]
        public void GenerateTriangleList_TexturedMaterial_ShouldImportTextures()
        {
            // Arrange
            var desc = GeometryUtil.CreateBox(Topology.TriangleList, new BoundingBox(Vector3.One * -0.5f, Vector3.One * 0.5f));
            var material = new MaterialBlinnPhongContent { DiffuseTexture = @"Resources\Font.png" };

            // Act
            var data = ContentData.GenerateTriangleList(VertexData.FromDescriptor(desc), desc.Indices, material);
            var stored = data.GetMaterialContent(ContentData.DefaultMaterial);

            // Assert
            Assert.IsTrue(data.ContainsTextureContent(stored.DiffuseTexture), "The texture must be imported into the content");
            Assert.AreNotEqual(@"Resources\Font.png", stored.DiffuseTexture, "The texture path must be replaced by its content name");
            Assert.AreEqual(ContentData.DefaultMaterial, data.GetGeometryContent(ContentData.StaticMesh).Values.First().Material, "The submesh must reference the default material");
        }

        /// <summary>
        /// Animation content must be filtered by the joints available in the skeleton
        /// </summary>
        [TestMethod()]
        public void AddAnimationContent_ShouldFilterBySkeletonJoints()
        {
            // Arrange
            var data = new ContentData();
            data.AddSkinningContent("armature", new SkinningContent { Skeleton = BuildSkeleton() });

            // Act
            data.AddAnimationContent("walk", [
                new AnimationContent { JointName = "root", Keyframes = [new Keyframe { Time = 0f, Transform = Matrix4x4.Identity }] },
                new AnimationContent { JointName = "not-a-joint", Keyframes = [new Keyframe { Time = 0f, Transform = Matrix4x4.Identity }] },
            ]);

            // Assert
            Assert.HasCount(1, Animations(data)["walk"], "Only the animation with skeleton joint data must be kept");
            data.AddAnimationContent("empty", null);
            Assert.IsFalse(Animations(data).ContainsKey("empty"), "A null animation list must be discarded");
        }

        /// <summary>
        /// An animation library must add every contained animation
        /// </summary>
        [TestMethod()]
        public void AddAnimationContent_Library_ShouldAddEveryAnimation()
        {
            // Arrange
            var data = new ContentData();
            var library = new AnimationLibContentData();
            library.AddAnimation(new Dictionary<string, IEnumerable<AnimationContent>> { { "walk", [new AnimationContent { JointName = "root" }] } });
            library.AddAnimation(new Dictionary<string, IEnumerable<AnimationContent>> { { "run", [new AnimationContent { JointName = "child" }] } });

            // Act
            data.AddAnimationContent(library);
            data.AddAnimationContent((AnimationLibContentData)null);

            // Assert
            Assert.HasCount(2, Animations(data), "Every library animation must be added");
            Assert.IsTrue(Animations(data).ContainsKey("walk"), "The walk animation must be stored");
            Assert.IsTrue(Animations(data).ContainsKey("run"), "The run animation must be stored");
        }

        /// <summary>
        /// Optimizing must group the submeshes sharing a material
        /// </summary>
        [TestMethod()]
        public void Optimize_ShouldGroupSubMeshesByMaterial()
        {
            // Arrange
            var data = new ContentData();
            data.AddMaterialContent("shared", MaterialBlinnPhongContent.Default);
            data.AddGeometryContent("a-mesh", new Dictionary<string, SubMeshContent> { { "shared", BuildSubMesh("shared") } });
            data.AddGeometryContent("b-mesh", new Dictionary<string, SubMeshContent> { { "shared", BuildSubMesh("shared") } });

            // Act
            data.Optimize();

            // Assert
            Assert.HasCount(1, data.GetGeometryContent(), "The submeshes sharing a material must be merged");
            Assert.StartsWith("opt_0.", data.GetGeometryContent().First().Name, "The merged mesh must use the optimized name");
            Assert.IsNotEmpty(data.GetTriangles(), "The merged mesh must keep its triangles");
        }

        /// <summary>
        /// Creating the skinning data must build the joint animations from the skeleton
        /// </summary>
        [TestMethod()]
        public void CreateSkinningData_ShouldBuildTheSkinningData()
        {
            // Arrange
            var data = new ContentData();
            Assert.IsNull(data.CreateSkinningData(), "Without skinning content there is no skinning data");

            data.AddSkinningContent("armature", new SkinningContent { Skeleton = BuildSkeleton(), Controllers = ["ctrl"] });
            data.AddControllerContent("ctrl", new ControllerContent
            {
                Skin = "cube-mesh",
                Armature = "armature",
                InverseBindMatrix = new() { ["bone-root"] = Matrix4x4.Identity },
            });
            data.AddAnimationContent("walk", [new AnimationContent { JointName = "root", Keyframes = [new Keyframe { Time = 0f, Transform = Matrix4x4.Identity }] }]);

            // Act
            var skinning = data.CreateSkinningData();

            // Assert
            Assert.IsNotNull(skinning, "The skinning data must be created");
            Assert.HasCount(2, skinning.GetPoseBase(), "The skinning data must carry one pose per skeleton joint");
            Assert.AreEqual(0, skinning.GetClipIndex(SkinningData.DefaultClip), "Without an animation definition the default clip must exist");
        }

        /// <summary>
        /// Filtering by armature must copy the controllers, skinning, geometry and animations
        /// </summary>
        [TestMethod()]
        public void FilterByArmature_ShouldCopyTheArmatureContent()
        {
            // Arrange
            var data = new ContentData();
            data.AddSkinningContent("armature", new SkinningContent { Skeleton = BuildSkeleton(), Controllers = ["ctrl"] });
            data.AddControllerContent("ctrl", new ControllerContent { Skin = "cube-mesh", Armature = "armature" });
            data.AddGeometryContent("cube-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildSubMesh(ContentData.NoMaterial) } });
            data.AddAnimationContent("root_pose_matrix", [new AnimationContent { JointName = "root", Keyframes = [new Keyframe { Time = 0f, Transform = Matrix4x4.Identity }] }]);
            data.SetAnimationDefinition(new AnimationFile());

            // Act
            bool matched = data.FilterByArmature("armature", out ContentData filtered);

            // Assert
            Assert.IsTrue(matched, "A known armature must match");
            Assert.IsTrue(filtered.ContainsSkinningContent("armature"), "The skinning must be copied");
            Assert.IsTrue(filtered.ContainsControllerContent("ctrl"), "The controller must be copied");
            Assert.IsTrue(filtered.ContainsGeometryContent("cube-mesh"), "The skinned geometry must be copied");
            Assert.IsTrue(filtered.ContainsMaterialContent(ContentData.NoMaterial), "The submesh material must be copied");
            Assert.IsFalse(data.FilterByArmature(" ", out _), "A blank armature must not match");
            Assert.IsFalse(data.FilterByArmature("unknown", out _), "An unknown armature must not match");
        }

        /// <summary>
        /// Filtering by a controller mask must copy the controller, its skin and its lights
        /// </summary>
        [TestMethod()]
        public void FilterMask_ByController_ShouldCopyTheControllerAndLights()
        {
            // Arrange
            var data = new ContentData();
            data.AddSkinningContent("armature", new SkinningContent { Skeleton = BuildSkeleton(), Controllers = ["cube-skin"] });
            data.AddControllerContent("cube-skin", new ControllerContent { Skin = "cube-mesh", Armature = "armature" });
            data.AddGeometryContent("cube-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildSubMesh(ContentData.NoMaterial) } });
            data.AddLightContent("cube-light", new LightContent { LightType = LightContentTypes.Point, Color = Color3.White });

            // Act
            var filtered = data.FilterMask("cube");

            // Assert
            Assert.IsNotNull(filtered, "A controller mask must produce content");
            Assert.IsTrue(filtered.ContainsControllerContent("cube-skin"), "The controller must be copied");
            Assert.IsTrue(filtered.ContainsSkinningContent("armature"), "The controller armature must be copied");
            Assert.HasCount(1, filtered.CreateLights(), "The matching light must be copied");
            Assert.IsNull(data.FilterMask([" "]), "A blank mask list must return null");
        }

        /// <summary>
        /// Adding content by a blank name must be discarded and a repeated name must replace the entry
        /// </summary>
        [TestMethod()]
        public void AddContent_ShouldValidateTheNameAndReplaceRepeatedEntries()
        {
            // Arrange
            var data = new ContentData();

            // Act
            data.AddGeometryContent(" ", []);
            data.AddSkinningContent(" ", new SkinningContent());
            data.AddControllerContent(" ", new ControllerContent());
            data.AddLightContent(" ", new LightContent());

            Assert.IsFalse(data.ContainsGeometryContent(" "), "A blank geometry name must be discarded");
            Assert.IsFalse(data.ContainsSkinningContent(" "), "A blank skinning name must be discarded");
            Assert.IsFalse(data.ContainsControllerContent(" "), "A blank controller name must be discarded");
            Assert.IsNull(data.GetLightContent(" "), "A blank light id must return null");

            var first = new SkinningContent { Skeleton = BuildSkeleton() };
            var second = new SkinningContent { Skeleton = BuildSkeleton() };
            data.AddSkinningContent("armature", first);
            data.AddSkinningContent("armature", second);

            Assert.AreSame(second, data.GetSkinningContent("armature"), "A repeated skinning name must replace the content");
        }

        /// <summary>
        /// The dictionary overloads must add every contained entry
        /// </summary>
        [TestMethod()]
        public void AddContentDictionary_ShouldAddEveryEntry()
        {
            // Arrange
            var data = new ContentData();

            // Act
            data.AddGeometryContent(new Dictionary<string, Dictionary<string, SubMeshContent>> {
                { "cube-mesh", new Dictionary<string, SubMeshContent> { { ContentData.NoMaterial, BuildSubMesh(ContentData.NoMaterial) } } },
            });
            data.AddSkinningContent(new Dictionary<string, SkinningContent> {
                { "armature", new SkinningContent { Skeleton = BuildSkeleton() } },
            });
            data.AddControllerContent(new Dictionary<string, ControllerContent> {
                { "ctrl", new ControllerContent { Skin = "cube-mesh", Armature = "armature" } },
            });

            // Assert
            Assert.IsTrue(data.ContainsGeometryContent("cube-mesh"), "The geometry dictionary entry must be added");
            Assert.IsTrue(data.ContainsSkinningContent("armature"), "The skinning dictionary entry must be added");
            Assert.IsTrue(data.ContainsControllerContent("ctrl"), "The controller dictionary entry must be added");
        }
    }
}