namespace Sandspire.Contracts
{
    /// <summary>A successful load, an invalid-content diagnostic, or an unsuccessful default.</summary>
    public readonly struct ContentLoadResult<T>
    {
        private readonly T _value;

        public bool IsSuccess { get; }
        public bool IsInvalidContent { get; }
        public string SourceLabel { get; }

        /// <summary>The diagnostic field location, or null when unavailable.</summary>
        public string FieldLocation { get; }

        public string Message { get; }

        private ContentLoadResult(T value)
        {
            _value = value;
            IsSuccess = true;
            IsInvalidContent = false;
            SourceLabel = null;
            FieldLocation = null;
            Message = null;
        }

        private ContentLoadResult(string sourceLabel, string fieldLocation, string message)
        {
            _value = default;
            IsSuccess = false;
            IsInvalidContent = true;
            SourceLabel = sourceLabel;
            FieldLocation = fieldLocation;
            Message = message;
        }

        public static ContentLoadResult<T> Success(T value)
        {
            return new ContentLoadResult<T>(value);
        }

        public static ContentLoadResult<T> InvalidContent(string sourceLabel, string fieldLocation, string message)
        {
            return new ContentLoadResult<T>(sourceLabel, fieldLocation, message);
        }

        /// <summary>Returns true with the typed payload on success. Otherwise value is default.</summary>
        public bool TryGetValue(out T value)
        {
            value = _value;
            return IsSuccess;
        }
    }
}
