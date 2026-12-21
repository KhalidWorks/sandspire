using Sandspire.UI.Localization;

namespace Sandspire.Editor
{
    public static class WesternNumberPreview
    {
        public static string Format(int value)
        {
            return WesternNumberFormatter.Format(value);
        }
    }
}
