using Engine.Content.FmtCollada;
using Engine.Content.FmtCollada.FX;
using Engine.Content.FmtCollada.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Xml.Serialization;
using AnimationType = Engine.Content.FmtCollada.Animation;
using ImageType = Engine.Content.FmtCollada.Image;
using SceneType = Engine.Content.FmtCollada.Scene;

namespace Engine.Content.FmtColladaTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public class ColladaModelTests
    {
        private static Collada BuildModel()
        {
            return new Collada
            {
                Version = EnumVersions.v1_4_1,
                Asset = new Asset
                {
                    Title = "test asset",
                    Unit = new Unit { Name = "Meter", Meter = 1f },
                    UpAxis = EnumAxis.YUp,
                },
                Scene = new SceneType { InstanceVisualScene = new InstanceWithExtra { Url = "#scene1" } },
                LibraryVisualScenes =
                [
                    new VisualScene
                    {
                        Id = "scene1",
                        Nodes =
                        [
                            new Node
                            {
                                Id = "node1",
                                InstanceGeometry = [new InstanceGeometry { Url = "#geom1" }],
                            },
                        ],
                    },
                ],
                LibraryGeometries =
                [
                    new Geometry
                    {
                        Id = "geom1",
                        Mesh = new Mesh
                        {
                            Sources = [new Source { Id = "pos", FloatArray = new NamedFloatArray { Values = [0, 0, 0, 1, 0, 0] } }],
                            PolyList = [new PolyList { VCount = new BasicIntArray { Values = [3] }, P = new BasicIntArray { Values = [0, 1, 2] } }],
                        },
                    },
                ],
                LibraryEffects =
                [
                    new Effect
                    {
                        Id = "eff1",
                        ProfileCommon = new ProfileCommon
                        {
                            Technique = new TechniqueCommon
                            {
                                Blinn = new BlinnPhong { Emission = new VarColorOrTexture { Color = new BasicColor(1, 2, 3) } },
                            },
                        },
                    },
                ],
                LibraryMaterials = [new Material { Id = "mat1", InstanceEffect = new InstanceEffect { Url = "#eff1" } }],
                LibraryImages = [new ImageType { Id = "img1", InitFrom = "tank.bmp" }],
                LibraryAnimations =
                [
                    new AnimationType { Id = "anim1", Sources = [new Source { Id = "t", FloatArray = new NamedFloatArray { Values = [0, 1, 2] } }] },
                ],
            };
        }

        private static MemoryStream Serialize(Collada model)
        {
            var ser = new XmlSerializer(typeof(Collada), "http://www.collada.org/2005/11/COLLADASchema");
            var ms = new MemoryStream();
            using var sw = new StreamWriter(ms, new UTF8Encoding(false), leaveOpen: true);
            ser.Serialize(sw, model);
            sw.Flush();
            ms.Position = 0;
            return ms;
        }

        [TestMethod]
        public void RoundTrip_PreservesCoreFields()
        {
            var model = BuildModel();
            using var ms = Serialize(model);
            var loaded = Collada.Load(ms);

            Assert.AreEqual(EnumVersions.v1_4_1, loaded.Version);
            Assert.AreEqual("test asset", loaded.Asset.Title);
            Assert.AreEqual(EnumAxis.YUp, loaded.Asset.UpAxis);
            Assert.AreEqual("#scene1", loaded.Scene.InstanceVisualScene.Url);
        }

        [TestMethod]
        public void RoundTrip_PreservesGeometryAndEffect()
        {
            var model = BuildModel();
            using var ms = Serialize(model);
            var loaded = Collada.Load(ms);

            Assert.AreSequenceEqual([0, 1, 2], loaded.LibraryGeometries[0].Mesh.PolyList[0].P.Values);
            Assert.AreSequenceEqual([1, 2, 3], loaded.LibraryEffects[0].ProfileCommon.Technique.Blinn.Emission.Color.Values);
            Assert.AreEqual("#eff1", loaded.LibraryMaterials[0].InstanceEffect.Url);
            Assert.AreEqual("tank.bmp", loaded.LibraryImages[0].InitFrom);
            Assert.AreEqual("anim1", loaded.LibraryAnimations[0].Id);
        }

        [TestMethod]
        public void Load_InvalidContentThrowsContentColladaException()
        {
            var ms = new MemoryStream(Encoding.UTF8.GetBytes("<not collada>"));
            Assert.ThrowsExactly<ContentColladaException>(() => Collada.Load(ms));
        }

        [TestMethod]
        public void Node_ConvenienceFlags()
        {
            var node = new Node { Type = EnumNodeType.Joint, InstanceController = [new InstanceController { Skeleton = ["sk"] }], InstanceLight = [new InstanceWithExtra { Url = "#l" }] };
            Assert.IsTrue(node.IsArmature);
            Assert.IsTrue(node.IsLight);
            Assert.IsTrue(node.HasController);
            Assert.AreEqual("sk", node.SkeletonId);
        }
    }
}