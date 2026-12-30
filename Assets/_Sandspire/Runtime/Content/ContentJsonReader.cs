using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sandspire.Contracts;

namespace Sandspire.Content
{
    public static class ContentJsonReader
    {
        public static ContentLoadResult<ContentJsonDocument> Read(ContentLoadRequest request)
        {
            using var text = new StringReader(request.Text ?? string.Empty);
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

                // JsonTextReader can silently consume a raw NUL as padding.
                if (request.Text.IndexOf('\0') >= 0)
                    return ContentLoadResult<ContentJsonDocument>.InvalidContent(
                        request.SourceLabel, "$", "Remove the raw NUL character from the JSON document.");

                return ContentLoadResult<ContentJsonDocument>.Success(new ContentJsonDocument(document));
            }
            catch (JsonReaderException exception)
            {
                string field = string.IsNullOrEmpty(exception.Path) ? "$" : exception.Path;
                return ContentLoadResult<ContentJsonDocument>.InvalidContent(
                    request.SourceLabel, field, exception.Message);
            }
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
