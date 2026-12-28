namespace Sandspire.Contracts
{
    /// <summary>Loads typed content from text already acquired by the caller.</summary>
    public interface IContentLoader
    {
        ContentLoadResult<T> Load<T>(ContentLoadRequest request);
    }
}
