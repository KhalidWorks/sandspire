using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Runs
{
    // Composition gives each named consumer only its designated stream.
    public sealed class RoomAttemptLifecycle : ITrainingResetRequester, IEntityIdAllocator
    {
        private readonly RunManager _run;
        private readonly SimulationHost _host;
        private readonly ITrainingResetParticipant[] _reset = new ITrainingResetParticipant[16];
        private readonly DeterministicRng[] _streams = new DeterministicRng[4];
        private int _count;
        private int _spawn;
        internal bool Pending { get; private set; }
        public ulong Seed { get; private set; }
        public DeterministicRng Templates => _streams[0];
        public DeterministicRng Enemies => _streams[1];
        public DeterministicRng Skills => _streams[2];
        public DeterministicRng Rewards => _streams[3];

        internal RoomAttemptLifecycle(RunManager run, SimulationHost host) => (_run, _host) = (run, host);

        public void Enter(int index, ulong? recordedSeed = null, string recordedAttemptToken = null)
        {
            if (_run.Attempt.IsValid) throw new InvalidOperationException("Exit the current room first.");
            var room = new RoomInstanceId(_run.Id, index);
            ulong seed = DeterministicRng.DeriveRoomSeed(_run.Seed, index);
            if (recordedSeed.HasValue && recordedSeed.Value != seed)
                throw new ArgumentException("Recorded room seed differs from the derived seed.", nameof(recordedSeed));
            Begin(new RoomAttemptId(room, recordedAttemptToken ?? _run.NewToken()), seed);
        }

        public void RegisterResetParticipant(ITrainingResetParticipant participant)
        {
            _host.RequireOutsideStep();
            if (participant == null) throw new ArgumentNullException(nameof(participant));
            if (!_run.Attempt.IsValid || _count == _reset.Length)
                throw new InvalidOperationException("No room or no available reset participant slot.");
            _reset[_count++] = participant;
        }

        // Both reset sources coalesce at the same room boundary.
        public void RequestTrainingReset(ITrainingResetRequester.Reason reason) => Pending |= Templates != null;

        public EntityId AllocateEntityId()
        {
            var id = new EntityId(_run.Attempt, _spawn);
            _spawn = checked(_spawn + 1);
            return id;
        }

        internal void ClearRegistrations()
        {
            Array.Clear(_reset, 0, _count);
            _count = 0;
        }

        internal void Invalidate()
        {
            (Pending, _spawn, Seed) = (false, 0, 0UL);
            Array.Clear(_streams, 0, _streams.Length);
        }

        internal RoomAttemptId Retry()
        {
            var attempt = new RoomAttemptId(_run.Attempt.Room, _run.NewToken());
            Begin(attempt, Seed);
            for (int i = 0; i < _count; i++) _reset[i].ResetTraining(attempt);
            return attempt;
        }

        private void Begin(RoomAttemptId attempt, ulong seed)
        {
            _host.SetRoomAttempt(attempt);
            Seed = seed;
            for (int i = 0; i < _streams.Length; i++)
                _streams[i] = new DeterministicRng(DeterministicRng.DeriveStreamSeed(seed, (RoomRngStream)(i + 1)));
        }
    }
}
