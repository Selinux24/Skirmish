using Engine.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.Helpers
{
    /// <summary>
    /// Tests for the folder navigator path
    /// </summary>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class FolderNavigatorPathTests
    {
        public TestContext TestContext { get; set; }

        /// <summary>
        /// The previous folder path must return the previous folder string
        /// </summary>
        [TestMethod()]
        public void GetFileName_PrevFolder_ShouldReturnPrevFolderString()
        {
            // Arrange
            var path = new FolderNavigatorPath()
            {
                PathType = FolderNavigatorPathTypes.PrevFolder,
                Path = "C:\\some\\folder",
            };

            // Act
            string fileName = path.GetFileName();

            // Assert
            Assert.AreEqual(FolderNavigatorPath.PrevFolderString, fileName, "The previous folder must return the previous folder string");
        }

        /// <summary>
        /// The folder path must return the slash prefixed folder name
        /// </summary>
        [TestMethod()]
        public void GetFileName_Folder_ShouldReturnSlashPrefixedName()
        {
            // Arrange
            var path = new FolderNavigatorPath()
            {
                PathType = FolderNavigatorPathTypes.Folder,
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "myFolder"),
            };

            // Act
            string fileName = path.GetFileName();

            // Assert
            Assert.AreEqual("/myFolder", fileName, "The folder file name must be slash prefixed");
        }

        /// <summary>
        /// The file path must return the plain file name
        /// </summary>
        [TestMethod()]
        public void GetFileName_File_ShouldReturnPlainName()
        {
            // Arrange
            var path = new FolderNavigatorPath()
            {
                PathType = FolderNavigatorPathTypes.File,
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "data.txt"),
            };

            // Act
            string fileName = path.GetFileName();

            // Assert
            Assert.AreEqual("data.txt", fileName, "The file file name must be the plain name");
        }

        /// <summary>
        /// The previous folder check must match the previous folder string
        /// </summary>
        [TestMethod()]
        public void FileNameIsPrevFolder_ShouldMatchPrevFolderString()
        {
            Assert.IsTrue(FolderNavigatorPath.FileNameIsPrevFolder(FolderNavigatorPath.PrevFolderString), "The previous folder string must be recognized");
            Assert.IsFalse(FolderNavigatorPath.FileNameIsPrevFolder("folder"), "A normal name must not be recognized as previous folder");
        }

        /// <summary>
        /// The folder check must match the slash prefix
        /// </summary>
        [TestMethod()]
        public void FileNameIsFolder_ShouldMatchSlashPrefix()
        {
            Assert.IsTrue(FolderNavigatorPath.FileNameIsFolder("/folder"), "A slash prefixed name must be recognized as folder");
            Assert.IsFalse(FolderNavigatorPath.FileNameIsFolder("folder"), "A plain name must not be recognized as folder");
            Assert.IsFalse(FolderNavigatorPath.FileNameIsFolder(null), "A null name must not be recognized as folder");
        }
    }
}