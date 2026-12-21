using System;

namespace Sandspire.Presentation
{
    public static class VolumePercentGain
    {
        public static float ToLinearGain(int percent)
        {
            return Math.Clamp(percent, 0, 100) / 100f;
        }
    }
}
