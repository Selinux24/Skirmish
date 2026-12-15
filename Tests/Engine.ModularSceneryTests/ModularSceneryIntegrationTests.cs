using Engine.Content;
using Engine.Content.FmtCollada.Fmt;
using Engine.Content.FmtObj.Fmt;
using Engine.Mathematics;
using Engine.Modular;
using Engine.Modular.Persistence;
using Engine.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.ModularSceneryTests
{
    /// <summary>
    /// Integration tests for the modular scenery component using the engine game and scene
    /// </summary>
    /// <remarks>
    /// The game form runs on an STA thread that installs a windows synchronization context, so async
    /// continuations are posted to a message pump that never runs while the test blocks. All content
    /// loading is therefore executed on a thread pool task and awaited synchronously.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModularSceneryIntegrationTests
    {
        Game game;
        Scene scene;
        ModularScenery scenery;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            GameResourceManager.RegisterLoader<LoaderCollada>();
            GameResourceManager.RegisterLoader<LoaderObj>();
        }

        [TestInitialize]
        public void SetupTest()
        {
            WindowsExtensions.Startup();

            game = new Game("Unit testing game");
            scene = new Scene(game);
            scenery = new ModularScenery(scene, "scenery", "Scenery");
        }

        [TestCleanup]
        public void CleanupTest()
        {
            game?.Dispose();
            game = null;
        }

        void LoadResourcesScenery()
        {
            var desc = ModularSceneryDescription.FromFolder("Resources", "Assets.json", "AssetsMap.json", "Levels.json");

            Task.Run(async () => await scenery.ReadAssets(desc), TestContext.CancellationToken).GetAwaiter().GetResult();
        }

        void LoadFirstLevel()
        {
            Task.Run(async () => await scenery.LoadFirstLevel(), TestContext.CancellationToken).GetAwaiter().GetResult();
        }

        void LoadLevel(string name)
        {
            Task.Run(async () => await scenery.LoadLevel(name), TestContext.CancellationToken).GetAwaiter().GetResult();
        }

        static ModularSceneryDescription MakeProgrammaticDescription(AssetMap assets = null, LevelMap levels = null)
        {
            return new ModularSceneryDescription
            {
                Content = ContentDescription.FromFile("Resources", "Assets.json"),
                AssetsConfiguration = assets ?? new AssetMap(),
                Levels = levels ?? new LevelMap(),
            };
        }

        static ObjectReference MakeTriggerObject(string id, string assetName, string stateFrom, string stateTo, params ObjectActionItem[] items)
        {
            return new ObjectReference
            {
                Id = id,
                AssetName = assetName,
                States = [new ObjectState { Name = stateFrom }, new ObjectState { Name = stateTo }],
                Actions =
                [
                    new ObjectAction
                    {
                        Name = "pull",
                        StateFrom = stateFrom,
                        StateTo = stateTo,
                        Items = items,
                    },
                ],
            };
        }

        [TestMethod()]
        public void ReadAssets_LoadsLevelMaps()
        {
            LoadResourcesScenery();

            Assert.IsNotNull(scenery.FirstLevel);
            Assert.AreEqual("Lvl1", scenery.FirstLevel.Name);
            Assert.IsNull(scenery.CurrentLevel);
        }

        [TestMethod()]
        public void LoadFirstLevel_LoadsLevel1Entities()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            Assert.IsNotNull(scenery.CurrentLevel);
            Assert.AreEqual("Lvl1", scenery.CurrentLevel.Name);

            Assert.IsNotNull(scenery.GetObjectById("door_trigger_1"));
            Assert.IsNotNull(scenery.GetObjectById("door_trigger_2"));
            Assert.IsNotNull(scenery.GetObjectById("jail_door"));

            Assert.IsGreaterThanOrEqualTo(10, scenery.GetObjectsByName("Dn_Torch").Length);

            Assert.HasCount(2, scenery.GetObjectsByType(ObjectTypes.Trigger));
            Assert.HasCount(1, scenery.GetObjectsByType(ObjectTypes.Door));
        }

        [TestMethod()]
        public void LoadLevel_SameLevelName_ReturnsWithoutReloading()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var current = scenery.CurrentLevel;

            LoadLevel("Lvl1");

            Assert.AreSame(current, scenery.CurrentLevel);
        }

        [TestMethod()]
        public void LoadLevel_UnknownName_DoesNotChangeLevel()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var current = scenery.CurrentLevel;

            LoadLevel("Nonexistent");

            Assert.AreSame(current, scenery.CurrentLevel);
        }

        [TestMethod()]
        public void LoadLevel_Level2_SwitchesLevel()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            LoadLevel("Lvl2");

            Assert.AreEqual("Lvl2", scenery.CurrentLevel.Name);
            Assert.IsNull(scenery.GetObjectById("door_trigger_1"));
            Assert.IsGreaterThanOrEqualTo(1, scenery.GetObjectsByName("Dn_Floor_Gap_1").Length);
        }

        [TestMethod()]
        public void GetObjectsInVolume_BoundingBoxFiltersAndSorts()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var bbox = new BoundingBox(new Vector3(15.0f, 0.0f, -16.5f), new Vector3(18.0f, 3.0f, -10.5f));

            var withSphere = scenery.GetObjectsInVolume(bbox, true, false);
            Assert.IsGreaterThanOrEqualTo(2, withSphere.Length);
            Assert.Contains(o => o.Object.Id == "door_trigger_1", withSphere);
            Assert.Contains(o => o.Object.Id == "door_trigger_2", withSphere);

            var withBoxes = scenery.GetObjectsInVolume(bbox, false, true);
            Assert.IsGreaterThanOrEqualTo(2, withBoxes.Length);
            Assert.AreEqual("door_trigger_1", withBoxes[0].Object.Id);

            var filtered = scenery.GetObjectsInVolume(bbox, ObjectTypes.Trigger, true, false);
            Assert.HasCount(2, filtered);
        }

        [TestMethod()]
        public void GetObjectsInVolume_BoundingSphereFilters()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var sphere = new BoundingSphere(new Vector3(16.5f, 1.75f, -14.0f), 3.5f);

            var withSphere = scenery.GetObjectsInVolume(sphere, true, false);
            Assert.IsGreaterThanOrEqualTo(2, withSphere.Length);

            var withBoxes = scenery.GetObjectsInVolume(sphere, false, false);
            Assert.IsGreaterThanOrEqualTo(2, withBoxes.Length);

            var filtered = scenery.GetObjectsInVolume(sphere, ObjectTypes.Trigger, true, true);
            Assert.HasCount(2, filtered);
        }

        [TestMethod()]
        public void GetObjectsInVolume_FrustumFromCamera()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var frustum = BoundingFrustum.FromCamera(
                new Vector3(16.5f, 1.75f, -20.0f),
                new Vector3(0.0f, 0.0f, 1.0f),
                new Vector3(0.0f, 1.0f, 0.0f),
                1.0f, 0.1f, 100.0f, 1.0f);

            var withSphere = scenery.GetObjectsInVolume(frustum, true, false);
            Assert.IsGreaterThanOrEqualTo(2, withSphere.Length);

            var filtered = scenery.GetObjectsInVolume(frustum, ObjectTypes.Trigger, false, false);
            Assert.HasCount(2, filtered);
        }

        [TestMethod()]
        public void GetBoundingSphereAndBoundingBox_CacheAndRefresh()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var sphere = scenery.GetBoundingSphere();
            Assert.IsGreaterThan(0.0f, sphere.Radius);

            var cachedSphere = scenery.GetBoundingSphere();
            Assert.AreEqual(sphere, cachedSphere);

            var refreshedSphere = scenery.GetBoundingSphere(true);
            Assert.IsGreaterThan(0.0f, refreshedSphere.Radius);

            var box = scenery.GetBoundingBox();
            Assert.IsGreaterThan(box.Minimum.X, box.Maximum.X);

            var cachedBox = scenery.GetBoundingBox();
            Assert.AreEqual(box, cachedBox);

            var refreshedBox = scenery.GetBoundingBox(true);
            Assert.IsGreaterThan(refreshedBox.Minimum.X, refreshedBox.Maximum.X);
        }

        [TestMethod()]
        public void GetGeometry_CachesTriangleList()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var triangles = scenery.GetGeometry(PickingMode.Picking);

            Assert.IsNotNull(triangles);

            var cached = scenery.GetGeometry(PickingMode.Picking);

            Assert.AreSame(triangles, cached);
        }

        [TestMethod()]
        public void GetTriggersByObject_FiltersByCurrentState()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var ladder = scenery.GetObjectById("door_trigger_1");

            Assert.IsNotNull(ladder);
            Assert.AreEqual("up", ladder.CurrentState);

            var triggers = scenery.GetTriggersByObject(ladder);

            Assert.HasCount(1, triggers);
            Assert.AreEqual("pull", triggers[0].Name);
            Assert.AreEqual("up", triggers[0].StateFrom);

            var rug = scenery.GetObjectsByName("Dn_Rug_2").First();
            Assert.IsEmpty(scenery.GetTriggersByObject(rug));
        }

        [TestMethod()]
        public void ExecuteTrigger_FiresStartEventAndPropagatesStates()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            var ladder = scenery.GetObjectById("door_trigger_1");
            var trigger = scenery.GetTriggersByObject(ladder).First();

            bool started = false;
            scenery.TriggerStart += (sender, args) =>
            {
                started = true;
                Assert.AreSame(ladder, args.StarterItem);
                Assert.AreEqual("pull", args.StarterTrigger.Name);
                Assert.IsGreaterThanOrEqualTo(2, args.Items.Length);
            };

            scenery.ExecuteTrigger(ladder, trigger);

            Assert.IsTrue(started);
            Assert.AreEqual("down", ladder.CurrentState);
            Assert.AreEqual("open", scenery.GetObjectById("jail_door").CurrentState);
            Assert.AreEqual("down", scenery.GetObjectById("door_trigger_2").CurrentState);

            scenery.Update(default);
        }

        [TestMethod()]
        public void Update_WithoutActiveCallbacks_DoesNotFireEnd()
        {
            LoadResourcesScenery();
            LoadFirstLevel();

            bool ended = false;
            scenery.TriggerEnd += (sender, args) => ended = true;

            scenery.Update(default);

            Assert.IsFalse(ended);
        }

        [TestMethod()]
        public void ProgrammaticTrigger_EndEventFiresAfterUpdate()
        {
            var levels = new LevelMap
            {
                Levels =
                [
                    new Level
                    {
                        Name = "TriggerLevel",
                        Objects =
                        [
                            MakeTriggerObject("t1", "Dn_Crate", "up", "down",
                                new ObjectActionItem { Id = "t2", Action = "pull" },
                                new ObjectActionItem { Id = "ghost", Action = "pull" }),
                            MakeTriggerObject("t2", "Dn_Crate", "up", "down",
                                new ObjectActionItem { Id = "t1", Action = "ghost" }),
                        ],
                    },
                ],
            };

            Task.Run(async () => await scenery.ReadAssets(MakeProgrammaticDescription(levels: levels)), TestContext.CancellationToken).GetAwaiter().GetResult();
            LoadFirstLevel();

            var t1 = scenery.GetObjectById("t1");
            var t2 = scenery.GetObjectById("t2");

            Assert.IsNotNull(t1);
            Assert.IsNotNull(t2);

            bool started = false;
            bool ended = false;
            scenery.TriggerStart += (sender, args) => started = true;
            scenery.TriggerEnd += (sender, args) =>
            {
                ended = true;
                Assert.HasCount(2, args.Items);
            };

            var trigger = scenery.GetTriggersByObject(t1).First();
            scenery.ExecuteTrigger(t1, trigger);

            Assert.IsTrue(started);
            Assert.IsFalse(ended);
            Assert.AreEqual("down", t1.CurrentState);
            Assert.AreEqual("down", t2.CurrentState);

            scenery.Update(default);

            Assert.IsTrue(ended);
        }

        [TestMethod()]
        public void ProgrammaticTrigger_StateMismatch_DoesNotPropagate()
        {
            var levels = new LevelMap
            {
                Levels = [new Level { Name = "TriggerLevel", Objects = [MakeTriggerObject("t1", "Dn_Crate", "up", "down")] }],
            };

            Task.Run(async () => await scenery.ReadAssets(MakeProgrammaticDescription(levels: levels)), TestContext.CancellationToken).GetAwaiter().GetResult();
            LoadFirstLevel();

            var t1 = scenery.GetObjectById("t1");

            var mismatched = new ItemTrigger { Name = "push", StateFrom = "down", StateTo = "up" };

            bool started = false;
            scenery.TriggerStart += (sender, args) =>
            {
                started = true;
                Assert.IsEmpty(args.Items);
            };

            scenery.ExecuteTrigger(t1, mismatched);

            Assert.IsTrue(started);
            Assert.AreEqual("up", t1.CurrentState);
        }

        [TestMethod()]
        public void LoadFirstLevel_AssetNotInMap_ThrowsEngineException()
        {
            var levels = new LevelMap
            {
                Levels = [new Level { Name = "BadLevel", Map = [new AssetReference { AssetName = "MissingAsset" }] }],
            };

            Task.Run(async () => await scenery.ReadAssets(MakeProgrammaticDescription(levels: levels)), TestContext.CancellationToken).GetAwaiter().GetResult();

            Assert.ThrowsExactly<EngineException>(() => LoadFirstLevel());
        }

        [TestMethod()]
        public void LoadFirstLevel_EmptyLevel_SucceedsWithDefaults()
        {
            var levels = new LevelMap { Levels = [new Level { Name = "EmptyLevel" }] };

            Task.Run(async () => await scenery.ReadAssets(MakeProgrammaticDescription(levels: levels)), TestContext.CancellationToken).GetAwaiter().GetResult();
            LoadFirstLevel();

            Assert.AreEqual("EmptyLevel", scenery.CurrentLevel.Name);
            Assert.IsNull(scenery.GetObjectById("any"));
            Assert.AreEqual(0, scenery.GetBoundingSphere().Radius);
            Assert.IsEmpty(scenery.GetGeometry(PickingMode.Picking));
        }

        [TestMethod()]
        public void LoadLevel_ObjectPathFindingVariants_Loads()
        {
            var levels = new LevelMap
            {
                Levels =
                [
                    new Level
                    {
                        Name = "PfObjects",
                        Objects =
                        [
                            new ObjectReference { Id = "o1", AssetName = "Dn_Crate", PathFinding = PathFindingModes.None },
                            new ObjectReference { Id = "o2", AssetName = "Dn_Barrel", PathFinding = PathFindingModes.Coarse },
                            new ObjectReference { Id = "o3", AssetName = "Dn_Chest_1", PathFinding = PathFindingModes.Hull },
                            new ObjectReference { Id = "o4", AssetName = "Dn_Rug_2", PathFinding = PathFindingModes.Geometry },
                        ],
                    },
                ],
            };

            Task.Run(async () => await scenery.ReadAssets(MakeProgrammaticDescription(levels: levels)), TestContext.CancellationToken).GetAwaiter().GetResult();
            LoadFirstLevel();

            Assert.HasCount(4, scenery.GetObjectsByType(ObjectTypes.Default));
        }

        [TestMethod()]
        public void LoadLevel_AssetPathFindingVariants_Loads()
        {
            var assets = new AssetMap
            {
                Assets =
                [
                    new Asset { Name = "PfFloor", References = [new AssetReference { AssetName = "Dn_Floor_1", Id = "f1", PathFinding = PathFindingModes.None }] },
                    new Asset { Name = "PfCeiling", References = [new AssetReference { AssetName = "Dn_Ceiling_1", Id = "c1", PathFinding = PathFindingModes.Coarse }] },
                    new Asset { Name = "PfWall", References = [new AssetReference { AssetName = "Dn_Wall_1", Id = "w1", PathFinding = PathFindingModes.Hull }] },
                    new Asset { Name = "PfStairs", References = [new AssetReference { AssetName = "Dn_Stairs_1", Id = "s1", PathFinding = PathFindingModes.Geometry }] },
                ],
            };
            var levels = new LevelMap
            {
                Levels =
                [
                    new Level
                    {
                        Name = "PfAssets",
                        Map =
                        [
                            new AssetReference { AssetName = "PfFloor" },
                            new AssetReference { AssetName = "PfCeiling" },
                            new AssetReference { AssetName = "PfWall" },
                            new AssetReference { AssetName = "PfStairs" },
                        ],
                    },
                ],
            };

            Task.Run(async () => await scenery.ReadAssets(MakeProgrammaticDescription(assets, levels)), TestContext.CancellationToken).GetAwaiter().GetResult();
            LoadFirstLevel();

            Assert.IsNotNull(scenery.GetBoundingSphere());
        }

        public TestContext TestContext { get; set; }
    }
}