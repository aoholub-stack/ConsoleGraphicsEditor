using ConsoleGraphicsEditor;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace ConsoleGraphicsEditor.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class ProgramFileTests
    {
        private const string CsvHeader = "name;description;points;color;symbol;isCurve";
        private const string ValidLine = "Name1;Desc;0,0,1,1;2;#;False";

        private Shape A = null!;
        private Shape B = null!;
        private Shape C = null!;
        private List<Shape> shapes = null!;
        private string dir = null!;

        [TestInitialize]
        public void Setup()
        {
            Shape.Scale = 1.0;
            A = new Shape("A1", "First",
                new List<(short x, short y)> { (0, 0), (1, 1) }, (Color)1, '*', false);
            B = new Shape("B1", "Second",
                new List<(short x, short y)> { (0, 0), (4, 0), (0, 3) }, (Color)2, '#', false);
            C = new Shape("C1", "First",
                new List<(short x, short y)> { (0, 0), (2, 0), (2, 2), (0, 2) }, (Color)1, '#', true);
            shapes = new List<Shape> { A, B, C };

            dir = Path.Combine(Path.GetTempPath(), "ShapesFiles_" + Guid.NewGuid());
            Directory.CreateDirectory(dir);
        }

        [TestCleanup]
        public void Cleanup()
        {
            shapes = null!;
            Shape.Scale = 1.0;
            Directory.Delete(dir, true);
        }

        /*     Допоміжні методи     */

        private string FilePath(string name)
        {
            return Path.Combine(dir, name);
        }

        // Створює count фігур з назвами S1, S2, ...
        private static List<Shape> CreateShapes(int count)
        {
            List<Shape> list = new List<Shape>();
            for (int i = 1; i <= count; i++)
            {
                list.Add(new Shape($"S{i}"));
            }
            return list;
        }

        // Порівнює фігури за рядковим поданням: expected[i] з actual[start + i]
        private static void AssertSameShapes(List<Shape> expected, List<Shape> actual, int start = 0)
        {
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].ToString(), actual[start + i].ToString());
            }
        }

        /*     WriteToFileCSV     */

        [TestMethod]
        public void WriteToFileCSVTest_header_and_one_line_per_shape()
        {
            // Arrange
            string path = FilePath("test.csv");
            int before = Shape.ShapeCount;

            // Act
            string error = Program.WriteToFileCSV(shapes, path);
            string[] lines = File.ReadAllLines(path);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(4, lines.Length);
            Assert.AreEqual(CsvHeader, lines[0]);
            for (int i = 0; i < shapes.Count; i++)
            {
                Assert.AreEqual(shapes[i].ToString(), lines[i + 1]);
            }
            Assert.AreEqual(3, shapes.Count);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void WriteToFileCSVTest_empty_collection_writes_only_header()
        {
            // Arrange
            string path = FilePath("empty.csv");

            // Act
            string error = Program.WriteToFileCSV(new List<Shape>(), path);
            string[] lines = File.ReadAllLines(path);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(1, lines.Length);
            Assert.AreEqual(CsvHeader, lines[0]);
        }

        [TestMethod]
        public void WriteToFileCSVTest_overwrites_existing_file()
        {
            // Arrange
            string path = FilePath("test.csv");
            Program.WriteToFileCSV(shapes, path);

            // Act
            string error = Program.WriteToFileCSV(new List<Shape> { A }, path);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(2, File.ReadAllLines(path).Length);
        }

        [TestMethod]
        public void WriteToFileCSVTest_missing_directory()
        {
            // Arrange
            string path = Path.Combine(dir, "no_such_dir", "test.csv");

            // Act
            string error = Program.WriteToFileCSV(shapes, path);

            // Assert
            Assert.AreNotEqual("", error);
            Assert.IsFalse(File.Exists(path));
        }

        [TestMethod]
        public void WriteToFileCSVTest_empty_path()
        {
            // Act
            string error = Program.WriteToFileCSV(shapes, "");

            // Assert
            Assert.AreNotEqual("", error);
        }

        /*     ReadFromFileCSV     */

        [TestMethod]
        public void ReadFromFileCSVTest_round_trip()
        {
            // Arrange
            string path = FilePath("test.csv");
            Program.WriteToFileCSV(shapes, path);
            List<Shape> loaded = new List<Shape>();
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileCSV(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(3, actual);
            Assert.AreEqual(3, loaded.Count);
            AssertSameShapes(shapes, loaded);
            Assert.AreEqual(before + 3, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_adds_to_existing_collection()
        {
            // Arrange
            string path = FilePath("test.csv");
            Program.WriteToFileCSV(new List<Shape> { A, B }, path);
            List<Shape> target = new List<Shape> { A, B, C };

            // Act
            int actual = Program.ReadFromFileCSV(target, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(2, actual);
            Assert.AreEqual(5, target.Count);
            Assert.AreSame(A, target[0]);
            Assert.AreSame(B, target[1]);
            Assert.AreSame(C, target[2]);
            AssertSameShapes(new List<Shape> { A, B }, target, 3);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_skips_broken_lines()
        {
            // Arrange: другий і четвертий рядки з даними пошкоджені (тест-кейс 2)
            string path = FilePath("broken.csv");
            File.WriteAllLines(path, new[]
            {
                CsvHeader,
                A.ToString(),
                "Broken;Only three fields;0,0,1,1",
                B.ToString(),
                "Broken;Bad number;a,b,c,d;2;#;False",
                C.ToString()
            });
            List<Shape> loaded = new List<Shape>();
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileCSV(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(3, actual);
            AssertSameShapes(new List<Shape> { A, B, C }, loaded);
            Assert.AreEqual(before + 3, (int)Shape.ShapeCount);
        }

        [TestMethod]
        [DataRow("")]                                       // порожній рядок
        [DataRow("Name1;Desc;0,0,1,1;2;#")]                 // бракує поля
        [DataRow("Name1;Desc;0,0,1,1;2;#;False;extra")]     // зайве поле
        [DataRow("Name1;;0,0,1,1;2;#;False")]               // порожній опис
        [DataRow("Name1;Desc;0,0,1;2;#;False")]             // непарна кількість координат
        [DataRow("Name1;Desc;a,b,c,d;2;#;False")]           // координати не є числами
        [DataRow("Name1;Desc;0,0,1.5,1;2;#;False")]         // нецілі координати
        [DataRow("Name1;Desc;0,0,40000,1;2;#;False")]       // координата поза межами short
        [DataRow("Name1;Desc;0,0;2;#;False")]               // лише одна точка
        [DataRow("Name1;Desc;0,0,1,1;Unknown;#;False")]     // невідомий колір
        [DataRow("Name1;Desc;0,0,1,1;99;#;False")]          // колір поза діапазоном 0-10
        [DataRow("Name1;Desc;0,0,1,1;2;##;False")]          // символ довший за один
        [DataRow("Name1;Desc;0,0,1,1;2;#;maybe")]           // не булеве значення
        [DataRow("N;Desc;0,0,1,1;2;#;False")]               // занадто коротка назва
        [DataRow("NameThatIsFarTooLongForShape;Desc;0,0,1,1;2;#;False")] // занадто довга назва
        public void ReadFromFileCSVTest_broken_line_is_skipped(string brokenLine)
        {
            // Arrange
            string path = FilePath("broken.csv");
            File.WriteAllLines(path, new[] { CsvHeader, brokenLine });
            List<Shape> loaded = new List<Shape>();
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileCSV(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(0, actual);
            Assert.AreEqual(0, loaded.Count);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_valid_reference_line_is_accepted()
        {
            // Arrange: контрольний рядок, на основі якого побудовано набір пошкоджених рядків вище
            string path = FilePath("valid.csv");
            File.WriteAllLines(path, new[] { CsvHeader, ValidLine });
            List<Shape> loaded = new List<Shape>();

            // Act
            int actual = Program.ReadFromFileCSV(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(1, actual);
            Assert.AreEqual("Name1", loaded[0].Name);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_only_header()
        {
            // Arrange
            string path = FilePath("header.csv");
            File.WriteAllLines(path, new[] { CsvHeader });
            List<Shape> loaded = new List<Shape>();

            // Act
            int actual = Program.ReadFromFileCSV(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(0, actual);
            Assert.AreEqual(0, loaded.Count);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_empty_file()
        {
            // Arrange
            string path = FilePath("empty.csv");
            File.WriteAllText(path, "");
            List<Shape> loaded = new List<Shape>();

            // Act
            int actual = Program.ReadFromFileCSV(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(0, actual);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_limit_cuts_off_remaining_lines()
        {
            // Arrange
            string path = FilePath("five.csv");
            Program.WriteToFileCSV(CreateShapes(5), path);
            List<Shape> loaded = new List<Shape>();
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileCSV(loaded, path, 3, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(3, actual);
            Assert.AreEqual(3, loaded.Count);
            Assert.AreEqual("S1", loaded[0].Name);
            Assert.AreEqual("S3", loaded[2].Name);
            Assert.AreEqual(before + 3, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_limit_counts_existing_objects()
        {
            // Arrange
            string path = FilePath("five.csv");
            Program.WriteToFileCSV(CreateShapes(5), path);
            List<Shape> target = new List<Shape> { A, B };

            // Act
            int actual = Program.ReadFromFileCSV(target, path, 3, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(1, actual);
            Assert.AreEqual(3, target.Count);
            Assert.AreEqual("S1", target[2].Name);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_storage_already_full()
        {
            // Arrange
            string path = FilePath("test.csv");
            Program.WriteToFileCSV(CreateShapes(2), path);
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileCSV(shapes, path, 3, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(0, actual);
            Assert.AreEqual(3, shapes.Count);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ReadFromFileCSVTest_missing_file()
        {
            // Arrange
            List<Shape> target = new List<Shape> { A };
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileCSV(target, FilePath("missing.csv"), 10, out string error);

            // Assert
            Assert.AreEqual(-1, actual);
            Assert.AreNotEqual("", error);
            Assert.AreEqual(1, target.Count);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }

        /*     WriteToFileJSON     */

        [TestMethod]
        public void WriteToFileJSONTest_array_with_renamed_properties_only()
        {
            // Arrange
            string path = FilePath("test.json");
            List<string> expectedNames = new List<string> { "name", "desc", "coords", "color", "symbol", "curve" };

            // Act
            string error = Program.WriteToFileJSON(shapes, path);

            // Assert
            Assert.AreEqual("", error);
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = doc.RootElement;
            Assert.AreEqual(JsonValueKind.Array, root.ValueKind);
            Assert.AreEqual(3, root.GetArrayLength());

            List<string> actualNames = new List<string>();
            foreach (JsonProperty property in root[0].EnumerateObject())
            {
                actualNames.Add(property.Name);
            }
            CollectionAssert.AreEquivalent(expectedNames, actualNames);
        }

        [TestMethod]
        public void WriteToFileJSONTest_property_values()
        {
            // Arrange
            string path = FilePath("test.json");

            // Act
            Program.WriteToFileJSON(shapes, path);

            // Assert
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement first = doc.RootElement[0];
            Assert.AreEqual("A1", first.GetProperty("name").GetString());
            Assert.AreEqual("First", first.GetProperty("desc").GetString());
            Assert.AreEqual("*", first.GetProperty("symbol").GetString());
            Assert.IsFalse(first.GetProperty("curve").GetBoolean());
            Assert.AreEqual(A.Color.ToString(), first.GetProperty("color").GetString());

            JsonElement coords = first.GetProperty("coords");
            Assert.AreEqual(2, coords.GetArrayLength());
            Assert.AreEqual((short)1, coords[1].GetProperty("Item2").GetInt16());
        }

        [TestMethod]
        public void WriteToFileJSONTest_empty_collection()
        {
            // Arrange
            string path = FilePath("empty.json");

            // Act
            string error = Program.WriteToFileJSON(new List<Shape>(), path);

            // Assert
            Assert.AreEqual("", error);
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
            Assert.AreEqual(JsonValueKind.Array, doc.RootElement.ValueKind);
            Assert.AreEqual(0, doc.RootElement.GetArrayLength());
        }

        [TestMethod]
        public void WriteToFileJSONTest_missing_directory()
        {
            // Arrange
            string path = Path.Combine(dir, "no_such_dir", "test.json");

            // Act
            string error = Program.WriteToFileJSON(shapes, path);

            // Assert
            Assert.AreNotEqual("", error);
            Assert.IsFalse(File.Exists(path));
        }

        [TestMethod]
        public void WriteToFileJSONTest_empty_path()
        {
            // Act
            string error = Program.WriteToFileJSON(shapes, "");

            // Assert
            Assert.AreNotEqual("", error);
        }

        /*     ReadFromFileJSON     */

        [TestMethod]
        public void ReadFromFileJSONTest_round_trip()
        {
            // Arrange
            string path = FilePath("test.json");
            Program.WriteToFileJSON(shapes, path);
            List<Shape> loaded = new List<Shape>();
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileJSON(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(3, actual);
            Assert.AreEqual(3, loaded.Count);
            AssertSameShapes(shapes, loaded);
            Assert.AreEqual(before + 3, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ReadFromFileJSONTest_adds_to_existing_collection()
        {
            // Arrange
            string path = FilePath("test.json");
            Program.WriteToFileJSON(new List<Shape> { A, B }, path);
            List<Shape> target = new List<Shape> { A, B, C };

            // Act
            int actual = Program.ReadFromFileJSON(target, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(2, actual);
            Assert.AreEqual(5, target.Count);
            Assert.AreSame(C, target[2]);
            AssertSameShapes(new List<Shape> { A, B }, target, 3);
        }

        [TestMethod]
        public void ReadFromFileJSONTest_empty_array()
        {
            // Arrange
            string path = FilePath("empty.json");
            File.WriteAllText(path, "[]");
            List<Shape> loaded = new List<Shape>();

            // Act
            int actual = Program.ReadFromFileJSON(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(0, actual);
        }

        [TestMethod]
        public void ReadFromFileJSONTest_missing_properties_use_defaults()
        {
            // Arrange
            string path = FilePath("partial.json");
            File.WriteAllText(path, "[{\"name\":\"Only\"}]");
            List<Shape> loaded = new List<Shape>();

            // Act
            int actual = Program.ReadFromFileJSON(loaded, path, 10, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(1, actual);
            Assert.AreEqual("Only", loaded[0].Name);
            Assert.AreEqual("No description", loaded[0].Description);
            Assert.AreEqual(2, loaded[0].Points.Count);
        }

        [TestMethod]
        public void ReadFromFileJSONTest_visibility_is_not_serialized()
        {
            // Arrange
            string path = FilePath("test.json");
            B.ToggleVisibility();
            Program.WriteToFileJSON(new List<Shape> { B }, path);
            List<Shape> loaded = new List<Shape>();

            // Act
            Program.ReadFromFileJSON(loaded, path, 10, out string error);

            // Assert
            Assert.IsFalse(B.IsVisible);
            Assert.IsTrue(loaded[0].IsVisible);
        }

        [TestMethod]
        public void ReadFromFileJSONTest_limit_cuts_off_remaining_objects()
        {
            // Arrange
            string path = FilePath("three.json");
            Program.WriteToFileJSON(CreateShapes(3), path);
            List<Shape> loaded = new List<Shape>();
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileJSON(loaded, path, 2, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(2, actual);
            Assert.AreEqual(2, loaded.Count);
            Assert.AreEqual("S1", loaded[0].Name);
            Assert.AreEqual("S2", loaded[1].Name);
            Assert.AreEqual(before + 2, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ReadFromFileJSONTest_storage_already_full()
        {
            // Arrange
            string path = FilePath("three.json");
            Program.WriteToFileJSON(CreateShapes(3), path);
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileJSON(shapes, path, 3, out string error);

            // Assert
            Assert.AreEqual("", error);
            Assert.AreEqual(0, actual);
            Assert.AreEqual(3, shapes.Count);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }

        [TestMethod]
        [DataRow("")]                                                   // порожній файл
        [DataRow("not a json")]                                         // не JSON
        [DataRow("[{\"name\":\"Good1\"}")]                              // обірваний JSON
        [DataRow("null")]                                               // немає колекції
        [DataRow("{}")]                                                 // не масив
        [DataRow("[1, 2]")]                                             // елементи не є об'єктами
        [DataRow("[null]")]                                             // порожній елемент
        [DataRow("[{\"name\":\"x\"}]")]                                 // назва коротша за 2 символи
        [DataRow("[{\"name\":\"Good1\",\"coords\":[{\"Item1\":0,\"Item2\":0}]}]")] // менше двох точок
        [DataRow("[{\"name\":\"Good1\",\"color\":\"Unknown\"}]")]       // невідомий колір
        [DataRow("[{\"name\":\"Good1\",\"color\":99}]")]                // колір поза діапазоном
        [DataRow("[{\"name\":\"Good1\",\"curve\":\"yes\"}]")]           // неправильний тип значення
        public void ReadFromFileJSONTest_invalid_content(string content)
        {
            // Arrange
            string path = FilePath("broken.json");
            File.WriteAllText(path, content);
            List<Shape> target = new List<Shape> { A };
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileJSON(target, path, 10, out string error);

            // Assert
            Assert.AreEqual(-1, actual);
            Assert.AreNotEqual("", error);
            Assert.AreEqual(1, target.Count);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ReadFromFileJSONTest_invalid_second_object_rejects_whole_collection()
        {
            // Arrange: перший об'єкт коректний, у другого назва скорочена до одного символу
            string path = FilePath("test.json");
            Program.WriteToFileJSON(new List<Shape> { A, B }, path);
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"B1\"", "\"x\""));
            List<Shape> target = new List<Shape>();
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileJSON(target, path, 10, out string error);

            // Assert
            Assert.AreEqual(-1, actual);
            Assert.AreNotEqual("", error);
            Assert.AreEqual(0, target.Count);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ReadFromFileJSONTest_missing_file()
        {
            // Arrange
            List<Shape> target = new List<Shape> { A };
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ReadFromFileJSON(target, FilePath("missing.json"), 10, out string error);

            // Assert
            Assert.AreEqual(-1, actual);
            Assert.AreNotEqual("", error);
            Assert.AreEqual(1, target.Count);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }

        /*     ClearShapes     */

        [TestMethod]
        public void ClearShapesTest_removes_all_and_decrements_counter()
        {
            // Arrange
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ClearShapes(shapes);

            // Assert
            Assert.AreEqual(3, actual);
            Assert.AreEqual(0, shapes.Count);
            Assert.AreEqual(before - 3, (int)Shape.ShapeCount);
        }

        [TestMethod]
        public void ClearShapesTest_empty_list()
        {
            // Arrange
            int before = Shape.ShapeCount;

            // Act
            int actual = Program.ClearShapes(new List<Shape>());

            // Assert
            Assert.AreEqual(0, actual);
            Assert.AreEqual(before, (int)Shape.ShapeCount);
        }
    }
}
