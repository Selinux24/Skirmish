using Engine.Content.OnePageDungeon;
using Engine.Mathematics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;

namespace Engine.Content.OnePageDungeonTests
{
    [TestClass]
    public sealed class DungeonTests
    {
        private const float Tolerance = 0.0001f;

        [TestMethod]
        public void Chamber_GetRectangle_ReturnsConfiguredRectangle()
        {
            Chamber chamber = new() { X = 1f, Y = 2f, W = 3f, H = 4f, Rotunda = true };

            Rect rect = chamber.GetRectangle();

            Assert.AreEqual(1f, rect.X, Tolerance);
            Assert.AreEqual(2f, rect.Y, Tolerance);
            Assert.AreEqual(3f, rect.Width, Tolerance);
            Assert.AreEqual(4f, rect.Height, Tolerance);
            Assert.IsTrue(chamber.Rotunda);
        }

        [TestMethod]
        public void Chamber_ToString_ReturnsFormattedValues()
        {
            Chamber chamber = new() { X = 1f, Y = 2f, W = 3f, H = 4f };

            string expected = $"X: {chamber.X}; Y: {chamber.Y}; Width: {chamber.W}; Height: {chamber.H};";

            Assert.AreEqual(expected, chamber.ToString());
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [DataRow(5)]
        [DataRow(6)]
        [DataRow(7)]
        public void Door_GetDoorType_ReturnsMappedType(int type)
        {
            Door door = new() { Type = type };

            Assert.AreEqual((DoorTypes)type, door.GetDoorType());
        }

        [TestMethod]
        public void SaveLoad_RoundTrip_PreservesDungeonData()
        {
            string fileName = Path.Combine(Path.GetTempPath(), $"dungeon_{Guid.NewGuid():N}.json");
            try
            {
                Chamber[] rects = [new Chamber { X = 0f, Y = 0f, W = 4f, H = 3f }];
                Door[] doors = [new Door { X = 1f, Y = 2f, Dir = new Vector { X = 1f, Y = 0f }, Type = (int)DoorTypes.Barred }];
                Note[] notes = [new Note { Text = "note", Ref = "ref", Pos = new Vector { X = 3f, Y = 4f } }];
                Column[] columns = [new Column { X = 1f, Y = 1f }];
                Water[] water = [new Water { X = 2f, Y = 2f }];

                Dungeon dungeon = new()
                {
                    Version = "1.0",
                    Title = "Test dungeon",
                    Story = "A story",
                    // Arrays concretos: Newtonsoft no puede deserializar las listas de solo lectura
                    // que produce una expresión de colección sobre propiedades IEnumerable<T>.
                    Rects = rects,
                    Doors = doors,
                    Notes = notes,
                    Columns = columns,
                    Water = water,
                };

                Dungeon.Save(fileName, dungeon);
                Dungeon loaded = Dungeon.Load(fileName);

                Assert.AreEqual("1.0", loaded.Version);
                Assert.AreEqual("Test dungeon", loaded.Title);
                Assert.AreEqual("A story", loaded.Story);

                Chamber chamber = loaded.Rects.Single();
                Assert.AreEqual(0f, chamber.X, Tolerance);
                Assert.AreEqual(0f, chamber.Y, Tolerance);
                Assert.AreEqual(4f, chamber.W, Tolerance);
                Assert.AreEqual(3f, chamber.H, Tolerance);

                Door door = loaded.Doors.Single();
                Assert.AreEqual(1f, door.X, Tolerance);
                Assert.AreEqual(2f, door.Y, Tolerance);
                Assert.AreEqual(1f, door.Dir.X, Tolerance);
                Assert.AreEqual(0f, door.Dir.Y, Tolerance);
                Assert.AreEqual((int)DoorTypes.Barred, door.Type);

                Note note = loaded.Notes.Single();
                Assert.AreEqual("note", note.Text);
                Assert.AreEqual("ref", note.Ref);
                Assert.AreEqual(3f, note.Pos.X, Tolerance);
                Assert.AreEqual(4f, note.Pos.Y, Tolerance);

                Column column = loaded.Columns.Single();
                Assert.AreEqual(1f, column.X, Tolerance);
                Assert.AreEqual(1f, column.Y, Tolerance);

                Water wtr = loaded.Water.Single();
                Assert.AreEqual(2f, wtr.X, Tolerance);
                Assert.AreEqual(2f, wtr.Y, Tolerance);
            }
            finally
            {
                File.Delete(fileName);
            }
        }
    }
}