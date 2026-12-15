using Engine.Mathematics;
using Engine.Modular;
using Engine.Modular.Persistence;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace Engine.ModularSceneryTests
{
    /// <summary>
    /// Unit tests for the modular scenery persistence types and logic-bearing POCOs
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneryPersistenceTests
    {
        const string DefaultPlanName = "default";

        static AssetReference MakeRef(string assetName, string id, AssetTypes type = AssetTypes.None, PathFindingModes pf = PathFindingModes.None)
        {
            return new AssetReference { AssetName = assetName, Id = id, Type = type, PathFinding = pf };
        }

        static ObjectReference MakeObj(string id, string assetName = null)
        {
            return new ObjectReference { Id = id, AssetName = assetName };
        }

        #region Level

        [TestMethod()]
        public void Level_FindAssetReference_MatchingIds_ReturnsReference()
        {
            var asset = new Asset
            {
                Name = "RoomA",
                References = [MakeRef("Floor", "floor1", AssetTypes.Floor), MakeRef("Door", "door1", AssetTypes.Wall)],
            };
            var level = new Level { Name = "L", Map = [MakeRef("RoomA", "room1")] };

            var res = level.FindAssetReference([asset], "room1", "door1");

            Assert.IsNotNull(res);
            Assert.AreEqual("door1", res.Id);
            Assert.AreEqual("Door", res.AssetName);
        }

        [TestMethod()]
        public void Level_FindAssetReference_NoMatch_ReturnsNull()
        {
            var asset = new Asset { Name = "RoomA", References = [MakeRef("Floor", "floor1")] };
            var level = new Level { Name = "L", Map = [MakeRef("RoomA", "room1")] };

            Assert.IsNull(level.FindAssetReference([asset], "other", "floor1"));
            Assert.IsNull(level.FindAssetReference([], "room1", "floor1"));
        }

        [TestMethod()]
        public void Level_GetMapInstanceIndex_Matches_ReturnsIndex()
        {
            var asset = new Asset
            {
                Name = "RoomA",
                References = [MakeRef("Floor", "floor1", AssetTypes.Floor), MakeRef("Floor", "floor2"), MakeRef("Door", "door1")],
            };
            var level = new Level { Name = "L", Map = [MakeRef("RoomA", "room1")] };

            Assert.AreEqual(1, level.GetMapInstanceIndex([asset], "Floor", "room1", "floor2"));
            Assert.AreEqual(-1, level.GetMapInstanceIndex([asset], "Floor", "room1", "missing"));
            Assert.AreEqual(-1, level.GetMapInstanceIndex([], "Floor", "room1", "floor1"));
        }

        [TestMethod()]
        public void Level_GetObjectInstanceIndex_Matches_ReturnsIndex()
        {
            var level = new Level
            {
                Name = "L",
                Objects = [MakeObj("c1", "Dn_Crate"), MakeObj(null), MakeObj("c2", "Dn_Crate")],
            };

            Assert.AreEqual(0, level.GetObjectInstanceIndex("Dn_Crate", "c1"));
            Assert.AreEqual(1, level.GetObjectInstanceIndex("Dn_Crate", "c2"));
            Assert.AreEqual(-1, level.GetObjectInstanceIndex("Dn_Crate", "zz"));
            Assert.AreEqual(-1, level.GetObjectInstanceIndex("Dn_Other", "c1"));
        }

        [TestMethod()]
        public void Level_GetMapInstanceCounters_CountsAndAccumulates()
        {
            var assetA = new Asset
            {
                Name = "RoomA",
                References = [
                    MakeRef("Floor", "f1", AssetTypes.Floor, PathFindingModes.Coarse),
                    MakeRef("Floor", "f2", AssetTypes.Floor),
                    MakeRef("Door", "d1", AssetTypes.Wall),
                ],
            };
            var assetB = new Asset { Name = "RoomB", References = [MakeRef("Floor", "f3")] };
            var level = new Level
            {
                Name = "L",
                Map = [MakeRef("RoomA", "r1"), MakeRef("RoomB", "r2"), MakeRef("Ghost", "r3")],
            };

            var counters = level.GetMapInstanceCounters([assetA, assetB]);

            Assert.HasCount(2, counters);
            Assert.AreEqual(3, counters["Floor"].Count);
            Assert.AreEqual(PathFindingModes.Coarse, counters["Floor"].PathFinding);
            Assert.AreEqual(1, counters["Door"].Count);
        }

        [TestMethod()]
        public void Level_GetObjectsInstanceCounters_SkipsEmptyAssetNames()
        {
            var level = new Level
            {
                Name = "L",
                Objects = [MakeObj("c1", "Dn_Crate"), MakeObj("c2", "Dn_Crate"), MakeObj(null), MakeObj("t1", "Dn_Torch")],
            };

            var counters = level.GetObjectsInstanceCounters();

            Assert.HasCount(2, counters);
            Assert.AreEqual(2, counters["Dn_Crate"].Count);
            Assert.AreEqual(1, counters["Dn_Torch"].Count);
        }

        [TestMethod()]
        public void Level_PopulateObjectIds_FillsEmptyIds()
        {
            var level = new Level { Name = "L", Objects = [MakeObj("keep", "Dn_Crate"), MakeObj(null)] };

            level.PopulateObjectIds();

            Assert.AreEqual("keep", level.Objects[0].Id);
            Assert.StartsWith("__objauto__", level.Objects[1].Id);
        }

        [TestMethod()]
        public void Level_PopulateObjectIds_NoObjects_DoesNotThrow()
        {
            var level = new Level { Name = "L", Objects = null };

            level.PopulateObjectIds();

            Assert.IsNull(level.Objects);
        }

        [TestMethod()]
        public void Level_ToString_ContainsSummary()
        {
            var level = new Level
            {
                Name = "Lvl1",
                Map = [MakeRef("RoomA", "r1")],
                Objects = [MakeObj("c1", "Dn_Crate")],
            };

            Assert.Contains("Lvl1", level.ToString());
            Assert.Contains("1 rooms", level.ToString());
            Assert.Contains("1 items", level.ToString());
        }

        #endregion

        #region ObjectReference

        [TestMethod()]
        public void ObjectReference_GetAnimations_Empty_ReturnsEmpty()
        {
            Assert.IsEmpty(new ObjectReference().GetAnimations());
            Assert.IsEmpty(new ObjectReference { AnimationPlans = null }.GetAnimations());
        }

        [TestMethod()]
        public void ObjectReference_GetAnimations_BuildsPlans()
        {
            var obj = new ObjectReference
            {
                AnimationPlans =
                [
                    new ObjectAnimationPlan
                    {
                        Name = "pull",
                        Default = true,
                        Paths = [new ObjectAnimationPath { Name = "pull" }],
                    },
                    new ObjectAnimationPlan { Name = "push", Paths = [] },
                ],
            };

            var animations = obj.GetAnimations();

            Assert.HasCount(2, animations);
            Assert.AreEqual("pull", animations[0].Name);
            Assert.AreEqual("push", animations[1].Name);
        }

        [TestMethod()]
        public void ObjectReference_GetDefaultAnimationPlanName_ResolvesDefault()
        {
            Assert.AreEqual(DefaultPlanName, new ObjectReference().GetDefaultAnimationPlanName());
            Assert.AreEqual(DefaultPlanName, new ObjectReference { AnimationPlans = null }.GetDefaultAnimationPlanName());

            var obj = new ObjectReference
            {
                AnimationPlans =
                [
                    new ObjectAnimationPlan { Name = "a" },
                    new ObjectAnimationPlan { Name = "b", Default = true },
                ],
            };

            Assert.AreEqual("b", obj.GetDefaultAnimationPlanName());
        }

        [TestMethod()]
        public void ObjectReference_GetTriggers_Empty_ReturnsEmpty()
        {
            Assert.IsEmpty(new ObjectReference().GetTriggers());
            Assert.IsEmpty(new ObjectReference { Actions = null }.GetTriggers());
        }

        [TestMethod()]
        public void ObjectReference_GetTriggers_MapsActions()
        {
            var obj = new ObjectReference
            {
                Actions =
                [
                    new ObjectAction
                    {
                        Name = "pull",
                        StateFrom = "up",
                        StateTo = "down",
                        AnimationPlan = "pull",
                        Items = [new ObjectActionItem { Id = "jail", Action = "open" }],
                    },
                    new ObjectAction { Name = "push", Items = [] },
                ],
            };

            var triggers = obj.GetTriggers();

            Assert.HasCount(2, triggers);
            Assert.AreEqual("pull", triggers[0].Name);
            Assert.AreEqual("up", triggers[0].StateFrom);
            Assert.AreEqual("down", triggers[0].StateTo);
            Assert.HasCount(1, triggers[0].Actions);
            Assert.AreEqual("jail", triggers[0].Actions[0].Id);
            Assert.IsEmpty(triggers[1].Actions);
        }

        [TestMethod()]
        public void ObjectReference_ToString_ContainsFields()
        {
            var obj = new ObjectReference { Id = "door_trigger_1", AssetName = "Dn_Anim_Ladder", LevelAssetId = "lv", MapAssetId = "mp" };

            Assert.Contains("door_trigger_1", obj.ToString());
            Assert.Contains("Dn_Anim_Ladder", obj.ToString());
        }

        #endregion

        #region Asset and AssetReference

        [TestMethod()]
        public void Asset_GetInstanceTransforms_Empty_ReturnsEmpty()
        {
            Assert.IsEmpty(new Asset().GetInstanceTransforms());
        }

        [TestMethod()]
        public void Asset_GetInstanceTransforms_GroupsByAssetName()
        {
            var asset = new Asset
            {
                Name = "RoomA",
                References =
                [
                    MakeRef("Floor", "f1", AssetTypes.Floor),
                    new AssetReference { AssetName = "Floor", Id = "f2", Position = new Vector3(1.0f, 2.0f, 3.0f) },
                    MakeRef("Door", "d1", AssetTypes.Wall),
                ],
            };

            var transforms = asset.GetInstanceTransforms();

            Assert.HasCount(2, transforms);
            Assert.HasCount(2, transforms["Floor"]);
            Assert.HasCount(1, transforms["Door"]);
            Assert.AreNotEqual(transforms["Floor"][0], transforms["Floor"][1]);
        }

        [TestMethod()]
        public void Asset_ToString_ContainsSummary()
        {
            var asset = new Asset
            {
                Name = "Corridor1",
                References = [MakeRef("Dn_Floor_1", "f1")],
                Connections = [new AssetConnection { Type = AssetConnectionTypes.Open }],
            };

            Assert.Contains("Corridor1", asset.ToString());
            Assert.Contains("1 parts", asset.ToString());
            Assert.Contains("1 connections", asset.ToString());
        }

        [TestMethod()]
        public void AssetReference_GetTransform_DefaultIsIdentity()
        {
            var trn = new AssetReference().GetTransform();

            Assert.AreEqual(Matrix4x4.Identity.M11, trn.M11);
            Assert.AreEqual(Matrix4x4.Identity.M44, trn.M44);
        }

        [TestMethod()]
        public void AssetReference_ToString_ContainsFields()
        {
            var res = new AssetReference { Id = "door", AssetName = "Dn_Anim_Door", PathFinding = PathFindingModes.Hull };

            Assert.Contains("door", res.ToString());
            Assert.Contains("Hull", res.ToString());
        }

        [TestMethod()]
        public void AssetConnection_ToString_ContainsFields()
        {
            var con = new AssetConnection { Type = AssetConnectionTypes.Open, Position = new Vector3(1.0f, 2.0f, 3.0f) };

            Assert.Contains("Open", con.ToString());
            Assert.Contains("Position", con.ToString());
        }

        #endregion

        #region Item types

        [TestMethod()]
        public void Item_ToString_Nulls_AreSafe()
        {
            var item = new Item(null, null, null, "up");

            Assert.IsNull(item.Object);
            Assert.IsNull(item.Instance);
            Assert.AreEqual("up", item.CurrentState);
            Assert.Contains("up", item.ToString());
        }

        [TestMethod()]
        public void ItemTrigger_ToString_ContainsFields()
        {
            var trigger = new ItemTrigger
            {
                Name = "pull",
                StateFrom = "up",
                StateTo = "down",
                AnimationPlan = "pull",
                Actions = [new ItemAction { Id = "jail_door", Action = "open" }],
            };

            Assert.Contains("pull", trigger.ToString());
            Assert.Contains("1 actions", trigger.ToString());
        }

        [TestMethod()]
        public void ItemAction_ToString_ContainsFields()
        {
            Assert.Contains("jail_door => open", new ItemAction { Id = "jail_door", Action = "open" }.ToString());
        }

        [TestMethod()]
        public void InstanceInfo_StoresCountAndPathFinding()
        {
            var info = new InstanceInfo { Count = 4, PathFinding = PathFindingModes.Geometry };

            Assert.AreEqual(4, info.Count);
            Assert.AreEqual(PathFindingModes.Geometry, info.PathFinding);
        }

        [TestMethod()]
        public void TriggerEventArgs_StoresTriggerItems()
        {
            var args = new TriggerEventArgs
            {
                StarterTrigger = new ItemTrigger { Name = "pull" },
                StarterItem = new Item(null, null, null, "up"),
                Items = [new Item(null, null, null, "down")],
            };

            Assert.AreEqual("pull", args.StarterTrigger.Name);
            Assert.HasCount(1, args.Items);
        }

        #endregion

        #region File loading

        [TestMethod()]
        public void AssetMap_FromFile_LoadsResourcesMap()
        {
            var map = AssetMap.FromFile("Resources", "AssetsMap.json");

            Assert.IsNotNull(map);
            Assert.IsNotEmpty(map.Assets);
            Assert.IsTrue(map.MaintainTextureDirection);
        }

        [TestMethod()]
        public void LevelMap_FromFile_LoadsResourcesLevels()
        {
            var map = LevelMap.FromFile("Resources", "Levels.json");

            Assert.IsNotNull(map);
            Assert.HasCount(3, map.Levels);
            Assert.HasCount(2, map.ParticleSystems);
        }

        #endregion
    }
}