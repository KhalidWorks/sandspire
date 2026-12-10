using System;

namespace Sandspire.Foundation
{
    public readonly struct EventId : IEquatable<EventId>, IComparable<EventId>
    {
        public RoomAttemptId Attempt { get; }
        public int StepSequence { get; }
        public int EventSequence { get; }
        public bool IsValid => Attempt.IsValid;

        public EventId(RoomAttemptId attempt, int stepSequence, int eventSequence)
        {
            if (!attempt.IsValid)
                throw new ArgumentException("Invalid attempt.", nameof(attempt));
            if (stepSequence < 0) throw new ArgumentOutOfRangeException(nameof(stepSequence));
            if (eventSequence < 0) throw new ArgumentOutOfRangeException(nameof(eventSequence));
            Attempt = attempt;
            StepSequence = stepSequence;
            EventSequence = eventSequence;
        }

        public bool Equals(EventId other) => Attempt.Equals(other.Attempt)
            && StepSequence == other.StepSequence && EventSequence == other.EventSequence;
        public override bool Equals(object obj) => obj is EventId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Attempt, StepSequence, EventSequence);
        public int CompareTo(EventId other)
        {
            int result = Attempt.CompareTo(other.Attempt);
            if (result != 0) return result;
            result = StepSequence.CompareTo(other.StepSequence);
            return result != 0 ? result : EventSequence.CompareTo(other.EventSequence);
        }
    }
}
