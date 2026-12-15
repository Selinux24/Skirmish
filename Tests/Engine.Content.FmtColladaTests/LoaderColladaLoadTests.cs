using Engine.Content.FmtCollada;
using Engine.Content.FmtCollada.Fmt;
using Engine.Content.Persistence;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading.Tasks;

namespace Engine.Content.FmtColladaTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public class LoaderColladaLoadTests
    {
        private const string resourceFolder = "Resources/Collada";
        private const string errorFolder = "Resources/Collada/Errors";

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            GameResourceManager.RegisterLoader<LoaderCollada>();
        }

        private static async Task<ContentData> LoadModel(string fileName)
        {
            var loader = new LoaderCollada();
            var contents = await loader.Load(resourceFolder, new ContentDataFile { ModelFileName = fileName });

            Assert.HasCount(1, contents);

            return contents[0];
        }

        [TestMethod]
        public async Task Load_Lights_ProcessesPointDirectionalAndSpot()
        {
            var data = await LoadModel("lights.dae");

            var point = data.GetLightContent("lightPoint");
            Assert.IsNotNull(point);
            Assert.AreEqual(LightContentTypes.Point, point.LightType);
            Assert.AreEqual("lightPoint", point.Name);
            Assert.AreEqual(1f, point.ConstantAttenuation);

            var directional = data.GetLightContent("lightDirectional");
            Assert.IsNotNull(directional);
            Assert.AreEqual(LightContentTypes.Directional, directional.LightType);

            var spot = data.GetLightContent("lightSpot");
            Assert.IsNotNull(spot);
            Assert.AreEqual(LightContentTypes.Spot, spot.LightType);
            Assert.AreEqual(0.5f, spot.LinearAttenuation);
            Assert.AreEqual(0.25f, spot.QuadraticAttenuation);
            Assert.AreEqual(45f, spot.FallOffAngle);
            Assert.AreEqual(2f, spot.FallOffExponent);
        }

        [TestMethod]
        public async Task Load_Images_CreatesTextureContent()
        {
            var data = await LoadModel("images.dae");

            Assert.HasCount(2, data.GetTextureContent());
            Assert.IsNotNull(data.GetTextureContent("img1"));
            Assert.IsNotNull(data.GetTextureContent("img2"));
        }

        [TestMethod]
        public async Task Load_Skin_ProcessesControllerAndSkinning()
        {
            var data = await LoadModel("skin.dae");

            var controller = data.GetControllerContent("skinctrl");
            Assert.IsNotNull(controller);
            Assert.AreEqual("skinmesh", controller.Skin);
            Assert.AreEqual("armature", controller.Armature);
            Assert.HasCount(2, controller.InverseBindMatrix);
            Assert.IsTrue(controller.InverseBindMatrix.ContainsKey("joint1"));
            Assert.IsTrue(controller.InverseBindMatrix.ContainsKey("joint2"));

            Assert.HasCount(2, controller.Weights);
            Assert.AreEqual(0, controller.Weights[0].VertexIndex);
            Assert.AreEqual("joint1", controller.Weights[0].Joint);
            Assert.AreEqual(1f, controller.Weights[0].WeightValue);
            Assert.AreEqual(1, controller.Weights[1].VertexIndex);
            Assert.AreEqual("joint2", controller.Weights[1].Joint);
            Assert.AreEqual(0.5f, controller.Weights[1].WeightValue);

            Assert.IsTrue(data.ContainsSkinningContent("armature"));

            var skinning = data.GetSkinningContent("armature");
            Assert.IsNotNull(skinning);
            Assert.HasCount(1, skinning.Controllers);
            Assert.AreEqual("skinctrl", skinning.Controllers[0]);
        }

        [TestMethod]
        public async Task Load_Geometries_ProcessesPolyListAndPolygons()
        {
            var data = await LoadModel("poly.dae");

            var polyList = data.GetGeometryContent("polygeom");
            Assert.IsTrue(polyList.ContainsKey("polymat"));

            var subMesh = polyList["polymat"];
            Assert.HasCount(7, subMesh.Vertices);
            Assert.AreSequenceEqual(new uint[] { 0, 2, 1, 3, 5, 4, 3, 6, 5 }, subMesh.Indices);
            Assert.IsTrue(subMesh.Textured);

            var polygons = data.GetGeometryContent("polygeom2");
            Assert.IsTrue(polygons.ContainsKey("polymat2"));

            var polySubMesh = polygons["polymat2"];
            Assert.AreEqual(Topology.TriangleList, polySubMesh.Topology);
            Assert.HasCount(6, polySubMesh.Vertices);
            Assert.IsEmpty(polySubMesh.Indices);
        }

        [TestMethod]
        public async Task Load_Materials_ProcessesBlinnAndLambert()
        {
            var data = await LoadModel("bump.dae");

            var blinnContent = data.GetMaterialContent("bumpmat");
            Assert.IsNotNull(blinnContent);
            var blinn = (MaterialBlinnPhongContent)blinnContent;
            Assert.AreEqual("diffuse.bmp", blinn.DiffuseTexture);
            Assert.AreEqual("normal.bmp", blinn.NormalMapTexture);
            Assert.AreEqual(16f, blinn.Shininess);

            var lambertContent = data.GetMaterialContent("lammat");
            Assert.IsNotNull(lambertContent);
            var lambert = (MaterialBlinnPhongContent)lambertContent;
            Assert.AreEqual(0.1f, lambert.EmissiveColor.Red);
            Assert.AreEqual(0.2f, lambert.EmissiveColor.Green);
            Assert.AreEqual(0.3f, lambert.EmissiveColor.Blue);
        }

        [TestMethod]
        public async Task Load_MissingModel_ThrowsFileNotFoundException()
        {
            var loader = new LoaderCollada();

            await Assert.ThrowsExactlyAsync<FileNotFoundException>(() =>
                loader.Load(resourceFolder, new ContentDataFile { ModelFileName = "missing.dae" }));
        }

        [TestMethod]
        [DataRow("spline.dae")]
        [DataRow("convex.dae")]
        [DataRow("lines.dae")]
        [DataRow("linestrips.dae")]
        [DataRow("trifans.dae")]
        [DataRow("tristrips.dae")]
        [DataRow("morph.dae")]
        [DataRow("cg.dae")]
        public async Task Load_UnsupportedGeometry_ThrowsNotImplementedException(string fileName)
        {
            var loader = new LoaderCollada();

            await Assert.ThrowsExactlyAsync<NotImplementedException>(() =>
                loader.Load(errorFolder, new ContentDataFile { ModelFileName = fileName }));
        }

        [TestMethod]
        public async Task Load_InvalidCollada_ThrowsContentColladaException()
        {
            var loader = new LoaderCollada();

            await Assert.ThrowsExactlyAsync<ContentColladaException>(() =>
                loader.Load(errorFolder, new ContentDataFile { ModelFileName = "invalid.dae" }));
        }
    }
}