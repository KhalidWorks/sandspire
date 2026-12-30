using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sandspire.Contracts;

namespace Sandspire.Content
{
    public static class ContentJsonReader
    {
        private static readonly Regex Lexeme = new Regex(
            @"\G(?:[ \t\r\n]+|[{}\[\]:]|,(?![ \t\r\n]*[}\]])|true|false|null|" +
            @"-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?(?=[ \t\r\n,}\]]|\z)|" +
            @"""(?>[^""\\\x00-\x1F]+|\\(?:[""\\/bfnrt]|u[0-9a-fA-F]{4}))*"")",
            RegexOptions.CultureInvariant);

        public static ContentLoadResult<ContentJsonDocument> Read(ContentLoadRequest request)
        {
            string source = request.Text ?? string.Empty;
            int invalid = FindInvalidLexeme(source);
            // Stop Json.NET at the first invalid lexeme, using its parser state for the diagnostic path.
            using var text = new StringReader(invalid == source.Length ? source : source.Substring(0, invalid) + "@");
            using var reader = new AuthoredReader(text);
            try
            {
                if (!reader.Read() || reader.TokenType != JsonToken.StartObject)
                    throw reader.Error("Expected one JSON object at the root.");

                var document = JObject.Load(reader, new JsonLoadSettings
                {
                    DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
                    LineInfoHandling = LineInfoHandling.Load
                });

                if (reader.Read())
                    throw reader.Error("Remove extra content after the root object.");

                return ContentLoadResult<ContentJsonDocument>.Success(new ContentJsonDocument(document));
            }
            catch (JsonReaderException exception)
            {
                string field = string.IsNullOrEmpty(exception.Path) ? "$" : exception.Path;
                string message = invalid == source.Length ? exception.Message :
                    $"Malformed JSON. Path '{field}', line {exception.LineNumber}, position {exception.LinePosition}.";
                return ContentLoadResult<ContentJsonDocument>.InvalidContent(
                    request.SourceLabel, field, message);
            }
        }

        private static int FindInvalidLexeme(string source)
        {
            int end = 0;
            char previous = '\0';
            for (Match token = Lexeme.Match(source); token.Success; token = token.NextMatch())
            {
                char first = source[token.Index];
                if (first == ',' && previous is '[' or ',')
                    return token.Index;
                if (!char.IsWhiteSpace(first))
                    previous = first;
                end = token.Index + token.Length;
            }
            return end;
        }

        private sealed class AuthoredReader : JsonTextReader
        {
            internal AuthoredReader(StringReader text) : base(text)
            {
                DateParseHandling = DateParseHandling.None;
            }

            public override bool Read()
            {
                if (!base.Read())
                    return false;

                string message = TokenError();
                if (message != null)
                    throw Error(message);
                return true;
            }

            internal JsonReaderException Error(string message)
            {
                IJsonLineInfo position = this;
                if (position.HasLineInfo() && position.LineNumber > 0)
                    message += $" Line {position.LineNumber}, position {position.LinePosition}.";
                return new JsonReaderException(message, Path, position.LineNumber, position.LinePosition, null);
            }

            private string TokenError()
            {
                switch (TokenType)
                {
                    case JsonToken.Comment:
                        return "Remove the JSON comment.";
                    case JsonToken.String:
                    case JsonToken.PropertyName:
                        return QuoteChar == '"' ? null : "Use double quotes for JSON strings and property names.";
                    case JsonToken.StartConstructor:
                        return "Replace the constructor with a JSON value.";
                    case JsonToken.Undefined:
                        return "Replace the undefined or missing value with a JSON value.";
                    case JsonToken.Float:
                        return IsNonFinite() ? "Use a finite JSON number." : null;
                    default:
                        return null;
                }
            }

            private bool IsNonFinite()
            {
                return Value is double number && (double.IsNaN(number) || double.IsInfinity(number));
            }
        }
    }
}
