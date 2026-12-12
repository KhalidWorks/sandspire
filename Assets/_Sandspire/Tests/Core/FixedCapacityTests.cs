using System;
using NUnit.Framework;
using Sandspire.Foundation;
using Unity.PerformanceTesting;
using UnityEditor.PackageManager;
using UnityEngine.TestTools.Constraints;
using AllocationIs = UnityEngine.TestTools.Constraints.Is;
using Is = NUnit.Framework.Is;

namespace Sandspire.Tests.Core
{
    public sealed class FixedCapacityTests
    {
        [Test]
        public void Buffer_ReportsOverflowAndPreservesFifo()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedBuffer<int>(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedBuffer<int>(-1));
            var buffer = new FixedBuffer<int>(2);
            Assert.That(buffer.Capacity, Is.EqualTo(2));
            Assert.That(buffer.TryEnqueue(1), Is.EqualTo(true));
            Assert.That(buffer.TryEnqueue(2), Is.EqualTo(true));
            Assert.That(buffer.TryEnqueue(3), Is.EqualTo(false));
            Assert.That(buffer.Count, Is.EqualTo(2));
            Assert.That(buffer.TryDequeue(out int first), Is.EqualTo(true));
            Assert.That(first, Is.EqualTo(1));
            Assert.That(buffer.TryEnqueue(3), Is.EqualTo(true));
            Assert.That(buffer.TryDequeue(out int second), Is.EqualTo(true));
            Assert.That(second, Is.EqualTo(2));
            Assert.That(buffer.TryDequeue(out int third), Is.EqualTo(true));
            Assert.That(third, Is.EqualTo(3));
            Assert.That(buffer.TryDequeue(out int empty), Is.EqualTo(false));
            Assert.That(empty, Is.EqualTo(0));
            buffer.TryEnqueue(4);
            buffer.Clear();
            Assert.That(buffer.Count, Is.EqualTo(0));
            Assert.That(buffer.Capacity, Is.EqualTo(2));
            Assert.That(buffer.TryEnqueue(5), Is.EqualTo(true));
            Assert.That(buffer.TryDequeue(out int reused), Is.EqualTo(true));
            Assert.That(reused, Is.EqualTo(5));
        }

        [Test]
        public void Pool_ReportsExhaustionAndRejectsInvalidReturns()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedPool<object>(0, () => new object()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedPool<object>(-1, () => new object()));
            Assert.Throws<ArgumentNullException>(() => new FixedPool<object>(1, null));
            Assert.Throws<ArgumentException>(() => new FixedPool<object>(1, () => null));
            var duplicate = new object();
            Assert.Throws<ArgumentException>(() => new FixedPool<object>(2, () => duplicate));
            int calls = 0;
            var pool = new FixedPool<object>(1, () => { calls++; return new object(); });
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(pool.TryRent(out object original), Is.EqualTo(true));
            Assert.That(pool.TryRent(out object exhausted), Is.EqualTo(false));
            Assert.That(exhausted, Is.EqualTo(null));
            Assert.That(pool.TryReturn(null), Is.EqualTo(false));
            Assert.That(pool.TryReturn(new object()), Is.EqualTo(false));
            Assert.That(pool.TryReturn(original), Is.EqualTo(true));
            Assert.That(pool.TryReturn(original), Is.EqualTo(false));
            Assert.That(pool.TryRent(out object reused), Is.EqualTo(true));
            Assert.That(ReferenceEquals(reused, original), Is.EqualTo(true));
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test, Performance]
        public void FixedCapacity_SteadyStateAllocatesZeroBytes()
        {
            var buffer = new FixedBuffer<object>(1);
            var pool = new FixedPool<object>(1, () => new object());
            var item = new object();
            TestDelegate control = () => GC.KeepAlive(new byte[256]);
            TestDelegate bufferWork = () => BufferWork(buffer, item);
            TestDelegate poolWork = () => PoolWork(pool);
            control();
            bufferWork();
            poolWork();
            Assert.That(control, AllocationIs.AllocatingGCMemory());
            Assert.That(bufferWork, AllocationIs.Not.AllocatingGCMemory());
            Assert.That(poolWork, AllocationIs.Not.AllocatingGCMemory());
            Measure.Method(bufferWork.Invoke).SampleGroup("Buffer allocations")
                .WarmupCount(1).MeasurementCount(5).IterationsPerMeasurement(1).GC().Run();
            Measure.Method(poolWork.Invoke).SampleGroup("Pool allocations")
                .WarmupCount(1).MeasurementCount(5).IterationsPerMeasurement(1).GC().Run();
        }

        private static void BufferWork(FixedBuffer<object> buffer, object item)
        {
            for (int i = 0; i < 1000; i++)
            {
                buffer.TryEnqueue(item);
                buffer.TryEnqueue(item);
                buffer.TryDequeue(out _);
                buffer.TryDequeue(out _);
                buffer.Clear();
            }
        }

        private static void PoolWork(FixedPool<object> pool)
        {
            for (int i = 0; i < 1000; i++)
            {
                pool.TryRent(out object item);
                pool.TryRent(out _);
                pool.TryReturn(item);
            }
        }

        [Test]
        public void LockedPerfReference_ResolvesBuiltInPackage()
        {
            PackageInfo found = null;
            foreach (PackageInfo package in PackageInfo.GetAllRegisteredPackages())
                if (package.name == "com.unity.test-framework.performance") found = package;
            Assert.That(found == null, Is.EqualTo(false));
            Assert.That(found.name, Is.EqualTo("com.unity.test-framework.performance"));
            Assert.That(found.version, Is.EqualTo("6.6.0"));
            Assert.That(found.source, Is.EqualTo(PackageSource.BuiltIn));
            Assert.That(typeof(Measure).Assembly.GetName().Name, Is.EqualTo("Unity.PerformanceTesting"));
        }
    }
}
