using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    /// <summary>Support observed in the current step. Use default to report absent support.</summary>
    public readonly struct SupportContact
    {
        /// <summary>A valid ID stays the same across steps for the same support within the room attempt.</summary>
        public EntityId EntityId { get; }
        /// <summary>True when support exists, including stationary support.</summary>
        public bool HasSupport => EntityId.IsValid;
        /// <summary>World-space outward unit normal of the supporting surface.</summary>
        public Vec2 Normal { get; }
        /// <summary>Support translation in world units over the current step. Zero is valid.</summary>
        public Vec2 StepDisplacement { get; }

        public SupportContact(EntityId entityId, Vec2 normal, Vec2 stepDisplacement)
        {
            EntityId = entityId;
            Normal = normal;
            StepDisplacement = stepDisplacement;
        }
    }
}
