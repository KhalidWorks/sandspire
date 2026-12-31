using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    internal sealed class ContentMappingInput
    {
        internal const string TowerId = @"T(0[1-9]|10)";
        internal const string RoomId = TowerId + @"-(0[1-9]|1[0-2])";
        internal const string EnemyId = @"E(0[1-9]|1[0-9]|2[0-8])";
        internal const string LocalizationKey = @"[a-z][a-z0-9_]{0,63}";
        private readonly JObject _object;
        private readonly HashSet<string> _consumed = new HashSet<string>(StringComparer.Ordinal);

        internal ContentMappingInput(JToken token) =>
            _object = token as JObject ?? throw Error(token, "Use a JSON object.");

        internal ContentMappingInput Object(string name) => new ContentMappingInput(Field(name));
        internal int Count => _object.Count;
        internal ContentMappingException Error(string message) => Error(_object, message);

        internal JToken Field(string name, bool optional = false)
        {
            if (_object.TryGetValue(name, StringComparison.Ordinal, out var token))
            {
                _consumed.Add(name);
                return token;
            }

            if (optional) return null;
            string path = _object.Path;
            throw new ContentMappingException(path.Length == 0 ? name : path + "." + name,
                $"Add the required field '{name}'.");
        }

        internal T Complete<T>(T value)
        {
            foreach (var property in _object.Properties())
                if (!_consumed.Contains(property.Name))
                    throw Error(property, $"Remove or correct the unrecognized field '{property.Name}'.");
            return value;
        }

        internal JArray Array(string name, int min = 0, int max = int.MaxValue) => Array(Field(name), min, max);
        internal static JArray Array(JToken token, int min, int max = int.MaxValue) =>
            token is JArray array && array.Count >= min && array.Count <= max
                ? array : throw Error(token, $"Use an array with {min} to {max} entries.");

        internal static string Text(JToken token) => token.Type == JTokenType.String
            ? token.Value<string>() : throw Error(token, "Use a JSON string.");

        internal static string Match(JToken token, string pattern) =>
            Regex.IsMatch(Text(token), @"\A(?:" + pattern + @")\z", RegexOptions.CultureInvariant)
                ? Text(token) : throw Error(token, $"Use a value matching '{pattern}'.");

        internal static ContentId Id(JToken token, string pattern) => new ContentId(Match(token, pattern));
        internal static string Choice(JToken token, params string[] options) =>
            options.Contains(Text(token), StringComparer.Ordinal) ? Text(token)
                : throw Error(token, $"Use one of: {string.Join(", ", options)}.");

        internal static ContentMappingException Error(JToken token, string message) =>
            new ContentMappingException(token.Path.Length == 0 ? "$" : token.Path, message);
    }
}
