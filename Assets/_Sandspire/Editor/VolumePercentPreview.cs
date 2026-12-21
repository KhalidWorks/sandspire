using Sandspire.Presentation;

namespace Sandspire.Editor
{
    public static class VolumePercentPreview
    {
        public static float ToLinearGain(int percent)
        {
            return VolumePercentGain.ToLinearGain(percent);
        }
    }
}
