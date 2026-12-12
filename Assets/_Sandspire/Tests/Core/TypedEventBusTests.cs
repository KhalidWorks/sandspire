using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Contracts;
using Unity.PerformanceTesting;
using UnityEngine.TestTools.Constraints;
using AllocationIs = UnityEngine.TestTools.Constraints.Is;
using Is = NUnit.Framework.Is;

namespace Sandspire.Tests.Core
{
    public sealed class TypedEventBusTests
    {
        private readonly struct Value
        {
            public readonly int Number;
            public Value(int number) => Number = number;
        }
        private readonly struct Marker<T> where T : unmanaged { }
        [Test]
        public void Dispatch_UsesExplicitOrderAndIsolatesPayloadTypes()
        {
            var bus = new TypedEventBus();
            var trace = new List<int>();
            var value = new Value(7);
            bus.Subscribe<Value>(30, copy => trace.Add(copy.Number + 30));
            bus.Subscribe<Value>(10, copy => { trace.Add(copy.Number + 10); value = new Value(99); });
            bus.Dispatch(default(Marker<int>));
            Assert.That(trace, Is.Empty);
            bus.Subscribe<Marker<int>>(20, _ => trace.Add(20));
            bus.Dispatch(value);
            Assert.That(trace, Is.EqualTo(new[] { 17, 37 }));
            bus.Dispatch(default(Marker<int>));
            Assert.That(trace, Is.EqualTo(new[] { 17, 37, 20 }));
        }
        [Test]
        public void ScopeExit_RemovesOnlyOwnedSubscriptions()
        {
            var bus = new TypedEventBus();
            var trace = new List<int>();
            bus.Subscribe<Value>(30, _ => trace.Add(30));
            var old = bus.Subscribe<Value>(20, _ => trace.Add(20));
            var other = bus.Subscribe<Marker<int>>(10, _ => trace.Add(-10));
            bus.Subscribe<Value>(10, _ => trace.Add(10));
            old.Dispose();
            other.Dispose();
            bus.Dispatch(default(Value));
            bus.Dispatch(default(Marker<int>));
            bus.Subscribe<Value>(20, _ => trace.Add(21));
            old.Dispose();
            bus.Dispatch(default(Value));
            Assert.That(trace, Is.EqualTo(new[] { 10, 30, 10, 21, 30 }));
        }
        [Test]
        public void Registration_RejectsOverflowAndDuplicateOrder()
        {
            var bus = new TypedEventBus();
            var trace = new List<int>();
            RegisterTypes<int>(bus, _ => trace.Add(0));
            RegisterTypes<byte>(bus, _ => { });
            RegisterTypes<short>(bus, _ => { });
            RegisterTypes<long>(bus, _ => { });
            RegisterTypes<decimal>(bus, _ => trace.Add(5));
            Assert.Throws<ArgumentException>(() => bus.Subscribe<Marker<int>>(0, _ => trace.Add(-1)));
            for (int order = 4; order > 0; order--)
            {
                int capturedOrder = order;
                bus.Subscribe<Marker<int>>(order, _ => trace.Add(capturedOrder));
            }
            Assert.Throws<InvalidOperationException>(() => bus.Subscribe<Marker<int>>(5, _ => trace.Add(-1)));
            Assert.Throws<InvalidOperationException>(() => bus.Subscribe<Value>(0, _ => trace.Add(-1)));
            bus.Dispatch(default(Marker<int>));
            bus.Dispatch(default(Marker<decimal>));
            Assert.That(trace, Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5 }));
        }
        private static void RegisterTypes<T>(TypedEventBus bus, Action<Marker<T>> callback) where T : unmanaged
        {
            bus.Subscribe<Marker<(T, byte)>>(0, _ => { });
            bus.Subscribe<Marker<(T, short)>>(0, _ => { });
            bus.Subscribe<Marker<(T, int)>>(0, _ => { });
            bus.Subscribe<Marker<(T, long)>>(0, _ => { });
            bus.Subscribe<Marker<(T, decimal)>>(0, _ => { });
            bus.Subscribe(0, callback);
        }
        [Test, Performance]
        public void Dispatch_SteadyStateAllocatesZeroBytes()
        {
            var bus = new TypedEventBus();
            var payloads = (Value: new Value(7), Marker: default(Marker<int>));
            bus.Subscribe<Value>(0, _ => { });
            bus.Subscribe<Marker<int>>(0, _ => { });
            TestDelegate control = () => GC.KeepAlive(new byte[256]);
            TestDelegate work = () =>
            {
                for (int i = 0; i < 1000; i++)
                {
                    bus.Dispatch(payloads.Value);
                    bus.Dispatch(payloads.Marker);
                }
            };
            work();
            Assert.That(control, AllocationIs.AllocatingGCMemory());
            Assert.That(work, AllocationIs.Not.AllocatingGCMemory());
            Measure.Method(work.Invoke).SampleGroup("Typed event dispatch").WarmupCount(1)
                .MeasurementCount(5).IterationsPerMeasurement(1).GC().Run();
        }
    }
}
