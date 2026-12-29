using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace EventTimeKeeper
{
    internal sealed class SoundFiles
    {
        internal const string DefaultName = "alarm.wav";
        internal const string SecondName = "alarm-2.wav";
        internal const string ThirdName = "alarm-3.wav";
        internal string Folder { get; }
        internal int FileCount { get; private set; }
        internal List<string> Names { get; private set; } = new List<string> { DefaultName };

        internal SoundFiles(string userDataPath)
        {
            Folder = Path.Combine(userDataPath, "EventTimeKeeper");
        }

        private void EnsureSound(string destinationName, params string[] candidates)
        {
            string destination = Path.Combine(Folder, destinationName);
            if (File.Exists(destination)) return;
            string media = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");
            foreach (var name in candidates)
            {
                var source = Path.Combine(media, name);
                if (!File.Exists(source)) continue;
                File.Copy(source, destination, false);
                return;
            }
        }

        internal void Refresh(StopwatchSession session)
        {
            Directory.CreateDirectory(Folder);
            EnsureSound(DefaultName, "Windows Notify Calendar.wav", "chimes.wav", "ding.wav");
            EnsureSound(SecondName, "Windows Notify.wav", "notify.wav", "ding.wav");
            EnsureSound(ThirdName, "Windows Notify Messaging.wav", "chord.wav", "tada.wav");

            Names = Directory.EnumerateFiles(Folder)
                .Where(path => IsSupported(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0)
                .Select(path => Path.GetFileName(path))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            FileCount = Names.Count;
            if (FileCount == 0) Names.Add(DefaultName);
            string fallback = Names.Contains(DefaultName) ? DefaultName : Names[0];
            for (int i = 0; i < session.Alarms.Count; i++)
            {
                var alarm = session.Alarms[i];
                if (!Names.Contains(alarm.SoundFile))
                    session.EditAlarm(i, alarm.Minutes, alarm.Enabled, fallback);
            }
        }

        internal string Resolve(string name)
        {
            if (!Names.Contains(name)) name = DefaultName;
            return Path.Combine(Folder, name);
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
