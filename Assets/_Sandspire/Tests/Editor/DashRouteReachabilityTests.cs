using System;
using NUnit.Framework;
using Sandspire.Editor;
using Link = Sandspire.Editor.DashRouteReachability.Link;

namespace Sandspire.Tests.Editor
{
    public sealed class DashRouteReachabilityTests
    {
        [Test]
        public void MixedRoute_RespectsLinkDirection()
        {
            var checker = new DashRouteReachability(1.5, 6.5);
            Assert.That(checker.IsReachable(0, 2, new[] { new Link(0, 1, false), new Link(1, 2, true, 3) }),
                Is.True);
            Assert.That(checker.IsReachable(0, 2, new[] { new Link(1, 0, false), new Link(1, 2, true, 3) }),
                Is.False);
            Assert.That(checker.IsReachable(0, 2, new[] { new Link(0, 1, false), new Link(2, 1, true, 3) }),
                Is.False);
        }

        [Test]
        public void DashDistance_UsesInclusiveConfiguredBounds()
        {
            var checker = new DashRouteReachability(1.5, 6.5);
            Assert.That(checker.IsReachable(0, 1, new[] { new Link(0, 1, true, 1.5) }), Is.True);
            Assert.That(checker.IsReachable(0, 1, new[] { new Link(0, 1, true, 6.5) }), Is.True);
            Assert.That(checker.IsReachable(0, 1, new[] { new Link(0, 1, true, 1.49) }), Is.False);
            var link = new[] { new Link(0, 1, true, 6.51) };
            Assert.That(checker.IsReachable(0, 1, link), Is.False);
            Assert.That(new DashRouteReachability(2, 7).IsReachable(0, 1, link), Is.True);
        }

        [Test]
        public void CyclicGraph_FindsReachableExitAndRejectsDisconnectedExit()
        {
            var checker = new DashRouteReachability(1.5, 6.5);
            var cycle = new[] { new Link(0, 1, false), new Link(1, 0, false) };
            var route = new[] { cycle[0], cycle[1], new Link(1, 2, false) };
            Assert.That(checker.IsReachable(0, 2, route), Is.True);
            Assert.That(checker.IsReachable(0, 2, cycle), Is.False);
        }

        [Test]
        public void StartIsExit_IsReachableWithoutLinks()
        {
            Assert.That(new DashRouteReachability(1.5, 6.5).IsReachable(0, 0, Array.Empty<Link>()), Is.True);
        }

        [Test]
        public void InvalidRangeOrDashDistance_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DashRouteReachability(2, 1));
            foreach (double value in new[] { -1, double.NaN, double.NegativeInfinity, double.PositiveInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => new DashRouteReachability(value, 6.5));
                Assert.Throws<ArgumentOutOfRangeException>(() => new DashRouteReachability(1.5, value));
                var checker = new DashRouteReachability(1.5, 6.5);
                Assert.Throws<ArgumentOutOfRangeException>(
                    () => checker.IsReachable(0, 0, new[] { new Link(1, 2, true, value) }));
            }
        }
    }
}
