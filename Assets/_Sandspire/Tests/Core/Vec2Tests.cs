using NUnit.Framework;
using Sandspire.Foundation;

namespace Sandspire.Tests.Core
{
    public sealed class Vec2Tests
    {
        private const float Tolerance = 0.000001f;

        [Test]
        public void Arithmetic_ComputesComponentsAndDotProduct()
        {
            var a = new Vec2(3f, -4f);
            var b = new Vec2(-2f, 5f);
            Components(a + b, 1f, 1f);
            Components(a - b, 5f, -9f);
            Components(a * 2f, 6f, -8f);
            Components(2f * a, 6f, -8f);
            Components(a + Vec2.Zero, 3f, -4f);
            Components(default(Vec2), Vec2.Zero.X, Vec2.Zero.Y);
            Assert.That(Vec2.Dot(a, b), Is.EqualTo(-26f));
            Assert.That(a.LengthSquared, Is.EqualTo(25f));
            Assert.That(a.Length, Is.EqualTo(5f));
            Assert.That(new Vec2(1e20f, 0f).Length, Is.EqualTo(1e20f));
        }

        [Test]
        public void Normalization_HandlesZeroAndExtremeFiniteInputs()
        {
            Components(Vec2.Zero.Normalized, 0f, 0f);
            UnitDirection(new Vec2(3f, -4f), 0.6f, -0.8f);
            UnitDirection(new Vec2(float.Epsilon, -float.Epsilon), 0.70710678f, -0.70710678f);
            UnitDirection(new Vec2(float.MaxValue, -float.MaxValue), 0.70710678f, -0.70710678f);
        }

        [Test]
        public void Lerp_ClampsAndPreservesEndpoints()
        {
            var a = new Vec2(float.MaxValue, -float.MaxValue);
            var b = new Vec2(-float.MaxValue, float.MaxValue);
            Components(Vec2.Lerp(a, b, -1f), a.X, a.Y);
            Components(Vec2.Lerp(a, b, 0f), a.X, a.Y);
            Components(Vec2.Lerp(a, b, 1f), b.X, b.Y);
            Components(Vec2.Lerp(a, b, 2f), b.X, b.Y);
            Components(Vec2.Lerp(a, b, 0.5f), 0f, 0f);
            var interior = Vec2.Lerp(a, b, 0.25f);
            Assert.That(float.IsInfinity(interior.X) || float.IsNaN(interior.X), Is.False);
            Assert.That(float.IsInfinity(interior.Y) || float.IsNaN(interior.Y), Is.False);
            Assert.That(interior.X, Is.EqualTo(float.MaxValue * 0.5f));
            Assert.That(interior.Y, Is.EqualTo(-float.MaxValue * 0.5f));
        }

        [Test]
        public void Vec2_CompilesInFoundation()
        {
            Assert.That(typeof(Vec2).Assembly.GetName().Name, Is.EqualTo("Sandspire.Foundation"));
        }

        private static void Components(Vec2 value, float x, float y)
        {
            Assert.That(value.X, Is.EqualTo(x));
            Assert.That(value.Y, Is.EqualTo(y));
        }

        private static void UnitDirection(Vec2 input, float x, float y)
        {
            Vec2 result = input.Normalized;
            Assert.That(float.IsInfinity(result.X) || float.IsNaN(result.X), Is.False);
            Assert.That(float.IsInfinity(result.Y) || float.IsNaN(result.Y), Is.False);
            Assert.That(result.X, Is.EqualTo(x).Within(Tolerance));
            Assert.That(result.Y, Is.EqualTo(y).Within(Tolerance));
            Assert.That(result.Length, Is.EqualTo(1f).Within(Tolerance));
        }
    }
}
