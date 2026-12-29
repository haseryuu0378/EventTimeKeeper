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
            EnsureSound("alarm.wav", "Windows Notify Calendar.wav", "chimes.wav", "ding.wav");
            EnsureSound("alarm-2.wav", "Windows Notify.wav", "notify.wav", "ding.wav");
            EnsureSound("alarm-3.wav", "Windows Notify Messaging.wav", "chord.wav", "tada.wav");

            Names = Directory.EnumerateFiles(Folder)
                .Where(path => IsSupported(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0)
                .Select(path => Path.GetFileName(path))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            FileCount = Names.Count;
            if (FileCount == 0) Names.Add(DefaultName);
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
            string tone = minutes == 12 ? "alarm-2.wav" : minutes == 15 ? "alarm-3.wav" : "alarm.wav";
            return Names.Contains(tone) ? tone : Names.Contains("alarm.wav") ? "alarm.wav" : Names[0];
        }

        internal string Resolve(string name)
        {
            if (!Names.Contains(name)) name = Names.Contains("alarm.wav") ? "alarm.wav" : Names[0];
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
