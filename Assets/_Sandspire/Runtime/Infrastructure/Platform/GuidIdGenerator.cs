using System;
using Sandspire.Contracts;

namespace Sandspire.Infrastructure
{
    public sealed class GuidIdGenerator : IIdGenerator
    {
        public string NewId() => Guid.NewGuid().ToString("N");
    }
}
