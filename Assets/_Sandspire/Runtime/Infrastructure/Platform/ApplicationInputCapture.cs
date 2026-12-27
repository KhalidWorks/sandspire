using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Infrastructure
{
    /// <summary>Captures application inputs for callers to record and reuse unchanged.</summary>
    public sealed class ApplicationInputCapture
    {
        private readonly IIdGenerator ids;
        private readonly IUtcClock clock;

        public ApplicationInputCapture(IIdGenerator ids, IUtcClock clock)
        {
            this.ids = ids ?? throw new ArgumentNullException(nameof(ids));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public (RunId Id, RunStartRequest Request) CaptureRun(RunStartRequest request)
            => (new RunId(ids.NewId()), request);

        public (TransactionId Id, DateTimeOffset UtcTimestamp) CaptureLedgerRecord()
            => (new TransactionId(ids.NewId()), clock.UtcNow);
    }
}
