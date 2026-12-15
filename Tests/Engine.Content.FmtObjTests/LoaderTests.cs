using Engine.Content.FmtObj.Fmt;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.Content.FmtObjTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class LoaderTests
    {
        private const string ResourcesFolder = "Resources";

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            Assert.IsTrue(GameResourceManager.RegisterLoader<LoaderObj>());
        }

        [TestMethod]
        public void GetExtensions_ReturnsObjExtension()
        {
            var loader = new LoaderObj();

            string[] extensions = loader.GetExtensions();

            Assert.HasCount(1, extensions);
            Assert.AreEqual(".obj", extensions[0]);
        }

        [TestMethod]
        public void GetLoaderDelegate_CreatesLoaderInstances()
        {
            var loader = new LoaderObj();

            var created = Assert.IsInstanceOfType<LoaderObj>(loader.GetLoaderDelegate()());

            Assert.IsNotNull(created);
        }

        [TestMethod]
        public void Locale_DefaultsToInvariantCulture()
        {
            Assert.AreEqual(CultureInfo.InvariantCulture, LoaderObj.Locale);
        }

        [TestMethod]
        public async Task Load_Cube_ImportsMaterialsMeshesAndTextures()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = "cube.obj" };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            Assert.HasCount(1, data);

            ContentData m = data[0];
            Assert.AreEqual("cube", m.Name);

            Assert.IsTrue(m.ContainsMaterialContent("mat_tex"));
            Assert.IsTrue(m.ContainsMaterialContent("mat_plain"));
            Assert.IsFalse(m.ContainsMaterialContent("mat_missing"));
            Assert.IsTrue(m.ContainsMaterialContent(ContentData.NoMaterial));

            Assert.HasCount(3, m.GetGeometryContent());

            var mesh1 = m.GetGeometryContent("Mesh1");
            Assert.HasCount(1, mesh1);
            Assert.IsTrue(mesh1.ContainsKey("mat_tex"));

            var texturedMesh = mesh1["mat_tex"];
            Assert.HasCount(6, texturedMesh.Vertices);
            Assert.HasCount(6, texturedMesh.Indices);
            Assert.IsTrue(texturedMesh.Textured);

            var mesh2 = m.GetGeometryContent("Mesh2");
            Assert.IsTrue(mesh2.ContainsKey("mat_plain"));

            var mesh3 = m.GetGeometryContent("Mesh3");
            Assert.IsTrue(mesh3.ContainsKey(ContentData.NoMaterial));

            var texMaterial = Assert.IsInstanceOfType<MaterialBlinnPhongContent>(
                m.GetMaterialContent().First(x => x.Name == "mat_tex").Content);
            Assert.AreEqual("missing_kd.bmp", texMaterial.DiffuseTexture);
            Assert.AreEqual("tex_ka.bmp", texMaterial.AmbientTexture);
            Assert.AreEqual("tex_ks.bmp", texMaterial.SpecularTexture);
            Assert.AreEqual("tex_bump.bmp", texMaterial.NormalMapTexture);
            Assert.IsTrue(texMaterial.IsTransparent);

            var plainMaterial = Assert.IsInstanceOfType<MaterialBlinnPhongContent>(
                m.GetMaterialContent().First(x => x.Name == "mat_plain").Content);
            Assert.IsNull(plainMaterial.DiffuseTexture);
            Assert.IsFalse(plainMaterial.IsTransparent);
        }

        [TestMethod]
        public async Task Load_MeshWithoutUsemtl_UsesNoMaterial()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = "plain.obj" };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            Assert.HasCount(1, data);

            var mesh = data[0].GetGeometryContent("Mesh1");
            Assert.HasCount(1, mesh);
            Assert.IsTrue(mesh.ContainsKey(ContentData.NoMaterial));
        }

        [TestMethod]
        public async Task Load_WithTransform_AppliesScalingAndTranslation()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile
            {
                ModelFileName = "plain.obj",
                Position = new Vector3(1f, 2f, 3f),
                Scale = new Vector3(2f, 2f, 2f),
            };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            var transform = content.GetTransform();
            var mesh = data[0].GetGeometryContent("Mesh1")[ContentData.NoMaterial];

            Assert.HasCount(3, mesh.Vertices);
            Assert.AreEqual(Vector3.TransformCoordinate(new Vector3(0f, 0f, 0f), transform), mesh.Vertices[0].Position);
            Assert.AreEqual(Vector3.TransformCoordinate(new Vector3(1f, 0f, 0f), transform), mesh.Vertices[1].Position);
            Assert.AreEqual(Vector3.TransformCoordinate(new Vector3(0f, 1f, 0f), transform), mesh.Vertices[2].Position);

            Assert.HasCount(3, mesh.Indices);
            Assert.AreEqual(0u, mesh.Indices[0]);
            Assert.AreEqual(2u, mesh.Indices[1]);
            Assert.AreEqual(1u, mesh.Indices[2]);
        }

        [TestMethod]
        public async Task Load_WithTransform_TransformsNormals()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile
            {
                ModelFileName = "normals.obj",
                Position = new Vector3(1f, 2f, 3f),
                Scale = new Vector3(2f, 2f, 2f),
            };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            var transform = content.GetTransform();
            var mesh = data[0].GetGeometryContent("Mesh1")[ContentData.NoMaterial];

            //The reader flips Z to left-handed, then the transform is applied
            Assert.AreEqual(Vector3.TransformNormal(new Vector3(0f, 0f, -1f), transform), mesh.Vertices[0].Normal);
            Assert.IsNull(mesh.Vertices[0].Texture);
        }

        [TestMethod]
        public async Task Load_NoFaces_ReturnsEmpty()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = "empty.obj" };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            Assert.IsEmpty(data);
        }

        [TestMethod]
        public async Task Load_MissingMaterialFile_AssignsNoMaterial()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = "nostd.obj" };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            Assert.HasCount(1, data);
            Assert.IsFalse(data[0].ContainsMaterialContent("matX"));
            Assert.IsTrue(data[0].ContainsMaterialContent(ContentData.NoMaterial));
            Assert.IsTrue(data[0].GetGeometryContent("Mesh1").ContainsKey(ContentData.NoMaterial));
        }

        [TestMethod]
        public async Task Load_MalformedVertexToken_Throws()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = "badfloat.obj" };

            await Assert.ThrowsExactlyAsync<FormatException>(() => loader.Load(ResourcesFolder, content));
        }

        [TestMethod]
        public async Task Load_MalformedColorToken_FallsBackToZero()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = "badcolor.obj" };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            Assert.HasCount(1, data);
            Assert.IsTrue(data[0].ContainsMaterialContent("matBad"));

            var mat = Assert.IsInstanceOfType<MaterialBlinnPhongContent>(
                data[0].GetMaterialContent().First(x => x.Name == "matBad").Content);
            Assert.AreEqual(new Color4(new Vector3(0f, 0f, 0f), 1f), mat.DiffuseColor);
        }

        [TestMethod]
        public async Task Load_BareMtllibDirective_IsIgnored()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = "baremtllib.obj" };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            Assert.HasCount(1, data);
            Assert.IsFalse(data[0].ContainsMaterialContent("matX"));
            Assert.IsTrue(data[0].ContainsMaterialContent(ContentData.NoMaterial));
            Assert.IsTrue(data[0].GetGeometryContent("Mesh1").ContainsKey(ContentData.NoMaterial));
        }

        [TestMethod]
        public async Task Load_FileNotFound_Throws()
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = "missing.obj" };

            await Assert.ThrowsExactlyAsync<FileNotFoundException>(() => loader.Load(ResourcesFolder, content));
        }

        [TestMethod]
        public void Save_TriangleList_WritesVerticesNormalsAndFaces()
        {
            string file = Path.Combine(Path.GetTempPath(), $"triangles_{Guid.NewGuid():N}.obj");

            try
            {
                Triangle[] triangles = [new Triangle(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f))];

                LoaderObj.Save(triangles, file);

                string[] lines = File.ReadAllLines(file);

                Assert.HasCount(7, lines);
                //The writer flips Z back to right-handed, so zero components become negative zero
                Assert.AreEqual("v 0.000000000 0.000000000 -0.000000000", lines[0]);
                Assert.AreEqual("v 1.000000000 0.000000000 -0.000000000", lines[1]);
                Assert.AreEqual("v 0.000000000 1.000000000 -0.000000000", lines[2]);

                var normal = Vector3.CalculateNormalLH(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f));
                Assert.AreEqual(string.Format(CultureInfo.InvariantCulture, "vn {0:0.000000000} {1:0.000000000} {2:0.000000000}", normal.X, normal.Y, -normal.Z), lines[3]);
                Assert.AreEqual("f 1//1 3//3 2//2", lines[6]);
            }
            finally
            {
                File.Delete(file);
            }
        }

        [TestMethod]
        public async Task Save_ContentData_WritesAllMeshes()
        {
            string[] lines = await SaveLoaded("cube.obj");

            Assert.HasCount(4, lines.Where(l => l.StartsWith("f ")));
            Assert.HasCount(12, lines.Where(l => l.StartsWith("v ")));
            Assert.HasCount(12, lines.Where(l => l.StartsWith("vt ")));
            Assert.HasCount(12, lines.Where(l => l.StartsWith("vn ")));
            Assert.AreEqual("f 1/1/1 3/3/3 2/2/2", lines[18]);
        }

        [TestMethod]
        public async Task Save_MeshWithoutUvsOrNormals_WritesPositionsAndTripleFaces()
        {
            string[] lines = await SaveLoaded("plain.obj");

            //Writer.WriteData always reports data presence, so faces use the v/vt/vn format
            Assert.HasCount(4, lines);
            Assert.AreEqual("f 1/1/1 3/3/3 2/2/2", lines[3]);
        }

        [TestMethod]
        public async Task Save_MeshWithNormalsOnly_WritesNormalsAndTripleFaces()
        {
            string[] lines = await SaveLoaded("normals.obj");

            Assert.HasCount(7, lines);
            Assert.AreEqual("f 1/1/1 3/3/3 2/2/2", lines[6]);
        }

        [TestMethod]
        public async Task Save_MeshWithUvsOnly_WritesUvsAndTripleFaces()
        {
            string[] lines = await SaveLoaded("uvs.obj");

            Assert.HasCount(7, lines);
            Assert.AreEqual("f 1/1/1 3/3/3 2/2/2", lines[6]);
        }

        private static async Task<string[]> SaveLoaded(string fileName)
        {
            var loader = new LoaderObj();
            var content = new ContentDataFile { ModelFileName = fileName };

            ContentData[] data = await loader.Load(ResourcesFolder, content);

            string file = Path.Combine(Path.GetTempPath(), $"mesh_{Guid.NewGuid():N}.obj");

            try
            {
                LoaderObj.Save(data, file);

                return File.ReadAllLines(file);
            }
            finally
            {
                File.Delete(file);
            }
        }
    }
}