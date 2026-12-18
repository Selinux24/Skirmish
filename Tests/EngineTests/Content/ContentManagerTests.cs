using Engine.Content;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace EngineTests.Content
{
    /// <summary>
    /// Tests for <see cref="ContentManager"/>: locating content in folders and zip files.
    /// </summary>
    /// <remarks>
    /// Every test works on a temporary folder created per test, so no repository content is required.
    /// </remarks>
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class ContentManagerTests
    {
        const string FileNotFoundMessage = "File not found";

        string folder;

        [TestInitialize]
        public void Setup()
        {
            folder = Path.Combine(Path.GetTempPath(), "ContentManagerTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        #region Helpers

        /// <summary>
        /// Writes a text file into the test folder and returns its path
        /// </summary>
        string WriteFile(string fileName, string content)
        {
            string path = Path.Combine(folder, fileName);
            File.WriteAllText(path, content);

            return path;
        }

        /// <summary>
        /// Creates a zip file into the test folder with the specified entries and returns its path
        /// </summary>
        string WriteZip(params (string Name, string Content)[] entries)
        {
            string path = Path.Combine(folder, "content.zip");

            using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
            foreach (var (name, content) in entries)
            {
                using var entryStream = archive.CreateEntry(name).Open();
                using var writer = new StreamWriter(entryStream, Encoding.UTF8);
                writer.Write(content);
            }

            return path;
        }

        /// <summary>
        /// Reads a memory stream as text
        /// </summary>
        static string ReadText(MemoryStream stream)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        #endregion

        #region FindContent(resourceFile)

        [TestMethod()]
        public void FindContent_ResourceFile_ShouldReadTheFile()
        {
            string path = WriteFile("asset.txt", "content");

            var result = ContentManager.FindContent(path);

            Assert.HasCount(1, result);
            Assert.AreEqual("content", ReadText(result[0]));
        }

        [TestMethod()]
        public void FindContent_ResourceFile_ShouldMatchPatternFilesInFolder()
        {
            WriteFile("asset1.txt", "one");
            WriteFile("asset2.txt", "two");

            var result = ContentManager.FindContent(Path.Combine(folder, "asset?.txt"));

            Assert.HasCount(2, result, "The pattern must match both files");
            Assert.AreSequenceEqual(
                ["one", "two"], [.. result.Select(ReadText).OrderBy(t => t)], "Both matching files must be returned");
        }

        [TestMethod()]
        public void FindContent_MissingResourceFile_ShouldThrowFileNotFound()
        {
            var ex = Assert.Throws<FileNotFoundException>(() => ContentManager.FindContent(Path.Combine(folder, "missing.txt")));

            Assert.AreEqual(FileNotFoundMessage, ex.Message);
        }

        [TestMethod()]
        public void FindContent_MissingResourceFile_ShouldReturnEmptyWhenNotThrowing()
        {
            var result = ContentManager.FindContent(Path.Combine(folder, "missing.txt"), false);

            Assert.IsEmpty(result);
        }

        [TestMethod()]
        public void FindContent_NullResourceFile_ShouldThrowArgument()
        {
            Assert.Throws<ArgumentNullException>(() => ContentManager.FindContent(null));
            Assert.Throws<ArgumentException>(() => ContentManager.FindContent(" "));
        }

        [TestMethod()]
        public void FindContent_NullResourceFile_ShouldReturnEmptyWhenNotThrowing()
        {
            Assert.IsEmpty(ContentManager.FindContent(null, false));
        }

        #endregion

        #region FindContent(folder, resourcePath)

        [TestMethod()]
        public void FindContent_ExistingFile_ShouldReadItDirectly()
        {
            string path = WriteFile("asset.txt", "direct");

            var result = ContentManager.FindContent(folder, path);

            Assert.HasCount(1, result);
            Assert.AreEqual("direct", ReadText(result[0]));
        }

        [TestMethod()]
        public void FindContent_FileInFolder_ShouldReadIt()
        {
            WriteFile("asset.txt", "folder");

            var result = ContentManager.FindContent(folder, "asset.txt");

            Assert.HasCount(1, result);
            Assert.AreEqual("folder", ReadText(result[0]));
        }

        [TestMethod()]
        public void FindContent_MissingFileInFolder_ShouldThrowFileNotFound()
        {
            var ex = Assert.Throws<FileNotFoundException>(() => ContentManager.FindContent(folder, "missing.txt"));

            Assert.AreEqual(FileNotFoundMessage, ex.Message);
        }

        [TestMethod()]
        public void FindContent_MissingSource_ShouldThrowDirectoryNotFound()
        {
            string missingFolder = Path.Combine(folder, "noSource");

            var ex = Assert.Throws<DirectoryNotFoundException>(() => ContentManager.FindContent(missingFolder, "asset.txt"));

            Assert.Contains("not exists", ex.Message, "The message must mention the missing content source");
        }

        [TestMethod()]
        public void FindContent_MissingSource_ShouldReturnEmptyWhenNotThrowing()
        {
            string missingFolder = Path.Combine(folder, "noSource");

            Assert.IsEmpty(ContentManager.FindContent(missingFolder, "asset.txt", false));
        }

        [TestMethod()]
        public void FindContent_NullResourcePath_ShouldThrowArgument()
        {
            Assert.Throws<ArgumentNullException>(() => ContentManager.FindContent(folder, (string)null));
        }

        [TestMethod()]
        public void FindContent_EmptyResourcePath_ShouldReturnEmptyWhenNotThrowing()
        {
            Assert.IsEmpty(ContentManager.FindContent(folder, "", false));
        }

        #endregion

        #region FindContent zip sources

        [TestMethod()]
        public void FindContent_ZipEntry_ShouldReadTheEntry()
        {
            string zip = WriteZip(("data.txt", "zipped"));

            var result = ContentManager.FindContent(zip, "data.txt");

            Assert.HasCount(1, result);
            Assert.AreEqual("zipped", ReadText(result[0]));
        }

        [TestMethod()]
        public void FindContent_ZipEntryName_ShouldBeCaseInsensitive()
        {
            string zip = WriteZip(("Data.txt", "case"));

            var result = ContentManager.FindContent(zip, "DATA.TXT");

            Assert.HasCount(1, result);
            Assert.AreEqual("case", ReadText(result[0]));
        }

        [TestMethod()]
        public void FindContent_ZipPattern_ShouldReadMatchingEntries()
        {
            string zip = WriteZip(("asset1.txt", "one"), ("asset2.txt", "two"), ("other.dat", "skip"));

            var result = ContentManager.FindContent(zip, "asset*.txt");

            Assert.HasCount(2, result, "Only the pattern entries must be read");
            Assert.AreSequenceEqual(
                ["one", "two"], [.. result.Select(ReadText).OrderBy(t => t)]);
        }

        [TestMethod()]
        public void FindContent_ZipMissingEntry_ShouldThrowFileNotFound()
        {
            string zip = WriteZip(("data.txt", "zipped"));

            var ex = Assert.Throws<FileNotFoundException>(() => ContentManager.FindContent(zip, "missing.txt"));

            Assert.AreEqual(FileNotFoundMessage, ex.Message);
        }

        [TestMethod()]
        public void FindContent_ZipMissingEntry_ShouldReturnEmptyWhenNotThrowing()
        {
            string zip = WriteZip(("data.txt", "zipped"));

            Assert.IsEmpty(ContentManager.FindContent(zip, "missing.txt", false));
        }

        #endregion

        #region FindContent(folder, resourcePaths)

        [TestMethod()]
        public void FindContent_PathList_ShouldReadEveryFoundContent()
        {
            WriteFile("a.txt", "one");
            WriteFile("b.txt", "two");

            var result = ContentManager.FindContent(folder, ["a.txt", "b.txt"]);

            Assert.AreSequenceEqual(["one", "two"], [.. result.Select(ReadText)]);
        }

        [TestMethod()]
        public void FindContent_PathList_ShouldSkipMissingWhenNotThrowing()
        {
            WriteFile("a.txt", "one");

            var result = ContentManager.FindContent(folder, ["missing.txt", "a.txt"], false);

            Assert.AreSequenceEqual(["one"], [.. result.Select(ReadText)], "Missing resources must be skipped");
        }

        [TestMethod()]
        public void FindContent_PathList_ShouldThrowWhenResourceIsMissing()
        {
            var ex = Assert.Throws<FileNotFoundException>(() => ContentManager.FindContent(folder, ["missing.txt"]));

            Assert.AreEqual(FileNotFoundMessage, ex.Message);
        }

        [TestMethod()]
        public void FindContent_NullPathList_ShouldThrowArgument()
        {
            Assert.Throws<ArgumentNullException>(() => ContentManager.FindContent(folder, (string[])null));
        }

        [TestMethod()]
        public void FindContent_EmptyPathList_ShouldThrowArgument()
        {
            var ex = Assert.Throws<ArgumentException>(() => ContentManager.FindContent(folder, []));

            Assert.Contains("Must specify at least one resource path", ex.Message, "The message must require at least one resource path");
        }

        [TestMethod()]
        public void FindContent_PathList_ShouldThrowWhenAllPathsAreBlank()
        {
            var ex = Assert.Throws<ArgumentException>(() => ContentManager.FindContent(folder, ["", " "]));

            Assert.Contains("At least, one resource path must be specified", ex.Message, "The message must require a usable resource path");
        }

        [TestMethod()]
        public void FindContent_EmptyPathList_ShouldReturnEmptyWhenNotThrowing()
        {
            Assert.IsEmpty(ContentManager.FindContent(folder, [], false));
        }

        #endregion

        #region FindPaths

        [TestMethod()]
        public void FindPaths_ResourceFile_ShouldReturnTheExistingPath()
        {
            string path = WriteFile("asset.txt", "content");

            var result = ContentManager.FindPaths(path);

            Assert.HasCount(1, result);
            Assert.AreEqual(path, Path.GetFullPath(result[0]));
        }

        [TestMethod()]
        public void FindPaths_BlankResourceFile_ShouldReturnEmptyWhenNotThrowing()
        {
            Assert.IsEmpty(ContentManager.FindPaths(" ", false));
        }

        [TestMethod()]
        public void FindPaths_FileInFolder_ShouldReturnTheCombinedPath()
        {
            string path = WriteFile("asset.txt", "content");

            var result = ContentManager.FindPaths(folder, "asset.txt");

            Assert.HasCount(1, result);
            Assert.AreEqual(path, Path.GetFullPath(result[0]));
        }

        [TestMethod()]
        public void FindPaths_PatternInFolder_ShouldReturnAllMatches()
        {
            WriteFile("asset1.txt", "one");
            WriteFile("asset2.txt", "two");

            var result = ContentManager.FindPaths(folder, "asset*.txt");

            Assert.HasCount(2, result);
            Assert.AreSequenceEqual(
                ["asset1.txt", "asset2.txt"], [.. result.Select(Path.GetFileName).OrderBy(n => n)]);
        }

        [TestMethod()]
        public void FindPaths_MissingFileInFolder_ShouldThrowFileNotFound()
        {
            var ex = Assert.Throws<FileNotFoundException>(() => ContentManager.FindPaths(folder, "missing.txt"));

            Assert.AreEqual(FileNotFoundMessage, ex.Message);
        }

        [TestMethod()]
        public void FindPaths_MissingFileInFolder_ShouldReturnEmptyWhenNotThrowing()
        {
            Assert.IsEmpty(ContentManager.FindPaths(folder, "missing.txt", false));
        }

        [TestMethod()]
        public void FindPaths_MissingSource_ShouldThrowDirectoryNotFound()
        {
            string missingFolder = Path.Combine(folder, "noSource");

            var ex = Assert.Throws<DirectoryNotFoundException>(() => ContentManager.FindPaths(missingFolder, "asset.txt"));

            Assert.Contains("not exists", ex.Message);
        }

        [TestMethod()]
        public void FindPaths_MissingSource_ShouldReturnEmptyWhenNotThrowing()
        {
            string missingFolder = Path.Combine(folder, "noSource");

            Assert.IsEmpty(ContentManager.FindPaths(missingFolder, "asset.txt", false));
        }

        [TestMethod()]
        public void FindPaths_ZipSource_ShouldThrowNotImplemented()
        {
            string zip = WriteZip(("data.txt", "zipped"));

            var ex = Assert.Throws<NotImplementedException>(() => ContentManager.FindPaths(zip, "data.txt"));

            Assert.AreEqual("Compressed files not implemented yet", ex.Message);
        }

        [TestMethod()]
        public void FindPaths_NullResourcePath_ShouldThrowArgument()
        {
            Assert.Throws<ArgumentNullException>(() => ContentManager.FindPaths(folder, (string)null));
        }

        [TestMethod()]
        public void FindPaths_EmptyResourcePath_ShouldReturnEmptyWhenNotThrowing()
        {
            Assert.IsEmpty(ContentManager.FindPaths(folder, " ", false));
        }

        #endregion

        #region FindPaths(folder, resourcePaths)

        [TestMethod()]
        public void FindPaths_PathList_ShouldReturnEveryFoundPath()
        {
            string a = WriteFile("a.txt", "one");
            string b = WriteFile("b.txt", "two");

            var result = ContentManager.FindPaths(folder, ["a.txt", "b.txt"]);

            Assert.AreSequenceEqual(
                [Path.GetFullPath(a), Path.GetFullPath(b)], [.. result.Select(Path.GetFullPath)]);
        }

        [TestMethod()]
        public void FindPaths_PathList_ShouldSkipMissingWhenNotThrowing()
        {
            string a = WriteFile("a.txt", "one");

            var result = ContentManager.FindPaths(folder, ["missing.txt", "a.txt"], false);

            Assert.AreSequenceEqual([Path.GetFullPath(a)], [.. result.Select(Path.GetFullPath)]);
        }

        [TestMethod()]
        public void FindPaths_PathList_ShouldThrowWhenResourceIsMissing()
        {
            var ex = Assert.Throws<FileNotFoundException>(() => ContentManager.FindPaths(folder, ["missing.txt"]));

            Assert.AreEqual(FileNotFoundMessage, ex.Message);
        }

        [TestMethod()]
        public void FindPaths_NullPathList_ShouldThrowArgument()
        {
            Assert.Throws<ArgumentNullException>(() => ContentManager.FindPaths(folder, (string[])null));
        }

        [TestMethod()]
        public void FindPaths_EmptyPathList_ShouldThrowArgument()
        {
            var ex = Assert.Throws<ArgumentException>(() => ContentManager.FindPaths(folder, []));

            Assert.Contains("Must specify at least one resource path", ex.Message);
        }

        [TestMethod()]
        public void FindPaths_PathList_ShouldThrowWhenAllPathsAreBlank()
        {
            var ex = Assert.Throws<ArgumentException>(() => ContentManager.FindPaths(folder, ["", " "]));

            Assert.Contains("At least, one resource path must be specified", ex.Message);
        }

        [TestMethod()]
        public void FindPaths_EmptyPathList_ShouldReturnEmptyWhenNotThrowing()
        {
            Assert.IsEmpty(ContentManager.FindPaths(folder, [], false));
        }

        #endregion
    }
}