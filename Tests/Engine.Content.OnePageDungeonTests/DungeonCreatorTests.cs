using Engine.Content.OnePageDungeon;
using Engine.Mathematics;
using Engine.Modular;
using Engine.Modular.Persistence;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Engine.Content.OnePageDungeonTests
{
    [TestClass]
    public sealed class DungeonCreatorTests
    {
        private const float Tolerance = 0.0001f;

        [TestMethod]
        public void CreateAssets_SingleChamber_CreatesFloorCeilingAndWallReferences()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = 0, Y = 0, W = 2, H = 2 }],
                Doors = [],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = CreateConfiguration();

            AssetMap map = DungeonCreator.CreateAssets(dungeon, configuration);

            Assert.IsTrue(map.MaintainTextureDirection);
            Assert.HasCount(1, map.Assets);

            Asset asset = map.Assets[0];
            Assert.AreEqual("0", asset.Name);
            Assert.IsEmpty(asset.Connections);

            Assert.HasCount(4, CountType(asset, AssetTypes.Floor));
            Assert.HasCount(4, CountType(asset, AssetTypes.Ceiling));
            Assert.HasCount(8, CountType(asset, AssetTypes.Wall));
            Assert.HasCount(16, asset.References);

            Assert.AreEqual("floor", asset.References[0].AssetName);
            Assert.AreEqual(AssetTypes.Floor, asset.References[0].Type);
            AssertVector(Vector3.Zero, asset.References[0].Position);
            Assert.IsTrue(Quaternion.Identity == asset.References[0].Rotation);
            Assert.AreEqual(Vector3.One, asset.References[0].Scale);
            Assert.AreEqual(Modular.PathFindingModes.None, asset.References[0].PathFinding);

            Assert.AreEqual("ceiling", asset.References[1].AssetName);
            Assert.AreEqual(AssetTypes.Ceiling, asset.References[1].Type);

            // Cell (0,0) has north and west walls; each wall evaluates its own single direction
            AssetReference northWall = FindReference(asset, AssetTypes.Wall, new Vector3(0f, 0f, -0.5f));
            Assert.IsNotNull(northWall);
            AssertRotation(ContentHelper.ReadRotation("Rot270"), northWall.Rotation);

            AssetReference westWall = FindReference(asset, AssetTypes.Wall, new Vector3(0.5f, 0f, 0f));
            Assert.IsNotNull(westWall);
            AssertRotation(ContentHelper.ReadRotation("Rot180"), westWall.Rotation);

            // Cell (1,0) only has a north wall (Rot270)
            AssetReference cellOneNorthWall = FindReference(asset, AssetTypes.Wall, new Vector3(-1f, 0f, -0.5f));
            Assert.IsNotNull(cellOneNorthWall);
            AssertRotation(ContentHelper.ReadRotation("Rot270"), cellOneNorthWall.Rotation);
        }

        [TestMethod]
        public void CreateAssets_TwoAdjacentChambers_CreatesConnections()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects =
                [
                    new Chamber { X = 0, Y = 0, W = 2, H = 2 },
                    new Chamber { X = 2, Y = 0, W = 2, H = 2 },
                ],
                Doors = [],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = CreateConfiguration();

            AssetMap map = DungeonCreator.CreateAssets(dungeon, configuration);

            Assert.HasCount(2, map.Assets);

            Asset left = map.Assets[0];
            Assert.HasCount(4, CountType(left, AssetTypes.Floor));
            Assert.HasCount(4, CountType(left, AssetTypes.Ceiling));
            Assert.HasCount(6, CountType(left, AssetTypes.Wall));

            AssetConnection[] leftConnections = left.Connections;
            Assert.HasCount(2, leftConnections);
            Assert.IsTrue(leftConnections.All(c => c.Type == AssetConnectionTypes.Open));
            AssertVector(new Vector3(-1f, 0f, 0f), leftConnections[0].Position);
            AssertVector(new Vector3(1f, 0f, 0f), leftConnections[0].Direction);
            AssertVector(new Vector3(-1f, 0f, 1f), leftConnections[1].Position);
            AssertVector(new Vector3(1f, 0f, 0f), leftConnections[1].Direction);

            Asset right = map.Assets[1];
            Assert.HasCount(4, CountType(right, AssetTypes.Floor));
            Assert.HasCount(4, CountType(right, AssetTypes.Ceiling));
            Assert.HasCount(6, CountType(right, AssetTypes.Wall));

            AssetConnection[] rightConnections = right.Connections;
            Assert.HasCount(2, rightConnections);
            Assert.IsTrue(rightConnections.All(c => c.Type == AssetConnectionTypes.Open));
            AssertVector(new Vector3(-2f, 0f, 0f), rightConnections[0].Position);
            AssertVector(new Vector3(-1f, 0f, 0f), rightConnections[0].Direction);
            AssertVector(new Vector3(-2f, 0f, 1f), rightConnections[1].Position);
            AssertVector(new Vector3(-1f, 0f, 0f), rightConnections[1].Direction);
        }

        [TestMethod]
        public void CreateAssets_EmptyDungeon_CreatesNoAssets()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [],
                Doors = [],
                Notes = [],
                Columns = [],
                Water = [],
            };

            AssetMap map = DungeonCreator.CreateAssets(dungeon, CreateConfiguration());

            Assert.IsEmpty(map.Assets);
        }

        [TestMethod]
        public void CreateAssets_MaintainTextureDirectionDisabled_PropagatesToMap()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = 0, Y = 0, W = 1, H = 1 }],
                Doors = [],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = CreateConfiguration();
            configuration.MaintainTextureDirection = false;

            AssetMap map = DungeonCreator.CreateAssets(dungeon, configuration);

            Assert.IsFalse(map.MaintainTextureDirection);
        }

        [TestMethod]
        public void CreateAssets_RotationDelta_ShiftsWallRotations()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = 0, Y = 0, W = 2, H = 2 }],
                Doors = [],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = CreateConfiguration();
            configuration.RotationDelta = 1;

            AssetMap map = DungeonCreator.CreateAssets(dungeon, configuration);

            Asset asset = map.Assets[0];

            // Cell (0,0) west wall: (2 + 1) % 4 = 3 -> Rot270
            AssetReference westWall = FindReference(asset, AssetTypes.Wall, new Vector3(0.5f, 0f, 0f));
            Assert.IsNotNull(westWall);
            AssertRotation(ContentHelper.ReadRotation("Rot270"), westWall.Rotation);
        }

        [TestMethod]
        public void CreateLevels_SingleChamberWithDoor_CreatesLevelAndObjects()
        {
            Dungeon dungeon = new()
            {
                Title = "Test level",
                Rects = [new Chamber { X = 0, Y = 0, W = 2, H = 2 }],
                Doors = [new Door { X = 1, Y = 0, Dir = new Vector { X = 1, Y = 0 }, Type = (int)DoorTypes.Default }],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = new()
            {
                Doors = new Dictionary<DoorTypes, DungeonDoor>
                {
                    [DoorTypes.Default] = new DungeonDoor
                    {
                        Door = new DungeonAsset { Name = "doorAsset" },
                        Prop = new DungeonProp { Assets = [new DungeonAsset { Name = "propAsset" }] },
                    },
                },
                DoorAnimationPlans = [new ObjectAnimationPlan { Name = "plan" }],
                DoorActions = [new ObjectAction { Name = "action" }],
                DoorStates = [new ObjectState { Name = "state" }],
            };

            LevelMap levelMap = DungeonCreator.CreateLevels(dungeon, configuration);

            Assert.HasCount(1, levelMap.Levels);

            Level level = levelMap.Levels[0];
            Assert.AreEqual("Test level", level.Name);
            AssertVector(Vector3.Zero, level.StartPosition);
            // Wall at cell (0,0) has north and west walls, so the first open direction is south
            AssertVector(Vector3.ForwardLH, level.LookingVector);
            Assert.HasCount(1, level.Map);
            Assert.AreEqual("0", level.Map[0].AssetName);

            Assert.HasCount(2, level.Objects);

            ObjectReference door = level.Objects[0];
            Assert.AreEqual("doorAsset", door.AssetName);
            Assert.AreEqual("door_0", door.Id);
            Assert.AreEqual("door", door.Name);
            Assert.AreEqual(ObjectTypes.Door, door.Type);
            AssertVector(new Vector3(-1.5f, 0f, 0f), door.Position);
            AssertRotation(ContentHelper.ReadRotation("Rot180"), door.Rotation);
            Assert.AreEqual(Vector3.One, door.Scale);
            Assert.AreEqual(Modular.PathFindingModes.None, door.PathFinding);
            Assert.HasCount(1, door.AnimationPlans);
            Assert.HasCount(1, door.Actions);
            Assert.HasCount(1, door.States);

            ObjectReference prop = level.Objects[1];
            Assert.AreEqual("propAsset", prop.AssetName);
            Assert.AreEqual(ObjectTypes.Default, prop.Type);
            AssertVector(new Vector3(-1.5f, 0f, 0f), prop.Position);
            AssertRotation(ContentHelper.ReadRotation("Rot180"), prop.Rotation);
            Assert.IsEmpty(prop.AnimationPlans);
        }

        [TestMethod]
        public void CreateLevels_DoorDirections_EvaluatesRotationByDirection()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = 0, Y = 0, W = 2, H = 2 }],
                Doors =
                [
                    new Door { X = 0, Y = 0, Dir = new Vector { X = 1, Y = 0 }, Type = (int)DoorTypes.Default },
                    new Door { X = 0, Y = 0, Dir = new Vector { X = 0, Y = 1 }, Type = (int)DoorTypes.Archway },
                    new Door { X = 0, Y = 0, Dir = new Vector { X = -1, Y = 0 }, Type = (int)DoorTypes.Stairs },
                    new Door { X = 0, Y = 0, Dir = new Vector { X = 0, Y = -1 }, Type = (int)DoorTypes.Portcullis },
                    new Door { X = 0, Y = 0, Dir = new Vector { X = 2, Y = 0 }, Type = (int)DoorTypes.Special },
                ],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = new()
            {
                Doors = new Dictionary<DoorTypes, DungeonDoor>
                {
                    [DoorTypes.Default] = new DungeonDoor { Door = new DungeonAsset { Name = "door" } },
                    [DoorTypes.Archway] = new DungeonDoor { Door = new DungeonAsset { Name = "arch" } },
                    [DoorTypes.Stairs] = new DungeonDoor { Door = new DungeonAsset { Name = "stairs" } },
                    [DoorTypes.Portcullis] = new DungeonDoor { Door = new DungeonAsset { Name = "portcullis" } },
                    [DoorTypes.Special] = new DungeonDoor { Door = new DungeonAsset { Name = "special" } },
                },
            };

            Level level = DungeonCreator.CreateLevels(dungeon, configuration).Levels[0];

            Assert.HasCount(5, level.Objects);
            Assert.AreEqual("door_0", level.Objects[0].Id);
            AssertRotation(ContentHelper.ReadRotation("Rot180"), level.Objects[0].Rotation);
            Assert.AreEqual("door_1", level.Objects[1].Id);
            AssertRotation(ContentHelper.ReadRotation("Rot270"), level.Objects[1].Rotation);
            Assert.AreEqual("door_2", level.Objects[2].Id);
            AssertRotation(ContentHelper.ReadRotation("Rot0"), level.Objects[2].Rotation);
            Assert.AreEqual("door_3", level.Objects[3].Id);
            AssertRotation(ContentHelper.ReadRotation("Rot90"), level.Objects[3].Rotation);
            Assert.AreEqual("door_4", level.Objects[4].Id);
            AssertRotation(Quaternion.Identity, level.Objects[4].Rotation);
        }

        [TestMethod]
        public void CreateLevels_UnconfiguredDoorType_StopsProcessingRemainingDoors()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = 0, Y = 0, W = 2, H = 2 }],
                Doors =
                [
                    new Door { X = 0, Y = 0, Dir = new Vector { X = 1, Y = 0 }, Type = (int)DoorTypes.Default },
                    new Door { X = 0, Y = 0, Type = (int)DoorTypes.None },
                    new Door { X = 0, Y = 0, Type = (int)DoorTypes.Secret },
                    new Door { X = 0, Y = 0, Dir = new Vector { X = 1, Y = 0 }, Type = (int)DoorTypes.Default },
                ],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = new()
            {
                Doors = new Dictionary<DoorTypes, DungeonDoor>
                {
                    [DoorTypes.Default] = new DungeonDoor { Door = new DungeonAsset { Name = "door" } },
                },
            };

            Level level = DungeonCreator.CreateLevels(dungeon, configuration).Levels[0];

            Assert.HasCount(1, level.Objects);
            Assert.AreEqual("door_0", level.Objects[0].Id);
        }

        [TestMethod]
        public void CreateLevels_DoorWithPropOnly_YieldsPropAssets()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = 0, Y = 0, W = 2, H = 2 }],
                Doors = [new Door { X = 0, Y = 0, Dir = new Vector { X = 1, Y = 0 }, Type = (int)DoorTypes.Default }],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = new()
            {
                Doors = new Dictionary<DoorTypes, DungeonDoor>
                {
                    [DoorTypes.Default] = new DungeonDoor
                    {
                        Prop = new DungeonProp { Assets = [new DungeonAsset { Name = "prop1" }, new DungeonAsset { Name = "prop2" }] },
                    },
                },
            };

            Level level = DungeonCreator.CreateLevels(dungeon, configuration).Levels[0];

            Assert.HasCount(2, level.Objects);
            Assert.AreEqual("prop1", level.Objects[0].AssetName);
            Assert.AreEqual(ObjectTypes.Default, level.Objects[0].Type);
            AssertVector(new Vector3(-0.5f, 0f, 0f), level.Objects[0].Position);
            Assert.AreEqual("prop2", level.Objects[1].AssetName);
            AssertVector(new Vector3(-0.5f, 0f, 0f), level.Objects[1].Position);
        }

        [TestMethod]
        public void CreateLevels_DoorWithoutAssets_YieldsNoObjects()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = 0, Y = 0, W = 2, H = 2 }],
                Doors = [new Door { X = 0, Y = 0, Type = (int)DoorTypes.Default }],
                Notes = [],
                Columns = [],
                Water = [],
            };
            DungeonAssetConfiguration configuration = new()
            {
                Doors = new Dictionary<DoorTypes, DungeonDoor>
                {
                    [DoorTypes.Default] = new DungeonDoor(),
                },
            };

            Level level = DungeonCreator.CreateLevels(dungeon, configuration).Levels[0];

            Assert.IsEmpty(level.Objects);
        }

        [TestMethod]
        public void CreateAssets_ColumnsInsideRoom_CreatesColumnReferences()
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = 0, Y = 0, W = 2, H = 2 }],
                Doors = [],
                Notes = [],
                Columns = [new Column { X = 1, Y = 1 }, new Column { X = 5, Y = 5 }],
                Water = [],
            };
            DungeonAssetConfiguration configuration = CreateConfiguration();
            configuration.Columns = [CreateProp("column")];

            AssetMap map = DungeonCreator.CreateAssets(dungeon, configuration);

            Asset asset = map.Assets[0];
            Assert.HasCount(1, CountType(asset, AssetTypes.None));
            Assert.HasCount(17, asset.References);

            AssetReference column = asset.References.First(r => r.Type == AssetTypes.None);
            Assert.AreEqual("column", column.AssetName);
            AssertVector(new Vector3(-0.5f, 0f, 0.5f), column.Position);
            Assert.IsTrue(Quaternion.Identity == column.Rotation);
        }

        [TestMethod]
        [DataRow(0, 0, 1, 2, "ForwardLH")]
        [DataRow(0, 0, 2, 1, "Left")]
        [DataRow(-1, 0, 2, 1, "Right")]
        [DataRow(0, -1, 1, 2, "BackwardLH")]
        [DataRow(0, 0, 2, 2, "ForwardLH")]
        public void CreateLevels_SingleChamber_SelectsFirstOpenDirection(int x, int y, int width, int height, string expectedDirection)
        {
            Dungeon dungeon = new()
            {
                Title = "Test",
                Rects = [new Chamber { X = x, Y = y, W = width, H = height }],
                Doors = [],
                Notes = [],
                Columns = [],
                Water = [],
            };

            Level level = DungeonCreator.CreateLevels(dungeon, new DungeonAssetConfiguration()).Levels[0];

            Vector3 expected = expectedDirection switch
            {
                "ForwardLH" => Vector3.ForwardLH,
                "BackwardLH" => Vector3.BackwardLH,
                "Left" => Vector3.Left,
                "Right" => Vector3.Right,
                _ => throw new ArgumentOutOfRangeException(nameof(expectedDirection)),
            };

            AssertVector(expected, level.LookingVector);
        }

        private static DungeonAssetConfiguration CreateConfiguration()
        {
            return new DungeonAssetConfiguration
            {
                Floors = [CreateProp("floor")],
                Ceilings = [CreateProp("ceiling")],
                Walls = [CreateProp("wall")],
            };
        }

        private static DungeonProp CreateProp(string assetName)
        {
            return new DungeonProp { Assets = [new DungeonAsset { Name = assetName }] };
        }

        private static IEnumerable<AssetReference> CountType(Asset asset, AssetTypes type)
        {
            return asset.References.Where(r => r.Type == type);
        }

        private static AssetReference FindReference(Asset asset, AssetTypes type, Vector3 position)
        {
            return asset.References.FirstOrDefault(r =>
                r.Type == type &&
                MathF.Abs(r.Position.X - position.X) < Tolerance &&
                MathF.Abs(r.Position.Y - position.Y) < Tolerance &&
                MathF.Abs(r.Position.Z - position.Z) < Tolerance);
        }

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance);
            Assert.AreEqual(expected.Y, actual.Y, Tolerance);
            Assert.AreEqual(expected.Z, actual.Z, Tolerance);
        }

        private static void AssertRotation(Quaternion expected, Quaternion actual)
        {
            Assert.IsTrue(expected == actual);
        }
    }
}