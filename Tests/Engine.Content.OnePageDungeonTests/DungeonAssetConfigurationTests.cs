using Engine.Content.OnePageDungeon;
using Engine.Content.Persistence;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Engine.Content.OnePageDungeonTests
{
    [TestClass]
    public sealed class DungeonAssetConfigurationTests
    {
        private const float Tolerance = 0.0001f;

        [TestMethod]
        public void Defaults_HaveExpectedValues()
        {
            DungeonAssetConfiguration configuration = new();

            Assert.IsEmpty(configuration.AssetFiles);
            Assert.IsEmpty(configuration.Assets);
            Assert.AreEqual(1f, configuration.BlockSize, Tolerance);
            Assert.IsTrue(configuration.MaintainTextureDirection);
            Assert.AreEqual(0, configuration.RotationDelta);
            Assert.HasCount(4, configuration.Hulls);
            Assert.AreEqual("volume", configuration.Hulls[0]);
            Assert.IsEmpty(configuration.Floors);
            Assert.IsEmpty(configuration.Walls);
            Assert.IsEmpty(configuration.Ceilings);
            Assert.IsEmpty(configuration.Columns);
            Assert.IsEmpty(configuration.Doors);
            Assert.AreEqual(0, configuration.RandomSeed);
        }

        [TestMethod]
        public void GetRandonFloor_NullList_ReturnsDefault()
        {
            DungeonAssetConfiguration configuration = new() { Floors = null };

            Assert.IsNull(configuration.GetRandonFloor());
        }

        [TestMethod]
        public void GetRandonFloor_EmptyList_ReturnsDefault()
        {
            DungeonAssetConfiguration configuration = new() { Floors = [] };

            Assert.IsNull(configuration.GetRandonFloor());
        }

        [TestMethod]
        public void GetRandonWall_SingleProp_ReturnsThatProp()
        {
            DungeonProp prop = new() { Assets = [new DungeonAsset { Name = "wall" }] };
            DungeonAssetConfiguration configuration = new() { Walls = [prop] };

            Assert.AreSame(prop, configuration.GetRandonWall());
        }

        [TestMethod]
        public void GetRandonCeiling_MultipleProps_ReturnsWeightedProp()
        {
            DungeonProp light = CreateProp("light", 0.25f);
            DungeonProp medium = CreateProp("medium", 0.5f);
            DungeonProp heavy = CreateProp("heavy", 0.75f);
            DungeonAssetConfiguration configuration = new()
            {
                RandomSeed = 42,
                Ceilings = [light, medium, heavy],
            };

            Dictionary<DungeonProp, int> counts = [];
            for (int i = 0; i < 300; i++)
            {
                DungeonProp selected = configuration.GetRandonCeiling();
                Assert.IsNotNull(selected);
                counts[selected] = counts.GetValueOrDefault(selected) + 1;
            }

            Assert.IsTrue(counts.ContainsKey(light));
            Assert.IsTrue(counts.ContainsKey(medium));
            Assert.IsTrue(counts.ContainsKey(heavy));
        }

        [TestMethod]
        public void GetRandonColumn_TinyWeights_FallsBackToLastProp()
        {
            DungeonProp first = CreateProp("first", 0.001f);
            DungeonProp last = CreateProp("last", 0.002f);
            DungeonAssetConfiguration configuration = new()
            {
                RandomSeed = 7,
                Columns = [first, last],
            };

            bool foundLast = false;
            for (int i = 0; i < 30; i++)
            {
                DungeonProp selected = configuration.GetRandonColumn();
                Assert.IsNotNull(selected);
                Assert.IsTrue(ReferenceEquals(selected, first) || ReferenceEquals(selected, last));
                if (ReferenceEquals(selected, last))
                {
                    foundLast = true;
                }
            }

            Assert.IsTrue(foundLast);
        }

        [TestMethod]
        public void RandomSeed_Change_RegeneratesGenerator()
        {
            DungeonProp first = CreateProp("first", 0.25f);
            DungeonProp second = CreateProp("second", 0.75f);
            DungeonAssetConfiguration configuration = new()
            {
                RandomSeed = 42,
                Columns = [first, second],
            };

            DungeonProp initial = configuration.GetRandonColumn();

            configuration.RandomSeed = 43;
            configuration.GetRandonColumn();
            configuration.RandomSeed = 42;

            DungeonProp regenerated = configuration.GetRandonColumn();

            Assert.AreSame(initial, regenerated);
        }

        [TestMethod]
        public void GetDoorByType_ConfiguredType_ReturnsDoor()
        {
            DungeonDoor door = new() { Door = new DungeonAsset { Name = "door" } };
            DungeonAssetConfiguration configuration = new()
            {
                Doors = new Dictionary<DoorTypes, DungeonDoor>
                {
                    [DoorTypes.Secret] = door,
                },
            };

            Assert.AreSame(door, configuration.GetDoorByType(DoorTypes.Secret));
        }

        [TestMethod]
        public void GetDoorByType_UnconfiguredType_ReturnsNull()
        {
            DungeonAssetConfiguration configuration = new()
            {
                Doors = new Dictionary<DoorTypes, DungeonDoor>
                {
                    [DoorTypes.Secret] = new DungeonDoor(),
                },
            };

            Assert.IsNull(configuration.GetDoorByType(DoorTypes.Barred));
        }

        [TestMethod]
        public void GetTransform_Defaults_IsIdentity()
        {
            DungeonAsset asset = new();

            Matrix4x4 transform = asset.GetTransform();

            Assert.IsTrue(transform == Matrix4x4.Identity);
        }

        [TestMethod]
        public void GetTransform_ScaleAndPosition_ComposesMatrix()
        {
            DungeonAsset asset = new()
            {
                Scale = new Vector3(2f, 3f, 4f),
                Position = new Vector3(1f, 2f, 3f),
            };

            Matrix4x4 transform = asset.GetTransform();

            Assert.AreEqual(2f, transform.M11, Tolerance);
            Assert.AreEqual(3f, transform.M22, Tolerance);
            Assert.AreEqual(4f, transform.M33, Tolerance);
            Assert.AreEqual(1f, transform.M41, Tolerance);
            Assert.AreEqual(2f, transform.M42, Tolerance);
            Assert.AreEqual(3f, transform.M43, Tolerance);
        }

        [TestMethod]
        public void SaveLoad_RoundTrip_PreservesConfiguration()
        {
            string fileName = Path.Combine(Path.GetTempPath(), $"dungeonConfig_{Guid.NewGuid():N}.json");
            try
            {
                // DungeonProp.Assets is IEnumerable<DungeonAsset>; Newtonsoft cannot materialize
                // read-only collection-expression lists on load, so concrete arrays are used.
                DungeonAsset[] floorAssets = [new DungeonAsset { Name = "floor" }];
                DungeonAsset[] wallAssets = [new DungeonAsset { Name = "wall" }];

                DungeonAssetConfiguration configuration = new()
                {
                    AssetFiles = ["assets.dae"],
                    BlockSize = 2f,
                    MaintainTextureDirection = false,
                    RotationDelta = 2,
                    RandomSeed = 11,
                    Assets = [new ContentDataFile { ModelFileName = "model.obj" }],
                    Floors = [new DungeonProp { Assets = floorAssets, Weight = 2f }],
                    Walls = [new DungeonProp { Assets = wallAssets }],
                    Ceilings = [],
                    Columns = [],
                    Doors = new Dictionary<DoorTypes, DungeonDoor>
                    {
                        [DoorTypes.Secret] = new DungeonDoor { Door = new DungeonAsset { Name = "secretDoor" } },
                    },
                    Hulls = ["volume"],
                };

                DungeonAssetConfiguration.Save(fileName, configuration);
                DungeonAssetConfiguration loaded = DungeonAssetConfiguration.Load(fileName);

                Assert.HasCount(1, loaded.AssetFiles);
                Assert.AreEqual("assets.dae", loaded.AssetFiles[0]);
                Assert.HasCount(1, loaded.Assets);
                Assert.AreEqual("model.obj", loaded.Assets[0].ModelFileName);
                Assert.AreEqual(2f, loaded.BlockSize, Tolerance);
                Assert.IsFalse(loaded.MaintainTextureDirection);
                Assert.AreEqual(2, loaded.RotationDelta);
                Assert.AreEqual(11, loaded.RandomSeed);
                Assert.HasCount(1, loaded.Floors);
                Assert.AreEqual("floor", loaded.Floors[0].Assets.First().Name);
                Assert.AreEqual(2f, loaded.Floors[0].Weight, Tolerance);
                Assert.HasCount(1, loaded.Walls);
                Assert.AreEqual("wall", loaded.Walls[0].Assets.First().Name);
                Assert.HasCount(1, loaded.Hulls);
                Assert.AreEqual("volume", loaded.Hulls[0]);
                Assert.HasCount(1, loaded.Doors);
                Assert.IsTrue(loaded.Doors.TryGetValue(DoorTypes.Secret, out DungeonDoor door));
                Assert.IsNotNull(door.Door);
                Assert.AreEqual("secretDoor", door.Door.Name);
            }
            finally
            {
                File.Delete(fileName);
            }
        }

        private static DungeonProp CreateProp(string assetName, float weight)
        {
            return new DungeonProp { Assets = [new DungeonAsset { Name = assetName }], Weight = weight };
        }
    }
}