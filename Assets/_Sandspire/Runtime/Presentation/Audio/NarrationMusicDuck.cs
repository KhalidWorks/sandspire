using System;

namespace Sandspire.Presentation
{
    public static class NarrationMusicDuck
    {
        public static float Multiplier(bool narrationActive, float duckGain)
        {
            return narrationActive ? Math.Clamp(duckGain, 0f, 1f) : 1f;
        }

        public static float MusicGain(float unduckedMusicGain, bool narrationActive, float duckGain)
        {
            return unduckedMusicGain * Multiplier(narrationActive, duckGain);
        }
    }
}
