using Engine.BuiltIn.Components.Models;
using Engine.Content.FmtCollada.Fmt;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.Content.FmtColladaTests
{
    [ExcludeFromCodeCoverage]
    [TestClass()]
    public class LoaderTests
    {
        public TestContext TestContext { get; set; }

        private const float tolerance = MathUtils.ZeroTolerance;

        private const string resourceTree = "Resources/Tree";
        private const string tree = "tree1.json";
        private const string treeBacked = "tree1_baked.json";
        private const string treeMeshName = "Tree_3-mesh";
        private const string treeBarkName = "Bark-material";
        private const string treeTreeName = "Tree-material";

        private const string resourceTank = "Resources/Tank";
        private const string tank = "Leopard.json";
        private const string tankBacked = "Leopard_backed.json";
        private const string tankBarrelPart = "Barrel-mesh";
        private const string tankTurretPart = "Turret-mesh";
        private const string tankHullPart = "Hull-mesh";

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            GameResourceManager.RegisterLoader<LoaderCollada>();
        }

        [TestInitialize]
        public void SetupTest()
        {
            Console.WriteLine($"TestContext.TestName='{TestContext.TestName}'");
        }

        public struct LoadWithPartsParams
        {
            public string TestCase { get; set; }
            public string Resource { get; set; }
            public string FileName { get; set; }
            public float[] P1 { get; set; }
            public float[] P2 { get; set; }
            public float[] P3 { get; set; }
        }

        public static IEnumerable<object[]> LoadWithPartsTestData
        {
            get
            {
                return
                [
                    [
                        new LoadWithPartsParams
                        {
                            TestCase = "Default",
                            Resource = resourceTank,
                            FileName = tank,
                            P1 = [0f, 0f, 0f],
                            P2 = [0.4481661f, 6.813155f, -0.2201393f],
                            P3 = [0, 0, -3.95312f],
                        }
                    ],
                    [
                        new LoadWithPartsParams
                        {
                            TestCase = "Backed",
                            Resource = resourceTank,
                            FileName = tankBacked,
                            P1 = [0f, 0f, 0f],
                            P2 = [0f, 0f, 0f],
                            P3 = [0f, 0f, 0f],
                        }
                    ],
                    [
                        new LoadWithPartsParams
                        {
                            TestCase = "DefaultNoKey",
                            Resource = resourceTank,
                            FileName = "Leopard_default.json",
                            P1 = [0f, 0f, 0f],
                            P2 = [0f, 0f, 0f],
                            P3 = [0f, 0f, 0f],
                        }
                    ]
                ];
            }
        }

        [TestMethod()]
        [DataRow(resourceTree, tree)]
        [DataRow(resourceTree, treeBacked)]
        public async Task LoadTest(string resource, string fileName)
        {
            var contentDesc = ContentDescription.FromFile(resource, fileName);

            var tDesc = new ModelInstancedDescription()
            {
                Content = contentDesc,
                Instances = 10,
                Optimize = true,
                PickingHull = PickingHullTypes.Hull,
                CastShadow = ShadowCastingAlgorihtms.Directional | ShadowCastingAlgorihtms.Spot,
                StartsVisible = false,
            };

            Mock<Scene> mockScene = new(null);
            mockScene.SetupAllProperties();

            ModelInstanced model = new(mockScene.Object, "Tets", "Test");
            await model.ReadAssets(tDesc);
            model[0].Manipulator.SetScaling(2);
            model[0].Manipulator.SetRotation(1, 0, 0);
            model[0].Manipulator.SetPosition(10, 10, 10);
            var sph = model[0].GetBoundingSphere(true);

            var content = await tDesc.Content.ReadContentData();
            var res = await content[0].CreateGeometry(true, true, null);
            var points1 = res[treeMeshName][treeBarkName].GetPoints();
            var points2 = res[treeMeshName][treeTreeName].GetPoints();
            List<Vector3> points = [.. points1, .. points2];
            var bounds = BoundingSphere.FromPoints([.. points.Distinct()]);
            bounds = BoundingSphere.Transform(bounds, Matrix4x4.Scaling(2) * Matrix4x4.RotationYawPitchRoll(1, 0, 0) * Matrix4x4.Translation(10, 10, 10));
            Assert.AreEqual(sph, bounds);
        }

        [TestMethod()]
        [DynamicData(nameof(LoadWithPartsTestData))]
        public async Task LoadWithPartsTest(LoadWithPartsParams param)
        {
            Vector3 tankHullPos = new(param.P1);
            Vector3 tankTurretPos = new(param.P2);
            Vector3 tankBarrelPos = new(param.P3);

            var tDesc = new ModelInstancedDescription()
            {
                Content = ContentDescription.FromFile(param.Resource, param.FileName),
                Instances = 1,
                Optimize = false,
                PickingHull = PickingHullTypes.Hull,
                CastShadow = ShadowCastingAlgorihtms.Directional | ShadowCastingAlgorihtms.Spot,
                StartsVisible = false,
                TransformNames = [tankBarrelPart, tankTurretPart, tankHullPart],
                TransformDependences = [1, 2, -1],
            };

            Mock<Scene> mockScene = new(null);
            mockScene.SetupAllProperties();

            ModelInstanced model = new(mockScene.Object, "Tets", "Test");
            await model.ReadAssets(tDesc);

            //Sets the transform of the current instance
            Matrix4x4 instanceTrn = Matrix4x4.Translation(Vector3.One);
            Matrix4x4 hullTrn = Matrix4x4.Identity;
            Matrix4x4 turretTrn = Matrix4x4.RotationQuaternion(Quaternion.RotationAxis(Vector3.Up, MathUtils.PiOver2));
            Matrix4x4 barrelTrn = Matrix4x4.RotationQuaternion(Quaternion.RotationAxis(Vector3.Left, MathUtils.PiOver4));

            model[0].Manipulator.SetTransform(instanceTrn);
            model[0].GetModelPartByName(tankHullPart).Manipulator.SetTransform(hullTrn);
            model[0].GetModelPartByName(tankTurretPart).Manipulator.SetTransform(turretTrn);
            model[0].GetModelPartByName(tankBarrelPart).Manipulator.SetTransform(barrelTrn);

            //Local - must return the local * parent local transform
            var trnLocalHull = model[0].GetLocalTransformByName(tankHullPart);
            var trnLocalTurret = model[0].GetLocalTransformByName(tankTurretPart);
            var trnLocalBarrel = model[0].GetLocalTransformByName(tankBarrelPart);
            var expectedHull = hullTrn * instanceTrn;
            var expectedTurret = turretTrn * expectedHull;
            var expectedBarrel = barrelTrn * expectedTurret;
            AssertMatrix.AreEqual(expectedHull, trnLocalHull, tolerance, $"{param.TestCase} => Local transform test hull failed");
            AssertMatrix.AreEqual(expectedTurret, trnLocalTurret, tolerance, $"{param.TestCase} => Local transform test turret failed");
            AssertMatrix.AreEqual(expectedBarrel, trnLocalBarrel, tolerance, $"{param.TestCase} => Local transform test barrel failed");

            //World - returns each part position, transformed with the specified instance transform
            var trnWorldHull = model[0].GetWorldTransformByName(tankHullPart);
            var trnWorldTurret = model[0].GetWorldTransformByName(tankTurretPart);
            var trnWorldBarrel = model[0].GetWorldTransformByName(tankBarrelPart);
            expectedHull = hullTrn * instanceTrn;
            expectedTurret = turretTrn * expectedHull;
            expectedBarrel = barrelTrn * expectedTurret;
            expectedHull *= Matrix4x4.Translation(tankHullPos);
            expectedTurret *= Matrix4x4.Translation(tankTurretPos);
            expectedBarrel *= Matrix4x4.Translation(tankBarrelPos);
            expectedHull = Matrix4x4.Translation(Vector3.Zero) * expectedHull;
            expectedTurret = Matrix4x4.Translation(tankHullPos) * expectedTurret;
            expectedBarrel = Matrix4x4.Translation(tankTurretPos) * expectedBarrel;
            AssertMatrix.AreEqual(expectedHull, trnWorldHull, tolerance, $"{param.TestCase} => World transform test hull failed");
            AssertMatrix.AreEqual(expectedTurret, trnWorldTurret, tolerance, $"{param.TestCase} => World transform test turret failed");
            AssertMatrix.AreEqual(expectedBarrel, trnWorldBarrel, tolerance, $"{param.TestCase} => World transform test barrel failed");

            //Part - returns each part transformed with the instance transform
            var trnPartHull = model[0].GetPartTransformByName(tankHullPart);
            var trnPartTurret = model[0].GetPartTransformByName(tankTurretPart);
            var trnPartBarrel = model[0].GetPartTransformByName(tankBarrelPart);
            expectedHull = Matrix4x4.Translation(-tankHullPos) * hullTrn * Matrix4x4.Translation(tankHullPos);
            expectedTurret = Matrix4x4.Translation(-tankTurretPos - tankHullPos) * turretTrn * Matrix4x4.Translation(tankTurretPos + tankHullPos);
            expectedBarrel = Matrix4x4.Translation(-tankBarrelPos - tankTurretPos - tankHullPos) * barrelTrn * Matrix4x4.Translation(tankBarrelPos + tankTurretPos + tankHullPos);
            expectedHull *= instanceTrn;
            expectedTurret *= expectedHull;
            expectedBarrel *= expectedTurret;
            AssertMatrix.AreEqual(expectedHull, trnPartHull, tolerance, $"{param.TestCase} => Part transform test hull failed");
            AssertMatrix.AreEqual(expectedTurret, trnPartTurret, tolerance, $"{param.TestCase} => Part transform test turret failed");
            AssertMatrix.AreEqual(expectedBarrel, trnPartBarrel, tolerance, $"{param.TestCase} => Part transform test barrel failed");

            //Pose - returns each part position
            var trnPoseHull = model[0].GetPoseTransformByName(tankHullPart);
            var trnPoseTurret = model[0].GetPoseTransformByName(tankTurretPart);
            var trnPoseBarrel = model[0].GetPoseTransformByName(tankBarrelPart);
            AssertMatrix.AreEqual(Matrix4x4.Translation(tankHullPos), trnPoseHull, tolerance, $"{param.TestCase} => Pose transform test hull failed");
            AssertMatrix.AreEqual(Matrix4x4.Translation(tankHullPos + tankTurretPos), trnPoseTurret, tolerance, $"{param.TestCase} => Pose transform test turret failed");
            AssertMatrix.AreEqual(Matrix4x4.Translation(tankHullPos + tankTurretPos + tankBarrelPos), trnPoseBarrel, tolerance, $"{param.TestCase} => Pose transform test barrel failed");
        }

        [TestMethod()]
        [DynamicData(nameof(LoadWithPartsTestData))]
        public async Task LoadModelWithPartsTest(LoadWithPartsParams param)
        {
            Vector3 tankHullPos = new(param.P1);
            Vector3 tankTurretPos = new(param.P2);
            Vector3 tankBarrelPos = new(param.P3);

            var tDesc = new ModelDescription()
            {
                Content = ContentDescription.FromFile(param.Resource, param.FileName),
                Optimize = false,
                CastShadow = ShadowCastingAlgorihtms.Directional | ShadowCastingAlgorihtms.Spot,
                StartsVisible = false,
                TransformNames = [tankBarrelPart, tankTurretPart, tankHullPart],
                TransformDependences = [1, 2, -1],
            };

            Mock<Scene> mockScene = new(null);
            mockScene.SetupAllProperties();

            Model model = new(mockScene.Object, "Tets", "Test");
            await model.ReadAssets(tDesc);

            //Sets the transform of the model and the part manipulators
            Matrix4x4 instanceTrn = Matrix4x4.Translation(Vector3.One);
            Matrix4x4 hullTrn = Matrix4x4.Identity;
            Matrix4x4 turretTrn = Matrix4x4.RotationQuaternion(Quaternion.RotationAxis(Vector3.Up, MathUtils.PiOver2));
            Matrix4x4 barrelTrn = Matrix4x4.RotationQuaternion(Quaternion.RotationAxis(Vector3.Left, MathUtils.PiOver4));

            model.Manipulator.SetTransform(instanceTrn);
            model.GetModelPartByName(tankHullPart).Manipulator.SetTransform(hullTrn);
            model.GetModelPartByName(tankTurretPart).Manipulator.SetTransform(turretTrn);
            model.GetModelPartByName(tankBarrelPart).Manipulator.SetTransform(barrelTrn);

            //Local - must return the local * parent local transform
            var trnLocalHull = model.GetLocalTransformByName(tankHullPart);
            var trnLocalTurret = model.GetLocalTransformByName(tankTurretPart);
            var trnLocalBarrel = model.GetLocalTransformByName(tankBarrelPart);
            var expectedHull = hullTrn * instanceTrn;
            var expectedTurret = turretTrn * expectedHull;
            var expectedBarrel = barrelTrn * expectedTurret;
            AssertMatrix.AreEqual(expectedHull, trnLocalHull, tolerance, $"{param.TestCase} => Model local transform test hull failed");
            AssertMatrix.AreEqual(expectedTurret, trnLocalTurret, tolerance, $"{param.TestCase} => Model local transform test turret failed");
            AssertMatrix.AreEqual(expectedBarrel, trnLocalBarrel, tolerance, $"{param.TestCase} => Model local transform test barrel failed");

            //World - returns each part position, transformed with the instance transform
            var trnWorldHull = model.GetWorldTransformByName(tankHullPart);
            var trnWorldTurret = model.GetWorldTransformByName(tankTurretPart);
            var trnWorldBarrel = model.GetWorldTransformByName(tankBarrelPart);
            expectedHull *= Matrix4x4.Translation(tankHullPos);
            expectedTurret *= Matrix4x4.Translation(tankTurretPos);
            expectedBarrel *= Matrix4x4.Translation(tankBarrelPos);
            expectedHull = Matrix4x4.Translation(Vector3.Zero) * expectedHull;
            expectedTurret = Matrix4x4.Translation(tankHullPos) * expectedTurret;
            expectedBarrel = Matrix4x4.Translation(tankTurretPos) * expectedBarrel;
            AssertMatrix.AreEqual(expectedHull, trnWorldHull, tolerance, $"{param.TestCase} => Model world transform test hull failed");
            AssertMatrix.AreEqual(expectedTurret, trnWorldTurret, tolerance, $"{param.TestCase} => Model world transform test turret failed");
            AssertMatrix.AreEqual(expectedBarrel, trnWorldBarrel, tolerance, $"{param.TestCase} => Model world transform test barrel failed");

            //Part - returns each part transformed with the instance transform, pivoting at the pose
            var trnPartHull = model.GetPartTransformByName(tankHullPart);
            var trnPartTurret = model.GetPartTransformByName(tankTurretPart);
            var trnPartBarrel = model.GetPartTransformByName(tankBarrelPart);
            expectedHull = Matrix4x4.Translation(-tankHullPos) * hullTrn * Matrix4x4.Translation(tankHullPos);
            expectedTurret = Matrix4x4.Translation(-tankTurretPos - tankHullPos) * turretTrn * Matrix4x4.Translation(tankTurretPos + tankHullPos);
            expectedBarrel = Matrix4x4.Translation(-tankBarrelPos - tankTurretPos - tankHullPos) * barrelTrn * Matrix4x4.Translation(tankBarrelPos + tankTurretPos + tankHullPos);
            expectedHull *= instanceTrn;
            expectedTurret *= expectedHull;
            expectedBarrel *= expectedTurret;
            AssertMatrix.AreEqual(expectedHull, trnPartHull, tolerance, $"{param.TestCase} => Model part transform test hull failed");
            AssertMatrix.AreEqual(expectedTurret, trnPartTurret, tolerance, $"{param.TestCase} => Model part transform test turret failed");
            AssertMatrix.AreEqual(expectedBarrel, trnPartBarrel, tolerance, $"{param.TestCase} => Model part transform test barrel failed");

            //Pose - returns each part position
            var trnPoseHull = model.GetPoseTransformByName(tankHullPart);
            var trnPoseTurret = model.GetPoseTransformByName(tankTurretPart);
            var trnPoseBarrel = model.GetPoseTransformByName(tankBarrelPart);
            AssertMatrix.AreEqual(Matrix4x4.Translation(tankHullPos), trnPoseHull, tolerance, $"{param.TestCase} => Model pose transform test hull failed");
            AssertMatrix.AreEqual(Matrix4x4.Translation(tankHullPos + tankTurretPos), trnPoseTurret, tolerance, $"{param.TestCase} => Model pose transform test turret failed");
            AssertMatrix.AreEqual(Matrix4x4.Translation(tankHullPos + tankTurretPos + tankBarrelPos), trnPoseBarrel, tolerance, $"{param.TestCase} => Model pose transform test barrel failed");
        }

        [TestMethod()]
        public async Task SetWorldTransform_ChangesPoseAndPivot()
        {
            var tDesc = new ModelInstancedDescription()
            {
                Content = ContentDescription.FromFile(resourceTank, tank),
                Instances = 1,
                Optimize = false,
                PickingHull = PickingHullTypes.Hull,
                CastShadow = ShadowCastingAlgorihtms.Directional | ShadowCastingAlgorihtms.Spot,
                StartsVisible = false,
                TransformNames = [tankBarrelPart, tankTurretPart, tankHullPart],
                TransformDependences = [1, 2, -1],
            };

            Mock<Scene> mockScene = new(null);
            mockScene.SetupAllProperties();

            ModelInstanced model = new(mockScene.Object, "Tets", "Test");
            await model.ReadAssets(tDesc);

            Matrix4x4 instanceTrn = Matrix4x4.Translation(Vector3.One);
            Matrix4x4 turretTrn = Matrix4x4.RotationQuaternion(Quaternion.RotationAxis(Vector3.Up, MathUtils.PiOver2));
            Matrix4x4 barrelTrn = Matrix4x4.RotationQuaternion(Quaternion.RotationAxis(Vector3.Left, MathUtils.PiOver4));

            model[0].Manipulator.SetTransform(instanceTrn);
            model[0].GetModelPartByName(tankTurretPart).Manipulator.SetTransform(turretTrn);
            model[0].GetModelPartByName(tankBarrelPart).Manipulator.SetTransform(barrelTrn);

            //Moving the part pose moves the pivot the part rotates around
            Vector3 newBarrelPose = new(1f, 2f, 3f);
            model[0].GetModelPartByName(tankBarrelPart).SetWorldTransform(Matrix4x4.Translation(newBarrelPose));

            AssertMatrix.AreEqual(Matrix4x4.Translation(newBarrelPose), model[0].GetPoseTransformByName(tankBarrelPart), tolerance, "Pose transform should follow SetWorldTransform");

            Vector3 turretPosePos = model[0].GetPoseTransformByName(tankTurretPart).TranslationVector;
            var expectedTurretPart = Matrix4x4.Translation(-turretPosePos) * turretTrn * Matrix4x4.Translation(turretPosePos) * instanceTrn;
            var expectedBarrelPart = Matrix4x4.Translation(-newBarrelPose) * barrelTrn * Matrix4x4.Translation(newBarrelPose) * expectedTurretPart;
            AssertMatrix.AreEqual(expectedBarrelPart, model[0].GetPartTransformByName(tankBarrelPart), tolerance, "Part transform should pivot at the new pose position");
        }
    }
}
