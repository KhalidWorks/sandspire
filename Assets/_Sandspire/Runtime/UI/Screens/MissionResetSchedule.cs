using System;

namespace Sandspire.UI.Screens
{
    public static class MissionResetSchedule
    {
        public static (DateTimeOffset Daily, DateTimeOffset Weekly) Evaluate(DateTimeOffset instant)
        {
            var utc = instant.ToUniversalTime();
            var midnight = new DateTimeOffset(utc.Date, TimeSpan.Zero);
            var daysUntilMonday = ((int)DayOfWeek.Monday - (int)utc.DayOfWeek + 7) % 7;
            if (daysUntilMonday == 0)
            {
                daysUntilMonday = 7;
            }

            return (midnight.AddDays(1), midnight.AddDays(daysUntilMonday));
        }
    }
}
