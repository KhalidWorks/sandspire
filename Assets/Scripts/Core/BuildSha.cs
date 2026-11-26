namespace Sandspire.Core
{

public static class BuildSha
{
    public static bool IsValid(string value)
    {
        if (value == null || value.Length != 40) return false;
        foreach (char c in value)
            if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
        return true;
    }
}
}
