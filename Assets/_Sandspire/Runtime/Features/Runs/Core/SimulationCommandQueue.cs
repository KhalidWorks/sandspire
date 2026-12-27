using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Runs
{
    internal sealed class SimulationCommandQueue
    {
        private const int Capacity = 32;
        private const int InputSourceId = 3; // Event bus partitions occupy 1 and 2.
        private readonly FixedBuffer<SimCommand> _gameplay = new FixedBuffer<SimCommand>(Capacity);
        private readonly FixedBuffer<SimCommand> _controls = new FixedBuffer<SimCommand>(Capacity);
        private readonly ISimulationLog _log;
        private readonly SimulationHost.CommandRoutes _routes;

        private readonly IMeasurementProbe _probe;
        private WalkIntent _walk;

        public SimulationCommandQueue(ISimulationLog log, SimulationHost.CommandRoutes routes)
        {
            _log = log;
            _routes = routes;
            _probe = routes.Probe;
        }

        public bool TryEnqueue(SimCommand command, bool control)
        {
            int count = _gameplay.Count + _controls.Count;
            if (count < Capacity)
                return (control ? _controls : _gameplay).TryEnqueue(command);

            _log.RecordCapacityOverflow(new SimulationCapacityOverflow(InputSourceId, Capacity, count + 1));
            return false;
        }

        public bool TryTakeControl(out SimCommand command) => _controls.TryDequeue(out command);
        public void ClearGameplay()
        {
            RejectPending(_gameplay);
            if (_walk == WalkIntent.Neutral) return;
            _walk = WalkIntent.Neutral;
            _routes.Walk(_walk);
        }

        private void RejectPending(FixedBuffer<SimCommand> queue)
        {
            while (queue.TryDequeue(out var command)) Reject(command);
        }

        public void Reject(SimCommand command) => _probe?.MarkRejected(command.SampleId, command.Kind);
        public void MarkApplied(SimCommand command) => _probe?.MarkApplied(command.SampleId, command.Kind);

        public void Clear()
        {
            ClearGameplay();
            RejectPending(_controls);
        }

        public void ApplyGameplay()
        {
            int count = _gameplay.Count;
            for (int i = 0; i < count && _gameplay.TryDequeue(out var command); i++)
                Apply(command);
        }

        private void Apply(SimCommand command)
        {
            switch (command.Kind)
            {
                case SimCommandKind.Walk:
                    _walk = command.Walk;
                    _routes.Walk(_walk);
                    break;
                case SimCommandKind.Recenter: _routes.Recenter(); break;
                default: _routes.Aim(command); return;
            }
            MarkApplied(command);
        }
    }
}
