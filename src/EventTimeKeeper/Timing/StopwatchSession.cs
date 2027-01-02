using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using IPA.Config.Data;
using IPA.Config.Stores;
using IPA.Config.Stores.Attributes;
using IPA.Config.Stores.Converters;

namespace EventTimeKeeper
{
    public sealed class AlarmEntry
    {
        public int Minutes { get; set; } = 10;
        public int Seconds { get; set; }
        internal TimeSpan Due => new TimeSpan(0, Minutes, Seconds);
        internal bool Active => Enabled && Due > TimeSpan.Zero;
        internal string TimeLabel => $"{Minutes}分{Seconds:00}秒";
        internal string PanelFile => Path.GetFileName(SoundFile ?? "");
        internal string PanelTime(bool showHours) => showHours && Minutes >= 60
            ? $"Next  {Minutes / 60:00}:{Minutes % 60:00}:{Seconds:00}"
            : $"Next  {Minutes:00}:{Seconds:00}";

        public bool Enabled { get; set; } = true;
        public string SoundFile { get; set; } = SoundFiles.DefaultName;
        public int Volume { get; set; } = 100;
        internal bool MissingValues { get; set; }
    }

    public sealed class AlarmConverter : ValueConverter<AlarmEntry>
    {
        public override Value ToValue(AlarmEntry alarm, object parent)
        {
            var map = Value.Map();
            // BSIPA serializes entries in insertion order. Indexer assignment skips that list.
            map.Add("Minutes", Value.Integer(alarm.Minutes));
            map.Add("Seconds", Value.Integer(alarm.Seconds));
            map.Add("Enabled", Value.Bool(alarm.Enabled));
            map.Add("SoundFile", Value.Text(alarm.SoundFile));
            map.Add("Volume", Value.Integer(alarm.Volume));
            return map;
        }

        public override AlarmEntry FromValue(Value value, object parent)
        {
            if (!(value is Map map)) return null;
            var alarm = new AlarmEntry { MissingValues = !map.Any() };
            if (map.TryGetValue("Minutes", out var m) && m is Integer minutes)
                alarm.Minutes = (int)Math.Max(0L, Math.Min(180L, minutes.Value));
            if (map.TryGetValue("Seconds", out var s) && s is Integer seconds)
                alarm.Seconds = (int)Math.Max(0L, Math.Min(59L, seconds.Value));
            if (map.TryGetValue("Enabled", out var e) && e is IPA.Config.Data.Boolean enabled)
                alarm.Enabled = enabled.Value;
            if (map.TryGetValue("SoundFile", out var f) && f is Text file)
                alarm.SoundFile = file.Value;
            if (map.TryGetValue("Volume", out var v) && v is Integer volume)
                alarm.Volume = (int)Math.Max(0L, Math.Min(300L, volume.Value));
            return alarm;
        }
    }

    public class StopwatchConfig
    {
        public virtual bool ModEnabled { get; set; } = true;
        public virtual float X { get; set; } = -1.35f;
        public virtual float Y { get; set; } = 0.10f;
        public virtual float Z { get; set; } = 1.75f;
        public virtual float Tilt { get; set; } = 70f;
        public virtual float Yaw { get; set; } = -25f;
        public virtual float Roll { get; set; }
        public virtual int PanelSizePercent { get; set; } = 100;
        public virtual bool PositionLocked { get; set; } = true;
        public virtual bool ControlsLocked { get; set; }
        public virtual int AlarmVolume { get; set; } = 80;
        public virtual bool PanelMenu { get; set; } = true;
        public virtual bool PanelGameplay { get; set; }
        public virtual bool ShowNextAlarm { get; set; } = true;
        public virtual bool ShowPanelInCameras { get; set; }
        public virtual bool DesktopEnabled { get; set; } = true;
        public virtual bool DesktopMenu { get; set; } = true;
        public virtual bool DesktopGameplay { get; set; } = true;
        // Keep the original key for existing installations. Both clocks use it.
        public virtual bool DesktopMilliseconds { get; set; } = true;
        public virtual bool ShowHours { get; set; }
        public virtual int DesktopCorner { get; set; }
        public virtual int DesktopX { get; set; } = -1;
        public virtual int DesktopY { get; set; } = -1;
        public virtual int DesktopSize { get; set; } = 1;
        public virtual int DesktopColor { get; set; }
        public virtual int DesktopTextRgb { get; set; } = -1;
        public virtual int DesktopBackgroundRgb { get; set; }
        public virtual int DesktopOpacity { get; set; } = 50;
        public virtual bool AlarmEnabled { get; set; }
        public virtual bool PlayImmediately { get; set; } = true;

