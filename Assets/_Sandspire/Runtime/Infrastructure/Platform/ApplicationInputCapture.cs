using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Infrastructure
{
    /// <summary>Captures application inputs for callers to record and reuse unchanged.</summary>
    public sealed class ApplicationInputCapture
    {
        private readonly IIdGenerator _ids;
        private readonly IUtcClock _clock;

        public ApplicationInputCapture(IIdGenerator ids, IUtcClock clock)
        {
            _ids = ids ?? throw new ArgumentNullException(nameof(ids));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public (RunId Id, RunStartRequest Request) CaptureRun(RunStartRequest request)
            => (new RunId(_ids.NewId()), request);

        public (TransactionId Id, DateTimeOffset UtcTimestamp) CaptureLedgerRecord()
            => (new TransactionId(_ids.NewId()), _clock.UtcNow);
    }
}
