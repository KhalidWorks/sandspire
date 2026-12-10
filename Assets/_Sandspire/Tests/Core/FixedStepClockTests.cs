using System;
using NUnit.Framework;
using Sandspire.Foundation;
namespace Sandspire.Tests.Core
{
    public sealed class FixedStepClockTests
    {
        private const double Step = 1.0 / 120.0;
        private const double HalfStep = Step / 2;
        private const double Tolerance = 1e-15;
        [Test]
        public void FrameCadence_ExecutesFixedSteps()
        {
            var log = new RecordingLog();
            var clock = new FixedStepClock(log);
            Assert.That(FixedStepClock.StepSeconds, Is.EqualTo(Step));
            Assert.That(clock.Advance(1.0 / 60), Is.EqualTo(2));
            Assert.That(clock.InterpolationFraction, Is.Zero);
            Assert.That(clock.Advance(1.0 / 30), Is.EqualTo(4));
            Assert.That(clock.InterpolationFraction, Is.Zero);
            Assert.That(clock.Advance(0.05), Is.EqualTo(6));
            Assert.That(clock.InterpolationFraction, Is.Zero);
            Assert.That(log.Calls, Is.Zero);
        }
        [Test]
        public void PartialFrames_PreserveFractionUntilStep()
        {
            var log = new RecordingLog();
            var clock = new FixedStepClock(log);
            double belowHalf = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(HalfStep) - 1);
            Assert.That(clock.Advance(HalfStep), Is.Zero);
            Assert.That(clock.Advance(0), Is.Zero);
            Assert.That(clock.InterpolationFraction, Is.EqualTo(0.5));
            Assert.That(clock.Advance(belowHalf), Is.Zero);
            Assert.That(clock.InterpolationFraction, Is.LessThan(1.0));
            Assert.That(clock.Advance(0), Is.Zero);
            Assert.That(clock.Advance(HalfStep), Is.EqualTo(1));
            Assert.That(clock.InterpolationFraction, Is.EqualTo(0.5).Within(Tolerance));
            Assert.That(log.Calls, Is.Zero);
        }
        [Test]
        public void LongFrame_DropsTimeAboveAdmissionLimit()
        {
            var log = new RecordingLog();
            var clock = new FixedStepClock(log);
            Assert.That(clock.Advance(0.1), Is.EqualTo(6));
            Assert.That(log.Seconds, Is.EqualTo(0.05).Within(Tolerance));
            Assert.That(clock.InterpolationFraction, Is.Zero);
            Assert.That(clock.Advance(0), Is.Zero);
            Assert.That(log.Calls, Is.EqualTo(1));
        }
        [Test]
        public void StepCap_DropsWholeTicksAndRetainsFraction()
        {
            var log = new RecordingLog();
            var clock = new FixedStepClock(log, stepCap: 4);
            Assert.That(clock.Advance(HalfStep), Is.Zero);
            Assert.That(log.Calls, Is.Zero);
            Assert.That(clock.Advance(0.1), Is.EqualTo(4));
            Assert.That(log.Calls, Is.EqualTo(1));
            Assert.That(log.Seconds, Is.EqualTo(0.05 + 2 * Step).Within(Tolerance));
            Assert.That(clock.InterpolationFraction, Is.EqualTo(0.5));
            Assert.That(clock.Advance(HalfStep), Is.EqualTo(1));
            Assert.That(clock.InterpolationFraction, Is.Zero);
            Assert.That(log.Calls, Is.EqualTo(1));
        }

        [Test]
        public void InvalidElapsed_LeavesClockAndLogUntouched()
        {
            var log = new RecordingLog();
            var clock = new FixedStepClock(log);
            clock.Advance(HalfStep);
            foreach (double elapsed in new[] { -Step, double.NaN, double.NegativeInfinity, double.PositiveInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(elapsed));
                Assert.That(clock.InterpolationFraction, Is.EqualTo(0.5));
                Assert.That(log.Calls, Is.Zero);
            }
        }

        [Test]
        public void WarmedAdvance_AllocatesZeroBytes()
        {
            var clock = new FixedStepClock(new RecordingLog());
            clock.Advance(Step);
            clock.Advance(0.1);
            long before = GC.GetAllocatedBytesForCurrentThread();
            clock.Advance(Step);
            clock.Advance(0.1);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
        }

        [Test]
        public void Pause_FreezesStopAndAccumulator()
        {
            var log = new RecordingLog();
            int calls = 0;
            double Identity(double seconds) { calls++; return seconds; }
            var clock = new FixedStepClock(log, convertAdmittedSeconds: Identity);
            Assert.That(clock.Advance(HalfStep), Is.Zero);
            calls = 0;
            clock.RequestHitStop(0.0625);

            Assert.That(clock.Advance(0.125, isPaused: true), Is.Zero);
            Assert.That(clock.InterpolationFraction, Is.EqualTo(0.5));
            Assert.That(calls, Is.Zero);
            Assert.That(log.Calls, Is.Zero);
            Assert.That(clock.Advance(0.0625), Is.Zero);
            Assert.That(clock.InterpolationFraction, Is.EqualTo(0.5));
            Assert.That(calls, Is.Zero);
            Assert.That(log.Calls, Is.Zero);
            Assert.That(clock.Advance(HalfStep), Is.EqualTo(1));
            Assert.That(clock.InterpolationFraction, Is.Zero);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(log.Calls, Is.Zero);
        }

        [Test]
        public void HitStop_TransformsOnlyAdmittedRemainder()
        {
            var log = new RecordingLog();
            int calls = 0;
            double admitted = 0;
            double HalfSpeed(double seconds)
            {
                calls++;
                admitted = seconds;
                return seconds / 2;
            }
            var clock = new FixedStepClock(log, convertAdmittedSeconds: HalfSpeed);
            Assert.That(clock.Advance(Step), Is.Zero);
            calls = 0;
            admitted = 0;
            clock.RequestHitStop(0.0625);
            clock.RequestHitStop(0.03125);

            Assert.That(clock.Advance(0.125), Is.EqualTo(3));
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(admitted, Is.EqualTo(0.05));
            Assert.That(clock.InterpolationFraction, Is.EqualTo(0.5).Within(Tolerance));
            Assert.That(log.Calls, Is.EqualTo(1));
            Assert.That(log.Seconds, Is.EqualTo(0.0125).Within(Tolerance));
        }

        [Test]
        public void WarmedConversion_AllocatesZeroBytes()
        {
            var clock = new FixedStepClock(new RecordingLog(), convertAdmittedSeconds: static seconds => seconds / 2);
            clock.Advance(2 * Step);
            long before = GC.GetAllocatedBytesForCurrentThread();
            int steps = clock.Advance(2 * Step);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(steps, Is.EqualTo(1));
            Assert.That(allocated, Is.Zero);
        }

        private sealed class RecordingLog : ISimulationLog
        {
            public int Calls { get; private set; }
            public double Seconds { get; private set; }
            public void RecordCapacityOverflow(in SimulationCapacityOverflow overflow) { }
            public void RecordSimulationOverrun(double discardedSeconds) { Calls++; Seconds = discardedSeconds; }
        }
    }
}
