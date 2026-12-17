using Engine.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace EngineTests.Helpers
{
    /// <summary>
    /// Tests for the folder navigator
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FolderNavigatorTests
    {
        public TestContext TestContext { get; set; }

        private string tempFolder;

        [TestInitialize()]
        public void Setup()
        {
            tempFolder = Path.Combine(Path.GetTempPath(), "FolderNavigatorTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempFolder);
            Directory.CreateDirectory(Path.Combine(tempFolder, "subFolder"));
            File.WriteAllText(Path.Combine(tempFolder, "file1.txt"), "a");
            File.WriteAllText(Path.Combine(tempFolder, "file2.txt"), "b");
        }

        [TestCleanup()]
        public void Cleanup()
        {
            if (Directory.Exists(tempFolder))
            {
                Directory.Delete(tempFolder, true);
            }
        }

        /// <summary>
        /// A missing folder must return false with an empty result
        /// </summary>
        [TestMethod()]
        public void LoadFolder_MissingFolder_ShouldReturnFalse()
        {
            // Arrange
            var navigator = new FolderNavigator();

            // Act
            bool loaded = navigator.LoadFolder(Path.Combine(Path.GetTempPath(), "missing_" + Guid.NewGuid().ToString("N")), "*", out FolderNavigatorPath[] result);

            // Assert
            Assert.IsFalse(loaded, "A missing folder must not be loaded");
            Assert.IsEmpty(result, "The result must be empty");
        }

        /// <summary>
        /// An existing folder must list the previous folder, subfolders and files
        /// </summary>
        [TestMethod()]
        public void LoadFolder_ExistingFolder_ShouldListEntries()
        {
            // Arrange
            var navigator = new FolderNavigator();

            // Act
            bool loaded = navigator.LoadFolder(tempFolder, "*", out FolderNavigatorPath[] result);

            // Assert
            Assert.IsTrue(loaded, "An existing folder must be loaded");
            Assert.HasCount(4, result, "The result must hold the previous folder, one subfolder and two files");
            Assert.AreEqual(FolderNavigatorPathTypes.PrevFolder, result[0].PathType, "The first entry must be the previous folder");
            Assert.AreEqual(FolderNavigatorPathTypes.Folder, result[1].PathType, "The second entry must be a folder");
            Assert.AreEqual(FolderNavigatorPathTypes.File, result[2].PathType, "The third entry must be a file");
            Assert.AreEqual(4, navigator.TotalCount, "The total count must match the entry count");
            Assert.AreEqual(FolderNavigatorPathTypes.Folder, navigator.SelectedFolder.PathType, "The selected folder must be a folder");
            Assert.AreEqual(FolderNavigatorPathTypes.None, navigator.SelectedFile.PathType, "The selected file must be none");
        }

        /// <summary>
        /// A positive page index must skip the first entries
        /// </summary>
        [TestMethod()]
        public void LoadFolder_PageIndex_ShouldSkipEntries()
        {
            // Arrange
            var navigator = new FolderNavigator() { PageIndex = 1 };

            // Act
            bool loaded = navigator.LoadFolder(tempFolder, "*", out FolderNavigatorPath[] result);

            // Assert
            Assert.IsTrue(loaded, "An existing folder must be loaded");
            Assert.HasCount(3, result, "The page index must skip the first entry");
        }

        /// <summary>
        /// PageUp must only move when the index is greater than zero
        /// </summary>
        [TestMethod()]
        public void PageUp_ShouldMoveOnlyAboveZero()
        {
            // Arrange
            var navigator = new FolderNavigator();

            // Act
            bool movedAtZero = navigator.PageUp();

            // Assert
            Assert.IsFalse(movedAtZero, "PageUp at index zero must fail");
            Assert.AreEqual(0, navigator.PageIndex, "The index must remain at zero");

            // Act
            navigator.PageIndex = 2;
            bool moved = navigator.PageUp();

            // Assert
            Assert.IsTrue(moved, "PageUp above zero must succeed");
            Assert.AreEqual(1, navigator.PageIndex, "The index must decrease by one");
        }

        /// <summary>
        /// PageDown must only move while the index is below the last full page
        /// </summary>
        [TestMethod()]
        public void PageDown_ShouldStopAtLastPage()
        {
            // Arrange
            var navigator = new FolderNavigator() { PageIndex = 0, ItemsPerPage = 2, TotalCount = 4 };

            // Act
            bool movedFirst = navigator.PageDown();

            // Assert
            Assert.IsTrue(movedFirst, "PageDown below the limit must succeed");
            Assert.AreEqual(1, navigator.PageIndex, "The index must increase by one");

            // Act
            navigator.PageIndex = 2;
            bool movedLast = navigator.PageDown();

            // Assert
            Assert.IsFalse(movedLast, "PageDown at the limit must fail");
            Assert.AreEqual(2, navigator.PageIndex, "The index must not change");
        }
    }
}