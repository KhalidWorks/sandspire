using Sandspire.Presentation;

namespace Sandspire.Editor
{
    public static class NarrationMusicDuckPreview
    {
        public static float Multiplier(bool narrationActive, float duckGain)
        {
            return NarrationMusicDuck.Multiplier(narrationActive, duckGain);
        }

        public static float MusicGain(float unduckedMusicGain, bool narrationActive, float duckGain)
        {
            return NarrationMusicDuck.MusicGain(unduckedMusicGain, narrationActive, duckGain);
        }
    }
}
