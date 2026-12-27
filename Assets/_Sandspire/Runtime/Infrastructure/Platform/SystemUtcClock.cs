using System;
using Sandspire.Contracts;

namespace Sandspire.Infrastructure
{
    public sealed class SystemUtcClock : IUtcClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
