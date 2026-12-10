using System;

namespace Sandspire.Foundation
{
    public readonly struct EventId : IEquatable<EventId>, IComparable<EventId>
    {
        public (RoomInstanceId Room, string Token) Attempt { get; }
        public int StepSequence { get; }
        public int EventSequence { get; }
        public bool IsValid => Attempt.Room.IsValid && !string.IsNullOrWhiteSpace(Attempt.Token);

        public EventId((RoomInstanceId Room, string Token) attempt, int stepSequence, int eventSequence)
        {
            if (!attempt.Room.IsValid || string.IsNullOrWhiteSpace(attempt.Token))
                throw new ArgumentException("Invalid attempt.", nameof(attempt));
            if (stepSequence < 0) throw new ArgumentOutOfRangeException(nameof(stepSequence));
            if (eventSequence < 0) throw new ArgumentOutOfRangeException(nameof(eventSequence));
            Attempt = attempt;
            StepSequence = stepSequence;
            EventSequence = eventSequence;
        }

        public bool Equals(EventId other) => Attempt.Room.Equals(other.Attempt.Room)
            && StringComparer.Ordinal.Equals(Attempt.Token, other.Attempt.Token)
            && StepSequence == other.StepSequence && EventSequence == other.EventSequence;
        public override bool Equals(object obj) => obj is EventId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Attempt.Room, Attempt.Token, StepSequence, EventSequence);
        public int CompareTo(EventId other)
        {
            int result = Attempt.Room.CompareTo(other.Attempt.Room);
            if (result != 0) return result;
            result = StringComparer.Ordinal.Compare(Attempt.Token, other.Attempt.Token);
            if (result != 0) return result;
            result = StepSequence.CompareTo(other.StepSequence);
            return result != 0 ? result : EventSequence.CompareTo(other.EventSequence);
        }
    }
}
