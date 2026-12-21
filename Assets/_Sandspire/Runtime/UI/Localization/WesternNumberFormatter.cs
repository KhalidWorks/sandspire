using System.Globalization;

namespace Sandspire.UI.Localization
{
    public static class WesternNumberFormatter
    {
        public static string Format(int value)
        {
            return value.ToString("D", CultureInfo.InvariantCulture);
        }
    }
}
