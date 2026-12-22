using System.Collections.Generic;
using Sandspire.Progression;

namespace Sandspire.Editor
{
    public static class RiskyMinibossTowerCountPreview
    {
        public static (int Count, bool Qualifies) Evaluate(IReadOnlyList<(string TowerId, bool Risky)> victories)
        {
            return RiskyMinibossTowerCount.Evaluate(victories);
        }
    }
}
