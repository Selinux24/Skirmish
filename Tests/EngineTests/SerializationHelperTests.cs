using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Runtime.Serialization;

namespace EngineTests
{
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SerializationHelperTests
    {
        const float Tolerance = 1e-3f;

        private string tempFolder;

        [TestInitialize]
        public void Setup()
        {
            tempFolder = Path.Combine(Path.GetTempPath(), "SerializationHelperTests_" + Guid.NewGuid());
            Directory.CreateDirectory(tempFolder);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(tempFolder))
            {
                Directory.Delete(tempFolder, true);
            }
        }

        private static SerializationSample CreateSample()
        {
            return new SerializationSample
            {
                Number = 42,
                Text = "hello",
                Ratio = 0.5,
            };
        }

        [TestMethod]
        public void CompressAndDecompress_RoundTrip()
        {
            SerializationSample sample = CreateSample();

            byte[] compressed = sample.Compress();
            Assert.IsNotNull(compressed);
            Assert.IsGreaterThan(0, compressed.Length);

            SerializationSample restored = compressed.Decompress<SerializationSample>();
            Assert.IsNotNull(restored);
            Assert.AreEqual(sample.Number, restored.Number);
            Assert.AreEqual(sample.Text, restored.Text);
            Assert.AreEqual(sample.Ratio, restored.Ratio, Tolerance);
        }

        [TestMethod]
        public void SerializeJsonAndDeserializeJson_RoundTrip()
        {
            SerializationSample sample = CreateSample();

            byte[] json = sample.SerializeJson();
            Assert.IsNotNull(json);
            Assert.IsGreaterThan(0, json.Length);

            SerializationSample restored = json.DeserializeJson<SerializationSample>();
            Assert.AreEqual(sample.Number, restored.Number);
            Assert.AreEqual(sample.Text, restored.Text);
        }

        [TestMethod]
        public void SerializeJsonToStream_ProducesReadableStream()
        {
            SerializationSample sample = CreateSample();

            using MemoryStream stream = sample.SerializeJsonToStream();
            Assert.IsNotNull(stream);
            Assert.IsGreaterThan(0, stream.Length);

            SerializationSample restored = stream.DeserializeJsonFromStream<SerializationSample>();
            Assert.AreEqual(sample.Text, restored.Text);
        }

        [TestMethod]
        public void SerializeJsonToFileAndDeserializeJsonFromFile_RoundTrip()
        {
            SerializationSample sample = CreateSample();
            string fileName = Path.Combine(tempFolder, "sample.json");

            sample.SerializeJsonToFile(fileName);
            Assert.IsTrue(File.Exists(fileName));

            SerializationSample restored = SerializationHelper.DeserializeJsonFromFile<SerializationSample>(fileName);
            Assert.AreEqual(sample.Number, restored.Number);
            Assert.AreEqual(sample.Text, restored.Text);
        }

        [TestMethod]
        public void SerializeXmlAndDeserializeXml_RoundTrip()
        {
            SerializationSample sample = CreateSample();

            byte[] xml = sample.SerializeXml();
            Assert.IsNotNull(xml);
            Assert.IsGreaterThan(0, xml.Length);

            SerializationSample restored = xml.DeserializeXml<SerializationSample>();
            Assert.AreEqual(sample.Number, restored.Number);
            Assert.AreEqual(sample.Text, restored.Text);
        }

        [TestMethod]
        public void SerializeXmlToStream_ProducesReadableStream()
        {
            SerializationSample sample = CreateSample();

            using MemoryStream stream = sample.SerializeXmlToStream();
            Assert.IsNotNull(stream);
            Assert.IsGreaterThan(0, stream.Length);

            SerializationSample restored = stream.DeserializeXmlFromStream<SerializationSample>();
            Assert.AreEqual(sample.Text, restored.Text);
        }

        [TestMethod]
        public void SerializeXmlToFileAndDeserializeXmlFromFile_RoundTrip()
        {
            SerializationSample sample = CreateSample();
            string fileName = Path.Combine(tempFolder, "sample.xml");

            sample.SerializeXmlToFile(fileName);
            Assert.IsTrue(File.Exists(fileName));

            SerializationSample restored = SerializationHelper.DeserializeXmlFromFile<SerializationSample>(fileName);
            Assert.AreEqual(sample.Number, restored.Number);
            Assert.AreEqual(sample.Text, restored.Text);
        }

        [TestMethod]
        public void SerializeToFile_UsesJsonByDefault()
        {
            SerializationSample sample = CreateSample();
            string fileName = Path.Combine(tempFolder, "sample.dat");

            sample.SerializeToFile(fileName);
            Assert.IsTrue(File.Exists(fileName));

            SerializationSample restored = SerializationHelper.DeserializeFromFile<SerializationSample>(fileName);
            Assert.AreEqual(sample.Text, restored.Text);
        }

        [TestMethod]
        public void SerializeToFile_UsesXmlWhenExtensionIsXml()
        {
            SerializationSample sample = CreateSample();
            string fileName = Path.Combine(tempFolder, "sample.xml");

            sample.SerializeToFile(fileName);
            Assert.IsTrue(File.Exists(fileName));

            SerializationSample restored = SerializationHelper.DeserializeFromFile<SerializationSample>(fileName);
            Assert.AreEqual(sample.Text, restored.Text);
        }

#pragma warning disable SYSLIB0050
        [TestMethod]
        public void GetValue_FromSerializationInfo_ReturnsTypedValue()
        {
            var info = new SerializationInfo(typeof(SerializationSample), new FormatterConverter());
            info.AddValue("count", 42);
            info.AddValue("label", (object)"value");

            Assert.AreEqual(42, info.GetValue<int>("count"));
            Assert.AreEqual("value", info.GetValue<string>("label"));
        }
#pragma warning restore SYSLIB0050
    }

    public class SerializationSample
    {
        public int Number { get; set; }
        public string Text { get; set; }
        public double Ratio { get; set; }
    }

#pragma warning disable SYSLIB0050
    public sealed class FormatterConverter : IFormatterConverter
    {
        public object Convert(object value, Type type) => System.Convert.ChangeType(value, type);

        public object Convert(object value, TypeCode type) => System.Convert.ChangeType(value, type);

        public static object ConvertTo(Type type, object value) => System.Convert.ChangeType(value, type);

        public bool ToBoolean(object value) => System.Convert.ToBoolean(value);

        public byte ToByte(object value) => System.Convert.ToByte(value);

        public char ToChar(object value) => System.Convert.ToChar(value);

        public DateTime ToDateTime(object value) => System.Convert.ToDateTime(value);

        public decimal ToDecimal(object value) => System.Convert.ToDecimal(value);

        public double ToDouble(object value) => System.Convert.ToDouble(value);

        public short ToInt16(object value) => System.Convert.ToInt16(value);

        public int ToInt32(object value) => System.Convert.ToInt32(value);

        public long ToInt64(object value) => System.Convert.ToInt64(value);

        public sbyte ToSByte(object value) => System.Convert.ToSByte(value);

        public float ToSingle(object value) => System.Convert.ToSingle(value);

        public string ToString(object value) => System.Convert.ToString(value);

        public ushort ToUInt16(object value) => System.Convert.ToUInt16(value);

        public uint ToUInt32(object value) => System.Convert.ToUInt32(value);

        public ulong ToUInt64(object value) => System.Convert.ToUInt64(value);
    }
#pragma warning restore SYSLIB0050
}