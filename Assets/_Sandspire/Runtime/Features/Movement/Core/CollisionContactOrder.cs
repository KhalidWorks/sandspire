using System.Collections.Generic;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Movement.Core
{
    internal sealed class CollisionContactOrder : IComparer<CollisionCandidate>
    {
        public int Compare(CollisionCandidate left, CollisionCandidate right)
        {
            int order = left.TimeOfImpact.CompareTo(right.TimeOfImpact);
            if (order != 0) return order;

            order = left.EntityId.CompareTo(right.EntityId);
            if (order != 0) return order;

            // Break ties between distinct samples of the same target at the same time.
            order = ComparePosition(left.StartPosition, right.StartPosition);
            return order != 0 ? order : ComparePosition(left.StepDisplacement, right.StepDisplacement);
        }

        private static int ComparePosition(Vec2 left, Vec2 right)
        {
            int order = left.X.CompareTo(right.X);
            return order != 0 ? order : left.Y.CompareTo(right.Y);
        }
    }
}
