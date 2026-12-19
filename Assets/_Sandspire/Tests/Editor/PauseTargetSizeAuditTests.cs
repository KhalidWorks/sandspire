using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class PauseTargetSizeAuditTests
    {
        [Test]
        public void ExactMinimum_OmitsLayoutId()
        {
            var layouts = new[] { new PauseTargetSizeAudit.Layout("exact", 48m, 48m) };

            Assert.That(PauseTargetSizeAudit.FindFailingLayouts(layouts), Is.EqualTo(new string[0]));
        }

        [TestCase(47.99, 60.0)]
        [TestCase(60.0, 47.99)]
        [TestCase(47.99, 47.99)]
        public void UndersizedAxis_ReportsLayoutId(double width, double height)
        {
            var layouts = new[] { new PauseTargetSizeAudit.Layout("small", (decimal)width, (decimal)height) };

            Assert.That(PauseTargetSizeAudit.FindFailingLayouts(layouts), Is.EqualTo(new[] { "small" }));
        }

        [Test]
        public void MissingDimension_ReportsLayoutId()
        {
            var layouts = new[]
            {
                new PauseTargetSizeAudit.Layout("valid", 48.01m, 60m),
                new PauseTargetSizeAudit.Layout("no-width", null, 60m),
                new PauseTargetSizeAudit.Layout("small", 48m, 47.999m),
                new PauseTargetSizeAudit.Layout("no-height", 60m, null),
                new PauseTargetSizeAudit.Layout("neither", null, null),
                new PauseTargetSizeAudit.Layout("exact", 48m, 48m)
            };

            Assert.That(PauseTargetSizeAudit.FindFailingLayouts(layouts),
                Is.EqualTo(new[] { "no-width", "small", "no-height", "neither" }));
        }
    }
}
