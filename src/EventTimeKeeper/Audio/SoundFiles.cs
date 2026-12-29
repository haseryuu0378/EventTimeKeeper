using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace EventTimeKeeper
{
    internal sealed class SoundFiles
    {
        internal const string DefaultName = "10min.mp3";
        internal const string SecondName = "12min.mp3";
        internal const string ThirdName = "15min.mp3";
        internal const string DefaultChime = "chime-1.mp3";
        internal string Folder { get; }
        internal int FileCount { get; private set; }
        internal List<string> Names { get; private set; } = new List<string> { DefaultName };

        internal SoundFiles(string userDataPath)
        {
            Folder = Path.Combine(userDataPath, "EventTimeKeeper");
        }

        internal void Refresh(StopwatchSession session)
        {
            Directory.CreateDirectory(Folder);
            Names = Directory.EnumerateFiles(Folder)
                .Where(path => IsSupported(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0)
                .Select(path => Path.GetFileName(path))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            FileCount = Names.Count;
            if (FileCount == 0)
            {
                // BSML requires a choice. Keep saved selections until files are available.
                Names.Add(DefaultName);
                return;
            }
            for (int i = 0; i < session.Alarms.Count; i++)
            {
                var alarm = session.Alarms[i];
                if (!Names.Contains(alarm.SoundFile))
                    session.EditAlarm(i, alarm.Minutes, alarm.Enabled, DefaultFor(alarm.Minutes));
            }
        }

        private string DefaultFor(int minutes)
        {
            string voice = minutes == 10 ? DefaultName : minutes == 12 ? SecondName : minutes == 15 ? ThirdName : null;
            if (voice != null && Names.Contains(voice)) return voice;
            string tone = minutes == 12 ? "chime-2.mp3" : minutes == 15 ? "chime-3.mp3" : DefaultChime;
            return Names.Contains(tone) ? tone : FallbackName();
        }

        private string FallbackName()
        {
            if (Names.Contains(DefaultChime)) return DefaultChime;
            return Names.Contains("alarm.wav") ? "alarm.wav" : Names[0];
        }

        internal string Resolve(string name)
        {
            return Path.Combine(Folder, Names.Contains(name) ? name : FallbackName());
        }

        private static bool IsSupported(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".wav":
                case ".ogg":
                case ".mp3":
                    return true;
                default:
                    return false;
            }
        }
    }
}
