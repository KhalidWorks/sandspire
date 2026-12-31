using Newtonsoft.Json.Linq;

namespace Sandspire.Content
{
    public sealed class ContentJsonDocument
    {
        public enum ValueKind
        {
            Missing, Object, Array, Integer, Float, String, Boolean, Null
        }

        private readonly JObject _root;
        internal JObject Root => _root;

        internal ContentJsonDocument(JObject root)
        {
            _root = root;
        }

        /// <summary>Looks up a case-sensitive field or array element by JSON path.</summary>
        public ValueKind GetKind(string path) => _root.SelectToken(path)?.Type switch
        {
            JTokenType.Object => ValueKind.Object,
            JTokenType.Array => ValueKind.Array,
            JTokenType.Integer => ValueKind.Integer,
            JTokenType.Float => ValueKind.Float,
            JTokenType.String => ValueKind.String,
            JTokenType.Boolean => ValueKind.Boolean,
            JTokenType.Null => ValueKind.Null,
            _ => ValueKind.Missing
        };

        /// <summary>Returns the original string value at a JSON path, or null for other kinds.</summary>
        public string GetString(string path)
        {
            JToken token = _root.SelectToken(path);
            return token?.Type == JTokenType.String ? (string)token : null;
        }
    }
}
