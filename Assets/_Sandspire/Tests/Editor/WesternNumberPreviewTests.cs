using System.Globalization;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class WesternNumberPreviewTests
    {
        [TestCase("ar-SA")]
        [TestCase("en-US")]
        public void PreviewFormatsSignedCountUsingWesternDigits(string cultureName)
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
                Assert.That(WesternNumberPreview.Format(1234567), Is.EqualTo("1234567"));
                Assert.That(WesternNumberPreview.Format(-1234567), Is.EqualTo("-1234567"));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [TestCase("ar-SA")]
        [TestCase("en-US")]
        public void PreviewFormatsZeroUsingWesternDigits(string cultureName)
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
                Assert.That(WesternNumberPreview.Format(0), Is.EqualTo("0"));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [TestCase("ar-SA")]
        [TestCase("en-US")]
        public void PreviewFormatsSignedMinimumUsingWesternDigits(string cultureName)
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
                Assert.That(WesternNumberPreview.Format(int.MinValue), Is.EqualTo("-2147483648"));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }
    }
}
