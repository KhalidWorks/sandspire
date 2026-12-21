using System;
using Sandspire.UI.Screens;

namespace Sandspire.Editor
{
    public static class MissionResetSchedulePreview
    {
        public static (DateTimeOffset Daily, DateTimeOffset Weekly) Evaluate(DateTimeOffset instant)
        {
            return MissionResetSchedule.Evaluate(instant);
        }
    }
}