        [UseConverter(typeof(ListConverter<AlarmEntry, AlarmConverter>))]
        public virtual List<AlarmEntry> Alarms { get; set; } = new List<AlarmEntry>
        {
            new AlarmEntry(),
            new AlarmEntry { Minutes = 12, SoundFile = SoundFiles.SecondName },
            new AlarmEntry { Minutes = 15, SoundFile = SoundFiles.ThirdName }
        };
    }

    internal sealed class StopwatchSession
    {
        private readonly Stopwatch _timer = new Stopwatch();
        private bool _resumeOnEnable;
        private readonly HashSet<AlarmEntry> _played = new HashSet<AlarmEntry>();
        internal StopwatchConfig Config { get; }
        internal string SceneName { get; set; }
        internal bool InMenu => SceneName == "MainMenu";
        internal bool ShowPanel => Config.ModEnabled &&
            (InMenu ? Config.PanelMenu : SceneName == "GameCore" && Config.PanelGameplay);
        internal bool ShowDesktop => Config.ModEnabled && Config.DesktopEnabled &&
            (InMenu ? Config.DesktopMenu : SceneName == "GameCore" && Config.DesktopGameplay);
        internal float PanelScale => 0.010f * (Config.PanelSizePercent / 100f);
        internal bool IsRunning => _timer.IsRunning;
        internal TimeSpan Elapsed => _timer.Elapsed;
        internal IReadOnlyList<AlarmEntry> Alarms => Config.Alarms;

        // Sample once per rendered frame, even when the two views draw at different times.
        private int _sampleFrame = -1;
        private TimeSpan _sample;
        private readonly ClockText _text = new ClockText();
        private bool _sampleValid;

        internal ClockText DisplayText(int frame)
        {
            if (!_sampleValid || (IsRunning && frame != _sampleFrame))
            {
                _sampleFrame = frame;
                _sample = Elapsed;
                _sampleValid = true;
            }
            _text.Set(_sample, Config.DesktopMilliseconds, Config.ShowHours);
            return _text;
        }

        internal static int DesktopOffset(int screen, int clock, int margin, int percent)
        {
            int room = Math.Max(0, screen - clock);
            int inset = Math.Min(room / 2, margin);
            return inset + (int)Math.Round((room - 2 * inset) * (Math.Max(0, Math.Min(100, percent)) / 100d));
        }

        internal StopwatchSession(StopwatchConfig config)
        {
            Config = config;
            int percent = Math.Clamp(config.PanelSizePercent, 70, 130);
            config.PanelSizePercent = 70 + (percent - 70 + 7) / 15 * 15;
            // Migrate the four original corners and three preset colors once.
            int corner = Math.Max(0, Math.Min(3, config.DesktopCorner));
            if (config.DesktopX < 0) config.DesktopX = corner % 2 == 0 ? 100 : 0;
            if (config.DesktopY < 0) config.DesktopY = corner < 2 ? 0 : 100;
            if (config.DesktopX > 100) config.DesktopX = 100;
            if (config.DesktopY > 100) config.DesktopY = 100;
            if (config.DesktopTextRgb < 0)
                config.DesktopTextRgb = config.DesktopColor == 1 ? 0x66F5FF : config.DesktopColor == 2 ? 0xFFD940 : 0xFFFFFF;
            Config.AlarmVolume = Math.Max(0, Math.Min(300, Config.AlarmVolume));
            if (config.Alarms == null) config.Alarms = new StopwatchConfig().Alarms;
            if (config.Alarms.Any(a => a != null && a.MissingValues))
            {
                // The old serializer wrote {} for each alarm. Keep the count and any intact entries.
                var defaults = new StopwatchConfig().Alarms;
                config.Alarms = config.Alarms.Select((a, i) => a == null || !a.MissingValues
                    ? a : i < defaults.Count ? defaults[i] : new AlarmEntry()).ToList();
            }
            if (config.Alarms.Contains(null))
                config.Alarms = config.Alarms.Where(a => a != null).ToList();
            foreach (var alarm in Alarms)
            {
                alarm.Minutes = Math.Clamp(alarm.Minutes, 0, 180);
                alarm.Seconds = Math.Clamp(alarm.Seconds, 0, 59);
            }
        }

        internal void SetEnabled(bool enabled)
        {
            if (Config.ModEnabled == enabled) return;
            Config.ModEnabled = enabled;
            _sampleValid = false;
            if (!enabled)
            {
                _resumeOnEnable = IsRunning;
                _timer.Stop();
                SkipPastAlarms();
            }
            else if (_resumeOnEnable)
            {
                _resumeOnEnable = false;
                _timer.Start();
            }
        }

