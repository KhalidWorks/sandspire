using Sandspire.Progression;

namespace Sandspire.Editor
{
    public static class DoubleRiskTowerWinPreview
    {
        public static bool Evaluate((bool Won, bool? Room4Risky, bool? Room8Risky) attempt)
        {
            return DoubleRiskTowerWin.Evaluate(attempt);
        }
    }
}
