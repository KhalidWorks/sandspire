namespace Sandspire.Contracts
{
    /// <summary>Caller-provided content and its diagnostic source label.</summary>
    public readonly struct ContentLoadRequest
    {
        public string Text { get; }

        /// <summary>Describes the source for diagnostics only.</summary>
        public string SourceLabel { get; }

        public ContentLoadRequest(string text, string sourceLabel)
        {
            Text = text;
            SourceLabel = sourceLabel;
        }
    }
}
