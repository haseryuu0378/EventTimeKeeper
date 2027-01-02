using System;

namespace EventTimeKeeper
{
    // All distances are in the panel's local units, independent of its world scale.
    internal readonly struct AlarmScroll
    {
        internal const float StartHold = 2f;
        internal const float EndHold = 1f;
        internal const float Speed = 16f;
        internal const float Gap = 12f;
        internal readonly float Travel;
        internal readonly float RepeatAt;
        internal bool Active => Travel > 0;

        internal AlarmScroll(float width, float viewport)
        {
            Travel = Math.Max(0f, width - viewport);
            RepeatAt = width + Gap;
        }

        // Pause on the extension before the next copy slides into place.
        internal float Offset(double seconds)
        {
            if (!Active) return 0f;
            double phase = seconds % (StartHold + EndHold + RepeatAt / Speed);
            if (phase <= StartHold) return 0f;
            double distance = (phase - StartHold) * Speed;
            if (distance <= Travel) return (float)distance;
            return (float)Math.Max(Travel, distance - EndHold * Speed);
        }
    }
}
