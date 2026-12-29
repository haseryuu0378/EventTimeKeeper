using System;

namespace EventTimeKeeper
{
    internal static class AudioGain
    {
        internal static float Apply(float sample, float gain)
        {
            var value = sample * gain;
            if (gain <= 1f) return Math.Max(-1f, Math.Min(1f, value));
            // Keep quieter samples linear, then ease peaks toward full scale.
            float excess = Math.Abs(value) - 0.8f;
            return excess <= 0f ? value : Math.Sign(value) * (1f - 0.2f / (1f + 5f * excess));
        }
    }
}
