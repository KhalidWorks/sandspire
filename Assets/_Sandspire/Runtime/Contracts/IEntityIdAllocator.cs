using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public interface IEntityIdAllocator
    {
        // Allocate in deterministic spawn order for the current room attempt. Never reuse an ID.
        EntityId AllocateEntityId();
    }
}
