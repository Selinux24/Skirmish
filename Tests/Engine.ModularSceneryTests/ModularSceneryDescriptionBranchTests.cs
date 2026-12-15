using Engine.Content;
using Engine.Modular;
using Engine.Modular.Persistence;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Engine.ModularSceneryTests
{
    /// <summary>
    /// Branch tests for the modular scenery description map resolution
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ModularSceneryDescriptionBranchTests
    {
        static ModularSceneryDescription MakeFileDescription()
        {
            return new ModularSceneryDescription
            {
                Content = ContentDescription.FromFile("Resources", "Assets.json"),
                AssetsConfigurationFile = "AssetsMap.json",
                LevelsFile = "Levels.json",
            };
        }

        [TestMethod()]
        public void FromFolder_SetsConfiguration()
        {
            var desc = ModularSceneryDescription.FromFolder("Resources", "Assets.json", "AssetsMap.json", "Levels.json");

            Assert.IsNotNull(desc);
            Assert.IsNotNull(desc.Content);
            Assert.AreEqual("AssetsMap.json", desc.AssetsConfigurationFile);
            Assert.AreEqual("Levels.json", desc.LevelsFile);
            Assert.IsNull(desc.AssetsConfiguration);
            Assert.IsNull(desc.Levels);
        }

        [TestMethod()]
        public void GetAssetMap_Preset_ReturnsPreset()
        {
            var preset = new AssetMap { Assets = [new Asset { Name = "RoomA" }] };
            var desc = new ModularSceneryDescription { AssetsConfiguration = preset };

            Assert.AreSame(preset, desc.GetAssetMap());
        }

        [TestMethod()]
        public void GetAssetMap_File_LoadsFromResources()
        {
            var desc = MakeFileDescription();

            var map = desc.GetAssetMap();

            Assert.IsNotNull(map);
            Assert.IsNotEmpty(map.Assets);
            Assert.IsTrue(map.MaintainTextureDirection);
            Assert.AreSame(map, desc.AssetsConfiguration);
        }

        [TestMethod()]
        public void GetAssetMap_NeitherSet_ReturnsNull()
        {
            Assert.IsNull(new ModularSceneryDescription().GetAssetMap());
        }

        [TestMethod()]
        public void GetLevelMap_Preset_ReturnsPreset()
        {
            var preset = new LevelMap { Levels = [new Level { Name = "L" }] };
            var desc = new ModularSceneryDescription { Levels = preset };

            Assert.AreSame(preset, desc.GetLevelMap());
        }

        [TestMethod()]
        public void GetLevelMap_File_LoadsFromResources()
        {
            var desc = MakeFileDescription();

            var map = desc.GetLevelMap();

            Assert.IsNotNull(map);
            Assert.HasCount(3, map.Levels);
            Assert.HasCount(2, map.ParticleSystems);
            Assert.AreSame(map, desc.Levels);
        }

        [TestMethod()]
        public void GetLevelMap_NeitherSet_ReturnsNull()
        {
            Assert.IsNull(new ModularSceneryDescription().GetLevelMap());
        }

        [TestMethod()]
        public void GetLevelParticleSystems_EnumeratesResources()
        {
            var desc = MakeFileDescription();

            var systems = desc.GetLevelParticleSystems().ToList();

            Assert.HasCount(2, systems);
            Assert.AreEqual("torchFire", systems[0].Name);
            Assert.AreEqual("lampFire", systems[1].Name);
            Assert.IsNotNull(systems[0].SystemDescription);
        }

        [TestMethod()]
        public void GetLevelParticleSystems_EmptyMap_ReturnsEmpty()
        {
            var desc = new ModularSceneryDescription { Levels = new LevelMap() };

            Assert.IsEmpty(desc.GetLevelParticleSystems());
        }
    }
}