        internal void ToggleRunning()
        {
            if (!Config.ModEnabled || Config.ControlsLocked) return;
            _sampleValid = false;
            if (IsRunning) _timer.Stop();
            else _timer.Start();
        }

        internal void Reset()
        {
            if (!Config.ModEnabled || IsRunning || Config.ControlsLocked) return;
            _timer.Reset();
            _sampleValid = false;
            _played.Clear();
            _scheduledEntries = null;
        }

        internal void ToggleAlarm()
        {
            if (Config.ModEnabled && !Config.ControlsLocked) SetAlarmEnabled(!Config.AlarmEnabled);
        }

        internal void SetAlarmEnabled(bool enabled)
        {
            if (Config.AlarmEnabled == enabled) return;
            Config.AlarmEnabled = enabled;
            SkipPastAlarms();
        }

        private void SkipPastAlarms()
        {
            _scheduledEntries = null;
            var elapsed = Elapsed;
            foreach (var alarm in Alarms)
                if (elapsed >= alarm.Due) _played.Add(alarm);
        }

        // Assign a new list so BSIPA also saves structural changes and edits to plain entries.
        internal void AddAlarm()
        {
            var alarm = new AlarmEntry();
            Config.Alarms = Alarms.Append(alarm).ToList();
            if (Elapsed >= alarm.Due) _played.Add(alarm);
        }

        internal void ToggleEntry(int index)
        {
            var alarm = Alarms[index];
            EditAlarm(index, alarm.Minutes, !alarm.Enabled, alarm.SoundFile);
        }

        internal void DeleteAlarm(int index)
        {
            var entries = Alarms.ToList();
            _played.Remove(entries[index]);
            entries.RemoveAt(index);
            Config.Alarms = entries;
        }

        // Retain the previous maximum even when both sliders amplify the same sound.
        internal float PlaybackGain(AlarmEntry alarm) =>
            Math.Min(3f, Math.Clamp(Config.AlarmVolume, 0, 300) * Math.Clamp(alarm.Volume, 0, 300) / 10000f);

        internal void EditAlarm(int index, int minutes, bool enabled, string file, int? volume = null, int? seconds = null)
        {
            minutes = Math.Clamp(minutes, 0, 180);
            var old = Alarms[index];
            int second = Math.Clamp(seconds ?? old.Seconds, 0, 59);
            int level = Math.Clamp(volume ?? old.Volume, 0, 300);
            if (minutes == old.Minutes && second == old.Seconds && enabled == old.Enabled && file == old.SoundFile && level == old.Volume) return;

            var replacement = new AlarmEntry { Minutes = minutes, Seconds = second, Enabled = enabled, SoundFile = file, Volume = level };
            bool alreadyPlayed = _played.Remove(old);
            bool rescheduled = replacement.Due != old.Due || enabled != old.Enabled;
            if (rescheduled ? Elapsed >= replacement.Due : alreadyPlayed)
                _played.Add(replacement);
            var entries = Alarms.ToList();
            entries[index] = replacement;
            Config.Alarms = entries;
        }

        // Add, edit and delete replace the list. Recalculate only on a new list
        // or when the set of played alarms changes.
        private IReadOnlyList<AlarmEntry> _scheduledEntries;
        private AlarmEntry _nextAlarm;

        internal AlarmEntry PanelAlarm => Config.ShowNextAlarm && ShowPanel ? PeekNextAlarm() : null;

        // Display and playback must use the same ordering, including ties and deferred alarms.
        private AlarmEntry PeekNextAlarm()
        {
            if (!Config.ModEnabled || !Config.AlarmEnabled) return null;
            var entries = Alarms;
            if (!ReferenceEquals(entries, _scheduledEntries))
            {
                _nextAlarm = null;
                for (int i = 0; i < entries.Count; i++)
                {
                    var alarm = entries[i];
                    if (alarm.Active && !_played.Contains(alarm) && (_nextAlarm == null || alarm.Due < _nextAlarm.Due))
                        _nextAlarm = alarm;
                }
                _scheduledEntries = entries;
            }
            return _nextAlarm;
        }

        // Leave deferred alarms unconsumed until the player can play them, one at a time.
        internal AlarmEntry TakeDueAlarm(TimeSpan elapsed)
        {
            if (!InMenu && !Config.PlayImmediately) return null;
            var next = PeekNextAlarm();
            if (next == null || elapsed < next.Due) return null;
            _played.Add(next);
            _scheduledEntries = null;
            return next;
        }
    }
}
