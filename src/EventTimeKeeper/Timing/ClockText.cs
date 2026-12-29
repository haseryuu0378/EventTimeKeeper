using System;

namespace EventTimeKeeper
{
    // One reusable buffer for the panel's rich text and the desktop's plain digits.
    internal sealed class ClockText
    {
        private const string Prefix = "<mspace=0.65em>";
        private const string Suffix = "</mspace>";
        // TimeSpan.MaxValue fits in 9 hour digits plus ":mm:ss.fff".
        internal char[] Buffer { get; } = new char[Prefix.Length + 19 + Suffix.Length];
        internal int Length { get; private set; }
        internal int RichLength => Prefix.Length + Length + Suffix.Length;
        internal ReadOnlySpan<char> Digits => Buffer.AsSpan(Prefix.Length, Length);
        internal int Separators { get; private set; }
        internal int Version { get; private set; }
        private long _value = -1;
        private bool _milliseconds, _hours;

        internal ClockText() => Prefix.CopyTo(0, Buffer, 0, Prefix.Length);

        internal void Set(TimeSpan elapsed, bool milliseconds, bool showHours)
        {
            long ticks = elapsed.Ticks;
            bool hours = showHours && ticks >= TimeSpan.TicksPerHour;
            long value = ticks / (milliseconds ? TimeSpan.TicksPerMillisecond : TimeSpan.TicksPerSecond);
            if (value == _value && milliseconds == _milliseconds && hours == _hours) return;
            _value = value;
            _milliseconds = milliseconds;
            _hours = hours;

            int index = Prefix.Length;
            if (hours)
            {
                Write(ref index, ticks / TimeSpan.TicksPerHour, 2);
                Buffer[index++] = ':';
            }
            Write(ref index, hours ? elapsed.Minutes : ticks / TimeSpan.TicksPerMinute, 2);
            Buffer[index++] = ':';
            Write(ref index, elapsed.Seconds, 2);
            if (milliseconds)
            {
                Buffer[index++] = '.';
                Write(ref index, elapsed.Milliseconds, 3);
            }
            Suffix.CopyTo(0, Buffer, index, Suffix.Length);
            Length = index - Prefix.Length;
            Separators = 1 + (hours ? 1 : 0) + (milliseconds ? 1 : 0);
            Version++;
        }

        private void Write(ref int index, long number, int width)
        {
            int digits = 1;
            for (long n = number; n >= 10; n /= 10) digits++;
            width = Math.Max(width, digits);
            index += width;
            for (int i = index - 1; i >= index - width; i--)
            {
                Buffer[i] = (char)('0' + number % 10);
                number /= 10;
            }
        }
    }
}
