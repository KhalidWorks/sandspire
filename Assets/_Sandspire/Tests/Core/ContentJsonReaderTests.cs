using NUnit.Framework;
using Sandspire.Content;
using Sandspire.Contracts;
using Kind = Sandspire.Content.ContentJsonDocument.ValueKind;

namespace Sandspire.Tests.Core
{
    public sealed class ContentJsonReaderTests
    {
        [Test]
        public void Read_ValidObjectPreservesTokenKinds()
        {
            const string text = "{\"Room\":{\"waves\":[1,1.0,true,null,\"2026-01-01T00:00:00Z\"]},\"room\":false} \n";
            var result = ContentJsonReader.Read(new ContentLoadRequest(text, "fixture"));
            Assert.That(result.TryGetValue(out var document), Is.True);
            Assert.That(document.GetKind("Room"), Is.EqualTo(Kind.Object));
            Assert.That(document.GetKind("room"), Is.EqualTo(Kind.Boolean));
            Assert.That(document.GetKind("ROOM"), Is.EqualTo(Kind.Missing));
            Assert.That(document.GetKind("Room.waves"), Is.EqualTo(Kind.Array));
            Assert.That(document.GetKind("Room.waves[0]"), Is.EqualTo(Kind.Integer));
            Assert.That(document.GetKind("Room.waves[1]"), Is.EqualTo(Kind.Float));
            Assert.That(document.GetKind("Room.waves[3]"), Is.EqualTo(Kind.Null));
            Assert.That(document.GetKind("Room.waves[4]"), Is.EqualTo(Kind.String));
            Assert.That(document.GetString("Room.waves[4]"), Is.EqualTo("2026-01-01T00:00:00Z"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" \t\r\n")]
        [TestCase("[]")]
        [TestCase("1")]
        [TestCase("{\"x\":")]
        [TestCase("{\"x\":[1,2]")]
        [TestCase("{} {}")]
        [TestCase("{}\0")]
        [TestCase("/* before */ {}")]
        [TestCase("{\"x\":[/* inside */ 1]}")]
        [TestCase("{} // after")]
        [TestCase("{'x':1}")]
        [TestCase("{x:1}")]
        [TestCase("{\"x\":'value'}")]
        [TestCase("{\"x\":new Date(1)}")]
        [TestCase("{\"x\":undefined}")]
        [TestCase("{\"x\":[1,,2]}")]
        [TestCase("{\"x\":NaN}")]
        [TestCase("{\"x\":Infinity}")]
        [TestCase("{\"x\":-Infinity}")]
        [TestCase("{\"x\":1e999}")]
        public void Read_InvalidDocumentReturnsFailure(string text)
        {
            var result = ContentJsonReader.Read(new ContentLoadRequest(text, "fixture"));
            Assert.That(result.IsInvalidContent, Is.True);
            Assert.That(result.Message, Is.Not.Empty);
            Assert.That(result.TryGetValue(out _), Is.False);
        }
        [TestCase("{\n  \"waves\":[{\"count\":@}]\n}")]
        [TestCase("{\n  \"waves\":[{\"count\":1,\"count\":2}]\n}")]
        public void Read_NestedFailureReportsSourceAndField(string text)
        {
            const string source = " authored://Rooms/T01-01 ";
            var result = ContentJsonReader.Read(new ContentLoadRequest(text, source));
            Assert.That(result.IsInvalidContent, Is.True);
            Assert.That(result.SourceLabel, Is.EqualTo(source));
            Assert.That(result.FieldLocation, Is.EqualTo("waves[0].count"));
            Assert.That(result.Message, Does.Match(@"line 2, position [1-9][0-9]*"));
        }
    }
}
