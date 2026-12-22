namespace Sandspire.Progression
{
    public static class DoubleRiskTowerWin
    {
        public static bool Evaluate((bool Won, bool? Room4Risky, bool? Room8Risky) attempt)
        {
            return attempt.Won && attempt.Room4Risky == true && attempt.Room8Risky == true;
        }
    }
}
