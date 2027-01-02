using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using IPA.Config.Stores.Converters;

namespace EventTimeKeeper
{
    internal static class Checks
    {
        private static void Check(bool passed, string message)
        {
            if (!passed) throw new Exception(message);
            Console.WriteLine("PASS " + message);
        }

        private static string FormatTime(TimeSpan elapsed, bool milliseconds, bool showHours = false)
        {
            var text = new ClockText();
            text.Set(elapsed, milliseconds, showHours);
            return text.Digits.ToString();
        }

        private static void CheckSettingsLayout()
        {
            using var stream = typeof(Checks).Assembly.GetManifestResourceStream("EventTimeKeeper.Settings.bsml");
            var root = XElement.Load(stream);
            var tabs = root.Elements("tab").ToArray();
            Check(tabs.Select(t => (string)t.Attribute("tab-name")).SequenceEqual(new[] { "Main", "アラーム" }),
                "Main and alarm tabs");
            Check(tabs[0].Element("settings-container").Elements().Take(2).Select(e => (string)e.Attribute("value"))
                .SequenceEqual(new[] { "mod-enabled", "alarm-enabled" }), "Master and alarm switches first on Main");
            Check(tabs[0].Descendants("text").Any(e => ((string)e.Attribute("text"))?.Contains("AivisSpeech: まお") == true),
                "Default voice credit on Main");
            var mainLabels = tabs[0].Descendants().Attributes()
                .Where(a => a.Name == "text" || a.Name == "hover-hint").Select(a => a.Value).ToArray();
            var mainRows = tabs[0].Element("settings-container").Elements().ToArray();
            var rowOrder = mainRows.Select(e => (string)e.Attribute("value") ??
                (string)e.Element("button")?.Attribute("on-click") ??
                (e.Elements().Any(c => (string)c.Attribute("id") == "window-preview") ? "preview" : e.Elements().Single().Name.LocalName));
            Check(rowOrder.SequenceEqual(new[] {
                "mod-enabled", "alarm-enabled", "alarm-volume", "immediate", "desktop-ms", "show-hours",
                "text", "panel-menu", "panel-game", "show-next-alarm", "panel-size", "camera-panel", "position-locked", "x", "y", "z", "tilt", "defaults",
                "desktop-enabled", "desktop-menu", "desktop-game", "desktop-position", "desktop-x", "desktop-y",
                "desktop-size", "desktop-color", "desktop-background", "desktop-opacity", "preview", "text", "text", "text" }),
                "Main groups common, panel, window and credit rows in order");
            Check((string)mainRows[6].Element("text")?.Attribute("text") == "ゲーム内パネル" &&
                mainRows.Skip(7).Take(6).Select(e => (string)e.Attribute("text")).SequenceEqual(new[] {
                    "　　メニュー中", "　　プレイ中", "　　次のアラームを表示", "　　パネルサイズ (%)", "　　配信カメラに表示", "　　位置を固定" }),
                "Panel heading groups size, camera visibility and lock with placement");
            var windowLabels = mainRows.SkipWhile(e => (string)e.Attribute("value") != "desktop-enabled")
                .TakeWhile(e => e.Attribute("value") != null)
                .Select(e => (string)e.Attribute("text")).ToArray();
            Check(!mainLabels.Any(label => label.Contains("PC")) &&
                windowLabels.First() == "ウインドウに時間を表示", "Window visibility leads the display group");
            Check(windowLabels.Skip(1).All(label => label.StartsWith("　　", StringComparison.Ordinal)) &&
                windowLabels.Skip(1).Select(label => label.TrimStart()).SequenceEqual(new[] {
                    "メニュー中", "プレイ中", "表示位置", "横位置 (%)", "縦位置 (%)",
                    "文字サイズ", "文字色", "背景色", "背景の不透明度 (%)" }),
                "Window options are indented with concise labels");
            var notices = tabs[0].Descendants("text").Select(e => (string)e.Attribute("text") ?? "").ToArray();
            Check(notices.Any(t => t.Contains("MIT License")) &&
                notices.Any(t => t.Contains("配信・動画での使用可") && t.Contains("音声単体の再配布禁止")),
                "Separate software and audio terms on Main");
            Check(tabs.All(tab => tab.Descendants("toggle-setting").Count(e =>
                (string)e.Attribute("value") == "alarm-enabled" && (string)e.Attribute("apply-on-change") == "true") == 1),
                "Main and alarm list share the same live alarm master");
            var list = tabs[1].Descendants("custom-list").Single();
            var editor = tabs[1].Descendants().Single(e => (string)e.Attribute("id") == "editor");
            foreach (var value in new[] { "alarm-volume", "immediate", "camera-panel", "panel-size", "position-locked" })
                Check(root.Descendants().Single(e => (string)e.Attribute("value") == value).Ancestors().Contains(tabs[0]),
                    "Shared setting only on Main: " + value);
            var placement = tabs[0].Descendants("slider-setting").Where(e =>
                new[] { "x", "y", "z", "tilt" }.Contains((string)e.Attribute("value"))).ToArray();
            Check(placement.Select(e => (string)e.Attribute("text")).SequenceEqual(new[] {
                "　　左右 (m)", "　　高さ (m)", "　　前方の距離 (m)", "　　傾き (°)" }),
                "Panel sliders use the same indentation as window options");
            Check(placement.Length == 4 && placement.All(e =>
                (string)e.Attribute("increment") == ((string)e.Attribute("value") == "tilt" ? "1" : "0.01") &&
                (string)e.Attribute("apply-on-change") == "true"), "Live placement sliders use centimetres and degrees");
            Check(editor.Descendants().Attributes("value").Select(a => a.Value).OrderBy(v => v)
                .SequenceEqual(new[] { "enabled", "entry-volume", "minutes", "seconds", "selected" }),
                "Editor contains only individual settings");
            Check(list.Descendants().Attributes("on-click").Select(a => a.Value).SequenceEqual(new[] { "toggle-row", "edit-row", "delete-row" }),
                "Each row has separate toggle, edit and delete actions");
            Check(!root.Descendants().Attributes().Any(a => a.Value == "output" || a.Value == "refresh-outputs"),
                "No device selector or device reload button");
            Check(!editor.Descendants("settings-container").Any(), "Individual editor has no scroll view");
            var rows = editor.Element("vertical").Elements().ToArray();
            Check(rows.Length == 7 && rows.Sum(r => (int)r.Attribute("pref-height")) <= 49,
                "Five settings, status and actions fit in seven compact rows");
            Check((string)rows[1].Attribute("value") == "minutes" && (int)rows[1].Attribute("min") == 0 &&
                (string)rows[2].Attribute("value") == "seconds" && (int)rows[2].Attribute("min") == 0 &&
                (int)rows[2].Attribute("max") == 59 && (int)rows[2].Attribute("increment") == 1,
                "Minutes and seconds can be set independently");
            Check(rows[5].Elements().Attributes("id").Select(a => a.Value).SequenceEqual(new[] { "playback-volume", "reload-status" }),
                "Volume and sound count share a row");
            Check(rows[6].Elements().Attributes("on-click").Select(a => a.Value).SequenceEqual(new[] { "preview", "silence", "refresh-files" }),
                "All preview and reload actions share the last row");
        }

        private static void CheckPanelVisibility()
        {
            var config = new StopwatchConfig();
            var session = new StopwatchSession(config) { SceneName = "MainMenu" };
            Check(session.ShowPanel && !config.PanelGameplay, "Panel defaults to menu only");
            foreach (bool menu in new[] { false, true })
            foreach (bool game in new[] { false, true })
            foreach (bool camera in new[] { false, true })
            {
                config.PanelMenu = menu;
                config.PanelGameplay = game;
                config.ShowPanelInCameras = camera;
                session.SceneName = "MainMenu";
                Check(session.ShowPanel == menu && session.ShowDesktop, $"Menu panel {menu}/{game}/{camera}");
                session.SceneName = "GameCore";
                Check(session.ShowPanel == game && session.ShowDesktop, $"Gameplay panel {menu}/{game}/{camera}");
            }
            config.ModEnabled = false;
            Check(!session.ShowPanel, "Global switch hides gameplay panel");
            config.ModEnabled = true;
            session.SceneName = "EmptyTransition";
            Check(!session.ShowPanel, "Panel hidden during loading");
            foreach (int mask in new[] { 0x7eacfd3f, 0x7cacfd3f, 0x3818ff37, 0x3a18fd3f, -1, 0, 32 })
            {
                int filtered = PanelVisibility.ForCamera(mask, 5, true);
                int player = PanelVisibility.ForCamera(mask, 5, false);
                Check(((player & PanelVisibility.Bit) != 0) == ((mask & 32) != 0) &&
                    PanelVisibility.Restore(player, mask) == mask && PanelVisibility.Restore(filtered, mask) == mask,
                    $"Player keeps panel with UI and camera changes are reversible {mask:X}");
                Check((filtered & PanelVisibility.Bit) == 0 && (filtered & 32) == (mask & 32) &&
                    (filtered | (mask & PanelVisibility.Bit)) == mask, $"Only panel excluded from camera mask {mask:X}");
            }
        }

        private static void CheckNextAlarm()
        {
            var config = new StopwatchConfig { PanelGameplay = true };
            var session = new StopwatchSession(config) { SceneName = "MainMenu" };
            Check(config.ShowNextAlarm && !config.AlarmEnabled && session.PanelAlarm == null,
                "Next alarm display defaults on while notifications stay off");
            session.SetAlarmEnabled(true);
            Check(session.PanelAlarm?.PanelTime(false) == "Next  10:00" && session.PanelAlarm.PanelFile == "10min.mp3", "Show elapsed deadline and file extension");
            session.ToggleEntry(0);
            Check(session.PanelAlarm == session.Alarms[1], "Skip disabled alarm on panel");
            session.EditAlarm(2, 0, true, "休憩.wav", seconds: 5);
            Check(session.PanelAlarm?.PanelTime(false) == "Next  00:05" && session.PanelAlarm.PanelFile == "休憩.wav", "Earlier edit updates stopped panel");
            session.EditAlarm(2, 0, true, "休憩.ogg");
            Check(session.PanelAlarm?.PanelFile == "休憩.ogg", "Same stem with different extension");
            session.SceneName = "GameCore";
            config.PlayImmediately = false;
            var due = TimeSpan.FromMinutes(15);
            Check(session.TakeDueAlarm(due) == null && session.PanelAlarm == session.Alarms[2], "Show first deferred alarm");
            session.SceneName = "MainMenu";
            Check(session.TakeDueAlarm(due) == session.Alarms[2] && session.PanelAlarm == session.Alarms[1],
                "Peeking never consumes an alarm");
            Check(session.TakeDueAlarm(due) == session.Alarms[1] && session.PanelAlarm == null, "Hide after final alarm");
            session.Reset();
            Check(session.PanelAlarm == session.Alarms[2], "Reset restores next alarm");
            session.ToggleAlarm();
            Check(session.PanelAlarm == null, "Master off hides next alarm");
            session.ToggleAlarm();
            session.DeleteAlarm(2);
            Check(session.PanelAlarm == session.Alarms[1], "Deleting next alarm refreshes panel");
            session.EditAlarm(0, 12, true, "同時.mp3");
            Check(session.PanelAlarm == session.Alarms[0] && session.TakeDueAlarm(due) == session.Alarms[0] &&
                session.PanelAlarm == session.Alarms[1], "Panel and player resolve ties in registration order");
            session.EditAlarm(1, 0, true, "unset.wav", seconds: 0);
            Check(session.PanelAlarm == null, "Zero deadline stays hidden");
            session.EditAlarm(1, 65, true, "案内.午後.mp3", seconds: 3);
            Check(session.PanelAlarm?.PanelTime(true) == "Next  01:05:03" &&
                session.PanelAlarm.PanelTime(false) == "Next  65:03" && session.PanelAlarm.PanelFile == "案内.午後.mp3", "Match hour option and preserve dots");
            session.EditAlarm(1, 65, true, new string('長', 60) + ".WAV");
            Check(session.PanelAlarm.PanelFile == new string('長', 60) + ".WAV", "Scroll the entire filename including its extension");
            config.ShowNextAlarm = false;
            Check(session.PanelAlarm == null && session.TakeDueAlarm(TimeSpan.FromHours(2)) == session.Alarms[1],
                "Hiding the next alarm does not suppress playback");

            var hidden = new StopwatchSession(new StopwatchConfig { AlarmEnabled = true, ShowNextAlarm = false })
                { SceneName = "MainMenu" };
            Check(hidden.PanelAlarm == null, "Preserve a saved disabled display setting");
            hidden.Config.ShowNextAlarm = true;
            Check(hidden.PanelAlarm == hidden.Alarms[0], "Re-enabling the display reveals the pending alarm");
        }

        private static void CheckAlarmScroll()
        {
            Check(!new AlarmScroll(20f, 40f).Active && !new AlarmScroll(40f, 40f).Active,
                "Short and exact-fit names stay still");
            var scroll = new AlarmScroll(116f, 52f);
            Check(scroll.Active && scroll.Offset(0) == 0f && scroll.Offset(2) == 0f, "Wait two seconds before scrolling");
            Check(scroll.Offset(3) == 16f && scroll.Offset(5) == 48f, "Move at constant speed");
            Check(scroll.Offset(6) == 64f && scroll.Offset(6.9) == 64f, "Hold the extension in view");
            Check(scroll.Offset(7.5) == 72f && scroll.RepeatAt == 128f, "Slide the next copy past the gap");
            Check(scroll.Offset(10.99) > 127f && scroll.Offset(11) == 0f && scroll.Offset(12.99) == 0f,
                "Loop aligns the repeated name and pauses again");
            Check(scroll.Offset(11 * 500 + 3) == 16f, "Long running loop retains timing");
        }

        private static void Main()
        {
            CheckSettingsLayout();
            CheckPanelVisibility();
            CheckNextAlarm();
            CheckAlarmScroll();
            CheckSeconds();
            var config = new StopwatchConfig();
            var session = new StopwatchSession(config) { SceneName = "MainMenu" };
            var due = TimeSpan.FromMinutes(10);
            Check(session.Alarms.Select(a => a.Minutes).SequenceEqual(new[] { 10, 12, 15 }), "Three default times");
            Check(session.Alarms.All(a => a.Enabled) && session.Alarms.Select(a => a.SoundFile).Distinct().Count() == 3, "Three enabled sounds");
            Check(!session.IsRunning && session.Elapsed == TimeSpan.Zero, "Initially stopped");
            Check(session.TakeDueAlarm(due) == null, "Disabled by default");
            session.ToggleRunning();
            Check(session.IsRunning, "First press starts the timer");
            session.SceneName = "GameCore";
            Thread.Sleep(20);
            session.SceneName = "MainMenu";
            Check(session.IsRunning, "Still running on menu return");
            session.ToggleRunning();
            Check(!session.IsRunning, "Second press stops the timer");
            var stopped = session.Elapsed;
            Check(stopped > TimeSpan.Zero, "Running across gameplay");
            session.SceneName = "GameCore";
            Thread.Sleep(20);
            session.SceneName = "MainMenu";
            Check(session.Elapsed == stopped, "Stopped across gameplay");
            session.ToggleRunning();
            Check(session.IsRunning && session.Elapsed >= stopped, "Third press resumes without resetting");
            session.Reset();
            Thread.Sleep(20);
            session.ToggleRunning();
            Check(session.Elapsed > stopped, "Resume and ignore reset while running");
            session.Reset();
            Check(session.Elapsed == TimeSpan.Zero, "Manual reset");
            session.ToggleAlarm();
            session.ToggleRunning();
            session.SceneName = "GameCore";
            Check(session.TakeDueAlarm(due - TimeSpan.FromTicks(1)) == null, "Not early");
            Check(session.TakeDueAlarm(due)?.SoundFile == "10min.mp3", "Immediate during gameplay");
            session.SceneName = "MainMenu";
            Check(session.TakeDueAlarm(due) == null, "No repeat on return");
            Check(session.TakeDueAlarm(TimeSpan.FromMinutes(12))?.SoundFile == "12min.mp3", "Second sound");
            Check(session.TakeDueAlarm(TimeSpan.FromMinutes(15))?.SoundFile == "15min.mp3", "Third sound");
            session.ToggleRunning();
            session.Reset();
            config.PlayImmediately = false;
            session.SceneName = "GameCore";
            session.ToggleRunning();
            var late = TimeSpan.FromMinutes(20);
            Check(session.TakeDueAlarm(late) == null, "Deferred in game");
            session.SceneName = "MainMenu";
            Check(session.TakeDueAlarm(late)?.Minutes == 10 && session.TakeDueAlarm(late)?.Minutes == 12
                && session.TakeDueAlarm(late)?.Minutes == 15 && session.TakeDueAlarm(late) == null, "All deferred alarms once in order");
            session.ToggleRunning();
            session.Reset();
            session.EditAlarm(1, 12, false, "alarm-2.wav");
            Check(session.TakeDueAlarm(late)?.Minutes == 10 && session.TakeDueAlarm(late)?.Minutes == 15
                && session.TakeDueAlarm(late) == null, "Disabled entry skipped");
            session.EditAlarm(0, 10, true, "other.wav");
            Check(session.TakeDueAlarm(late) == null, "Sound change does not replay");
            session.EditAlarm(1, 7, true, "custom.wav");
            Check(session.TakeDueAlarm(late)?.SoundFile == "custom.wav", "Edited entry enabled");
            session.AddAlarm();
            Check(session.Alarms.Count == 4 && session.Alarms[3].Minutes == 10, "Add defaults to 10 minutes");
            session.Reset();
            session.DeleteAlarm(2);
            Check(session.TakeDueAlarm(late)?.Minutes == 7 && session.TakeDueAlarm(late)?.Minutes == 10
                && session.TakeDueAlarm(late)?.Minutes == 10 && session.TakeDueAlarm(late) == null, "Deleted entry, unordered and duplicate minutes");
            while (session.Alarms.Count > 0) session.DeleteAlarm(0);
            Check(session.TakeDueAlarm(late) == null && new StopwatchSession(config).Alarms.Count == 0, "Empty list stays empty");
            session.AddAlarm();
            session.ToggleAlarm();
            Check(session.TakeDueAlarm(late) == null, "Master switch");
            CheckFiles(new StopwatchSession(new StopwatchConfig()));
            CheckSettings();
            CheckDesktop();
            CheckSwitches();
            CheckPanel();
            CheckLocksAndVolume();
            CheckIndividualVolume();
        }

        private static void CheckIndividualVolume()
        {
            var config = new StopwatchConfig { AlarmEnabled = true };
            var session = new StopwatchSession(config) { SceneName = "GameCore" };
            Check(session.Alarms.All(a => a.Volume == 100 && session.PlaybackGain(a) == 0.8f),
                "Default individual levels preserve existing playback");
            session.EditAlarm(1, 12, true, "alarm-2.wav", 150);
            Check(session.PlaybackGain(session.Alarms[1]) == 1.2f && session.PlaybackGain(session.Alarms[0]) == 0.8f,
                "Individual volume affects only the selected entry");
            config.AlarmVolume = 50;
            Check(session.PlaybackGain(session.Alarms[0]) == 0.5f && session.PlaybackGain(session.Alarms[1]) == 0.75f,
                "Master scales each entry");
            session.EditAlarm(0, 10, true, "alarm.wav", 0);
            var due = session.TakeDueAlarm(TimeSpan.FromMinutes(12));
            Check(session.PlaybackGain(due) == 0f && session.PlaybackGain(session.TakeDueAlarm(TimeSpan.FromMinutes(12))) == 0.75f,
                "Muted entry leaves the next alarm audible");
            session.EditAlarm(0, 10, true, "alarm.wav", 200);
            Check(session.TakeDueAlarm(TimeSpan.FromMinutes(12)) == null, "Changing volume does not replay a fired alarm");
            config.AlarmVolume = 0;
            Check(session.Alarms.All(a => session.PlaybackGain(a) == 0), "Master mute");
            config.AlarmVolume = 300;
            Check(session.PlaybackGain(session.Alarms[0]) == 3f, "Combined gain limited to 300 percent");
            session.EditAlarm(1, 19, false, "other.wav");
            session.DeleteAlarm(0);
            session.AddAlarm();
            Check(session.Alarms[0].Volume == 150 && session.Alarms.Last().Volume == 100,
                "Individual gain follows edits and deletion, new alarm starts at unity");
            var legacy = IPA.Config.Data.Value.Map();
            legacy.Add("Minutes", IPA.Config.Data.Value.Integer(12));
            var converter = new AlarmConverter();
            Check(converter.FromValue(legacy, config).Volume == 100, "Old saved alarms retain their level");
            legacy.Add("Volume", IPA.Config.Data.Value.Integer(500));
            Check(converter.FromValue(legacy, config).Volume == 300, "Stored volume limited to slider range");
        }

        private static void CheckSwitches()
        {
            var config = new StopwatchConfig();
            var session = new StopwatchSession(config) { SceneName = "MainMenu" };
            Check(config.ModEnabled && !config.AlarmEnabled, "Mod on and notifications off by default");
            session.ToggleRunning();
            session.SetAlarmEnabled(true);
            Thread.Sleep(10);
            session.SetEnabled(false);
            var paused = session.Elapsed;
            session.ToggleRunning();
            session.Reset();
            session.ToggleAlarm();
            Thread.Sleep(10);
            Check(!session.IsRunning && session.Elapsed == paused && paused > TimeSpan.Zero &&
                config.AlarmEnabled && !session.ShowDesktop, "Master off pauses timing and hides display without losing settings");
            session.SceneName = "GameCore";
            Check(!session.ShowDesktop && session.TakeDueAlarm(TimeSpan.FromMinutes(15)) == null,
                "No clock or notifications in gameplay while disabled");
            session.SetEnabled(true);
            Check(session.IsRunning && session.Elapsed >= paused && session.ShowDesktop, "Resume only a previously running timer");
            session.SetAlarmEnabled(false);
            Check(session.IsRunning && session.ShowDesktop && session.Alarms.All(a => a.Enabled) &&
                session.TakeDueAlarm(TimeSpan.FromMinutes(15)) == null, "Alarm off keeps timer and individual settings");
            session.ToggleAlarm();
            Check(config.AlarmEnabled, "Panel and Main share alarm state");
            session.ToggleRunning();
            session.SetEnabled(false);
            session.SetEnabled(true);
            Check(!session.IsRunning, "Stopped timer remains stopped");
            config.ModEnabled = false;
            var restarted = new StopwatchSession(config) { SceneName = "MainMenu" };
            Check(!restarted.ShowDesktop && !restarted.IsRunning, "Saved master off survives restart");
            restarted.SetEnabled(true);
            Check(restarted.ShowDesktop && !restarted.IsRunning, "Re-enable after restart does not start a new timer");
        }

        private static void CheckPanel()
        {
            var config = new StopwatchConfig();
            var session = new StopwatchSession(config);
            Check(config.X == -1.35f && config.Z == 1.75f && config.Tilt == 70f && config.Yaw == -25f && config.Roll == 0,
                "Default panel faces the player from the left");
            Check(config.Y - 0.17 * Math.Cos(config.Tilt * Math.PI / 180) > 0.035,
                "Tilted panel clears the floor");
            Check(config.PanelSizePercent == 100 && session.PanelScale == 0.010f, "Existing panel scale by default");
            foreach (int percent in new[] { 70, 85, 100, 115, 130 })
            {
                config.PanelSizePercent = percent;
                Check(Math.Abs(session.PanelScale * 10000 - percent) < 0.001 && config.DesktopSize == 1 &&
                    config.Y - 17 * session.PanelScale * Math.Cos(config.Tilt * Math.PI / 180) > 0,
                    $"Panel size {percent}% keeps desktop size and clears the floor");
            }
            Check(new StopwatchSession(new StopwatchConfig { PanelSizePercent = -1 }).Config.PanelSizePercent == 70 &&
                new StopwatchSession(new StopwatchConfig { PanelSizePercent = 300 }).Config.PanelSizePercent == 130,
                "Clamp saved sizes to supported range");
            Check(!config.ShowPanelInCameras, "Camera panel hidden by default");
            session.SceneName = "MainMenu";
            config.ShowPanelInCameras = true;
            Check(session.ShowDesktop, "Camera panel leaves desktop clock enabled");
            config.DesktopEnabled = false;
            Check(config.ShowPanelInCameras && !session.ShowDesktop, "Desktop clock independent of camera panel");
        }

        private static void CheckLocksAndVolume()
        {
            var config = new StopwatchConfig();
            var session = new StopwatchSession(config);
            Check(config.PositionLocked && !config.ControlsLocked, "Position fixed and buttons available initially");
            config.ControlsLocked = true;
            session.ToggleRunning();
            session.ToggleAlarm();
            Check(!session.IsRunning && !config.AlarmEnabled, "Locked start and alarm ignored");
            config.ControlsLocked = false;
            session.ToggleRunning();
            session.ToggleAlarm();
            config.PositionLocked = false;
            config.ControlsLocked = true;
            session.ToggleRunning();
            Check(session.IsRunning && !config.PositionLocked && session.TakeDueAlarm(TimeSpan.FromMinutes(10)) != null,
                "Control lock preserves timing, movement and scheduled sound");
            Thread.Sleep(10);
            config.ControlsLocked = false;
            session.ToggleRunning();
            config.ControlsLocked = true;
            session.Reset();
            Check(session.Elapsed > TimeSpan.Zero, "Locked reset ignored");
            config.ControlsLocked = false;
            session.Reset();
            Check(session.Elapsed == TimeSpan.Zero, "Unlocked reset succeeds");
            Check(config.AlarmVolume == 80 && AudioGain.Apply(0.5f, 0.8f) == 0.4f, "Previous playback level preserved");
            Check(AudioGain.Apply(-1, 0) == 0 && AudioGain.Apply(1, 1) == 1, "Mute and unity gain");
            Check(AudioGain.Apply(0.125f, 3) == 0.375f && AudioGain.Apply(-0.125f, 3) == -0.375f,
                "Boost quiet audio");
            Check(AudioGain.Apply(1, 3) < 1 && AudioGain.Apply(-1, 3) > -1, "Limit peaks");
            Check(new StopwatchSession(new StopwatchConfig { AlarmVolume = 500 }).Config.AlarmVolume == 300
                && new StopwatchSession(new StopwatchConfig { AlarmVolume = -1 }).Config.AlarmVolume == 0, "Volume bounds");
        }

        private static void CheckDesktop()
        {
            var config = new StopwatchConfig();
            var session = new StopwatchSession(config);
            Check(config.DesktopEnabled && config.DesktopMenu && config.DesktopGameplay
                && config.DesktopMilliseconds, "Desktop defaults");
            Check(!session.ShowDesktop, "Hidden before first scene");
            session.ToggleRunning();
            for (int flags = 0; flags < 8; flags++)
            {
                config.DesktopEnabled = (flags & 4) != 0;
                config.DesktopMenu = (flags & 2) != 0;
                config.DesktopGameplay = (flags & 1) != 0;
                session.SceneName = "MainMenu";
                bool menu = session.ShowDesktop;
                session.SceneName = "EmptyTransition";
                bool loading = session.ShowDesktop;
                session.SceneName = "GameCore";
                Check(menu == (flags == 6 || flags == 7) && !loading
                    && session.ShowDesktop == (flags == 5 || flags == 7), $"Desktop visibility flags {flags}");
            }
            var text = new ClockText();
            text.Set(TimeSpan.Zero, false, false);
            int version = text.Version;
            text.Set(TimeSpan.FromMilliseconds(999), false, true);
            Check(text.Version == version && text.Separators == 1, "Skip identical second even when hour mode changes");
            text.Set(TimeSpan.FromSeconds(1), false, true);
            Check(text.Version != version && text.Digits.ToString() == "00:01", "Refresh on the next visible second");
            text.Set(TimeSpan.MaxValue, true, true);
            Check(text.Digits.ToString() == "256204778:48:05.477" && text.Separators == 3, "Maximum hour display");
            text.Set(TimeSpan.MaxValue, true, false);
            Check(text.Digits.ToString() == "15372286728:05.477" && text.Separators == 2, "Maximum minute display");
            text.Set(TimeSpan.Zero, false, true);
            Check(new string(text.Buffer, 0, text.RichLength) == "<mspace=0.65em>00:00</mspace>",
                "No stale characters on panel after shrinking clock");
            string vr = session.DisplayText(1).Digits.ToString();
            Thread.Sleep(20);
            Check(session.DisplayText(1).Digits.ToString() == vr, "Desktop and VR share one sample per frame");
            config.DesktopMilliseconds = false;
            Check(session.DisplayText(1).Digits.ToString() == vr.Split('.')[0], "Shared precision can change within a frame");
            config.DesktopMilliseconds = true;
            session.SceneName = "MainMenu";
            Check(session.IsRunning && session.DisplayText(2).Digits.ToString() != vr, "Time advances across scene changes");
            session.ToggleRunning();
            Check(session.DisplayText(2).Digits.ToString() == FormatTime(session.Elapsed, true), "Stop captures final time");
            session.Reset();
            Check(session.DisplayText(2).Digits.ToString() == "00:00.000", "Reset updates both clocks immediately");
            config.DesktopMilliseconds = false;
            Check(session.DisplayText(3).Digits.ToString() == "00:00", "Hide milliseconds while stopped");
            config.DesktopMilliseconds = true;
            Check(session.DisplayText(4).Digits.ToString() == "00:00.000", "Show milliseconds while stopped");
            var longRun = new TimeSpan(0, 1, 2, 3, 456);
            Check(FormatTime(longRun, true) == "62:03.456"
                && FormatTime(longRun, false) == "62:03", "Minutes above 59");
            var hour = TimeSpan.FromHours(1);
            Check(FormatTime(hour - TimeSpan.FromTicks(1), true, true) == "59:59.999"
                && FormatTime(hour, true, true) == "01:00:00.000", "Hour transition");
            Check(FormatTime(longRun, false, true) == "01:02:03"
                && FormatTime(longRun, true, true) == "01:02:03.456", "Hour clock precision");
            Check(FormatTime(TimeSpan.FromHours(25), false, true) == "25:00:00",
                "No rollover at midnight");
            Check(!config.ShowHours && FormatTime(hour, true) == "60:00.000",
                "Default total minutes");
            for (int corner = 0; corner < 4; corner++)
            {
                var old = new StopwatchConfig { DesktopCorner = corner, DesktopColor = corner % 3 };
                var clock = new StopwatchSession(old);
                Check(clock.Config.DesktopX == (corner % 2 == 0 ? 100 : 0)
                    && clock.Config.DesktopY == (corner < 2 ? 0 : 100)
                    && clock.Config.DesktopTextRgb == new[] { 0xFFFFFF, 0x66F5FF, 0xFFD940 }[corner % 3],
                    $"Migrate corner and color {corner}");
            }
            var custom = new StopwatchConfig { DesktopX = 37, DesktopY = 82, DesktopTextRgb = 0, DesktopBackgroundRgb = 0x123456 };
            var restored = new StopwatchSession(custom);
            Check(restored.Config.DesktopX == 37 && restored.Config.DesktopY == 82 &&
                restored.Config.DesktopTextRgb == 0 && restored.Config.DesktopBackgroundRgb == 0x123456,
                "Preserve custom position and colors");
            Check(StopwatchSession.DesktopOffset(1920, 240, 24, 0) == 24 &&
                StopwatchSession.DesktopOffset(1920, 240, 24, 50) == 840 &&
                StopwatchSession.DesktopOffset(1920, 240, 24, 100) == 1656, "Desktop anchors");
            Check(Enumerable.Range(0, 101).All(p => StopwatchSession.DesktopOffset(1040, 20, 10, p) == 10 + p * 10),
                "All slider positions");
            Check(StopwatchSession.DesktopOffset(60, 60, 12, 100) == 0 &&
                StopwatchSession.DesktopOffset(460, 60, 12, 110) == 388, "Clamp desktop position");
        }

        private static void CheckSeconds()
        {
            var quick = new StopwatchSession(new StopwatchConfig());
            quick.EditAlarm(1, 1, true, "custom.mp3", 125, 35);
            quick.ToggleEntry(1);
            Check(!quick.Config.AlarmEnabled && !quick.Alarms[1].Enabled && quick.Alarms[0].Active && quick.Alarms[2].Active,
                "Row toggle leaves master and other alarms unchanged");
            quick.SetAlarmEnabled(true);
            Check(quick.TakeDueAlarm(TimeSpan.FromSeconds(95)) == null, "Disabled row is skipped");
            quick.ToggleEntry(1);
            var due = quick.TakeDueAlarm(TimeSpan.FromSeconds(95));
            Check(due?.TimeLabel == "1分35秒" && due.Volume == 125 && due.SoundFile == "custom.mp3" && quick.Config.AlarmEnabled,
                "Re-enabled row keeps its time, volume and sound and updates the schedule");

            var config = new StopwatchConfig { AlarmEnabled = true };
            var session = new StopwatchSession(config) { SceneName = "MainMenu" };
            Check(session.Alarms.All(a => a.Seconds == 0), "Default announcements start on whole minutes");
            var converter = new AlarmConverter();
            var legacy = IPA.Config.Data.Value.Map();
            legacy.Add("Minutes", IPA.Config.Data.Value.Integer(12));
            Check(converter.FromValue(legacy, config).Due == TimeSpan.FromMinutes(12), "Missing seconds default to zero");
            session.EditAlarm(0, 0, true, "start.mp3", seconds: 0);
            Check(!session.Alarms[0].Active && session.TakeDueAlarm(TimeSpan.Zero) == null, "No notification for unset time");
            session.EditAlarm(0, 0, true, "start.mp3", seconds: 1);
            Check(session.TakeDueAlarm(TimeSpan.FromSeconds(1).Subtract(TimeSpan.FromTicks(1))) == null,
                "One second alarm never early");
            Check(session.TakeDueAlarm(TimeSpan.FromSeconds(1))?.TimeLabel == "0分01秒", "Sub-minute alarm at exact tick");
            session.EditAlarm(0, 0, true, "new.mp3", 130);
            Check(session.Alarms[0].Seconds == 1 && session.TakeDueAlarm(TimeSpan.FromSeconds(2)) == null,
                "Sound and volume edits keep seconds and do not replay");
            session.EditAlarm(0, 0, true, "new.mp3", seconds: 59);
            session.EditAlarm(1, 1, true, "second.mp3", seconds: 0);
            Check(session.TakeDueAlarm(TimeSpan.FromSeconds(58)) == null &&
                session.TakeDueAlarm(TimeSpan.FromSeconds(59))?.Seconds == 59 &&
                session.TakeDueAlarm(TimeSpan.FromSeconds(60))?.TimeLabel == "1分00秒",
                "Seconds-only reschedule and minute boundary");
            session.Reset();
            config.PlayImmediately = false;
            session.SceneName = "GameCore";
            session.EditAlarm(0, 10, true, "last.mp3", seconds: 59);
            session.EditAlarm(1, 10, true, "first.mp3", seconds: 30);
            session.EditAlarm(2, 10, true, "tie.mp3", seconds: 30);
            var late = TimeSpan.FromMinutes(11);
            Check(session.TakeDueAlarm(late) == null, "Defer second-level alarms in gameplay");
            session.SceneName = "MainMenu";
            Check(session.TakeDueAlarm(late)?.SoundFile == "first.mp3" &&
                session.TakeDueAlarm(late)?.SoundFile == "tie.mp3" &&
                session.TakeDueAlarm(late)?.SoundFile == "last.mp3" && session.TakeDueAlarm(late) == null,
                "Deferred alarms ordered by second then registration");
            var schedule = new StopwatchSession(new StopwatchConfig { AlarmEnabled = true });
            Check(schedule.TakeDueAlarm(TimeSpan.Zero) == null, "Cache pending alarm before editing");
            schedule.EditAlarm(2, 0, true, "sooner.mp3", seconds: 2);
            Check(schedule.TakeDueAlarm(TimeSpan.FromSeconds(2))?.SoundFile == "sooner.mp3", "Reschedule before next deadline");
            schedule.TakeDueAlarm(TimeSpan.FromSeconds(3));
            schedule.DeleteAlarm(0);
            Check(schedule.TakeDueAlarm(TimeSpan.FromMinutes(10)) == null, "Deleting the pending alarm clears its deadline");
            schedule.EditAlarm(0, 12, false, "off.mp3");
            Check(schedule.TakeDueAlarm(TimeSpan.FromMinutes(12)) == null, "No deadline after disabling remaining alarm");
            schedule.AddAlarm();
            Check(schedule.TakeDueAlarm(TimeSpan.FromMinutes(10))?.Minutes == 10, "Add after exhausting schedule");
            schedule.Reset();
            Check(schedule.TakeDueAlarm(TimeSpan.FromSeconds(2))?.SoundFile == "sooner.mp3", "Reset restores earliest alarm");
            session.EditAlarm(0, 180, true, "end.mp3", seconds: 61);
            Check(session.Alarms[0].Due == TimeSpan.FromSeconds(10859) && session.Alarms[0].TimeLabel == "180分59秒",
                "Cap seconds at 59 with full minute range");
            session.EditAlarm(1, 0, true, "early.mp3", seconds: 45);
            Check(converter.FromValue(converter.ToValue(session.Alarms[1], config), config).TimeLabel == "0分45秒",
                "Sub-minute alarm survives BSIPA conversion");
            session.AddAlarm();
            Check(session.Alarms.Last().TimeLabel == "10分00秒", "New alarms start at 10 minutes 00 seconds");
        }

        private static void CheckSettings()
        {
            var config = new StopwatchConfig { AlarmEnabled = true };
            var session = new StopwatchSession(config);
            session.EditAlarm(1, 17, false, "休憩.wav", 135, seconds: 28);
            session.AddAlarm();
            var converter = new ListConverter<AlarmEntry, AlarmConverter>();
            var entryConverter = new AlarmConverter();
            var map = (IPA.Config.Data.Map)entryConverter.ToValue(config.Alarms[1], config);
            Check(map.Select(p => p.Key).SequenceEqual(new[] { "Minutes", "Seconds", "Enabled", "SoundFile", "Volume" }),
                "BSIPA can enumerate alarm fields during JSON save");
            var legacy = new StopwatchConfig();
            legacy.Alarms = Enumerable.Range(0, 3).Select(i =>
                entryConverter.FromValue(IPA.Config.Data.Value.Map(), legacy)).ToList();
            var recovered = new StopwatchSession(legacy);
            Check(recovered.Alarms.Select(a => a.Minutes).SequenceEqual(new[] { 10, 12, 15 })
                && recovered.Alarms.Select(a => a.SoundFile).Distinct().Count() == 3, "Recover legacy empty alarms");
            var copy = new StopwatchConfig { AlarmEnabled = true };
            copy.Alarms = converter.FromValue(converter.ToValue(config.Alarms, config), copy);
            Check(copy.Alarms.Count == 4 && copy.Alarms[1].Minutes == 17 && copy.Alarms[1].Seconds == 28 && !copy.Alarms[1].Enabled
                && copy.Alarms[1].SoundFile == "休憩.wav" && copy.Alarms[1].Volume == 135,
                "Saved alarm settings round-trip");
            var restored = new StopwatchSession(copy) { SceneName = "MainMenu" };
            var due = TimeSpan.FromMinutes(10);
            Check(restored.TakeDueAlarm(due) != null, "Restored alarms play");
            restored.DeleteAlarm(1);
            Check(restored.TakeDueAlarm(due) != null && restored.TakeDueAlarm(due) == null,
                "Deleting a different entry preserves playback state");
            copy.Alarms.Clear();
            Check(converter.FromValue(converter.ToValue(copy.Alarms, copy), config).Count == 0,
                "Empty list round-trip");
        }

        private static void CheckFiles(StopwatchSession session)
        {
            var temp = Path.Combine(Path.GetTempPath(), "EventTimeKeeper-" + Guid.NewGuid().ToString("N"));
            var files = new SoundFiles(temp);
            Check(files.Folder == Path.Combine(temp, "EventTimeKeeper"), "EventTimeKeeper audio directory");
            Directory.CreateDirectory(files.Folder);
            string[] names = { "alarm.wav", "休憩 1.OGG", "second.mp3", "ignore.txt", "alarm-2.wav", "alarm-3.wav" };
            try
            {
                files.Refresh(session);
                Check(files.FileCount == 0 && !Directory.EnumerateFiles(files.Folder).Any()
                    && session.Alarms[1].SoundFile == "12min.mp3", "An empty folder stays empty and preserves selections");
                foreach (string name in names)
                    File.WriteAllBytes(Path.Combine(files.Folder, name), new byte[] { 42 });
                session.EditAlarm(0, 10, true, names[1]);
                files.Refresh(session);
                Check(files.Names.Count == 5 && files.Names.Contains(names[2]), "Audio file filter");
                var added = Path.Combine(files.Folder, "追加 15分.wav");
                try
                {
                    File.WriteAllBytes(added, new byte[] { 42 });
                    files.Refresh(session);
                    Check(files.FileCount == 6 && files.Names.Contains("追加 15分.wav")
                        && session.Alarms[0].SoundFile == names[1], "Live audio reload keeps the selected sound");
                }
                finally { File.Delete(added); }
                files.Refresh(session);
                Check(files.FileCount == 5 && !files.Names.Contains("追加 15分.wav"), "Removed audio disappears after reload");
                Check(session.Alarms[0].SoundFile == names[1], "Japanese file retained");
                Check(File.ReadAllBytes(files.Resolve(names[0])).Length == 1, "Existing audio preserved");
                Check(files.Resolve("..\\outside.wav") == files.Resolve(names[0]), "Invalid selection fallback");
                File.Delete(files.Resolve(names[1]));
                files.Refresh(session);
                Check(session.Alarms[0].SoundFile == names[0], "Deleted file fallback");
                string[] clips = { "10min.mp3", "12min.mp3", "15min.mp3" };
                string[] tones = { "chime-1.mp3", "chime-2.mp3", "chime-3.mp3" };
                foreach (string name in names) File.Delete(Path.Combine(files.Folder, name));
                try
                {
                    foreach (var clip in clips.Concat(tones)) File.WriteAllBytes(Path.Combine(files.Folder, clip), new byte[] { 42 });
                    var fresh = new StopwatchSession(new StopwatchConfig { AlarmEnabled = true });
                    files.Refresh(fresh);
                    Check(fresh.Alarms.Select(a => a.SoundFile).SequenceEqual(clips),
                        "Fresh install assigns one matching MP3 to each preset");
                    Check(files.FileCount == 6 && clips.Concat(tones).All(files.Names.Contains),
                        "Three voice clips and three chimes are selectable without system files");
                    fresh.EditAlarm(0, 10, true, tones[0], 135);
                    fresh.EditAlarm(1, 12, true, "missing.mp3");
                    fresh.EditAlarm(2, 15, true, "missing.mp3");
                    files.Refresh(fresh);
                    Check(fresh.Alarms[0].SoundFile == tones[0] && fresh.Alarms[0].Volume == 135,
                        "Reload keeps the selected chime and volume");
                    Check(fresh.Alarms[1].SoundFile == clips[1] && fresh.Alarms[2].SoundFile == clips[2],
                        "Missing selections fall back to their own minute announcements");
                    File.Delete(files.Resolve(clips[1]));
                    files.Refresh(fresh);
                    Check(fresh.Alarms[1].SoundFile == tones[1] && files.FileCount == 5,
                        "Missing voice falls back to the corresponding bundled chime");
                    File.Delete(files.Resolve(tones[1]));
                    files.Refresh(fresh);
                    Check(files.FileCount == 4 && fresh.Alarms[1].SoundFile == tones[0]
                        && !File.Exists(Path.Combine(files.Folder, tones[1])), "Reload does not recreate deleted sounds");
                }
                finally
                {
                    foreach (var clip in clips.Concat(tones)) File.Delete(Path.Combine(files.Folder, clip));
                }
            }
            finally
            {
                foreach (string name in names) File.Delete(Path.Combine(files.Folder, name));
                Directory.Delete(files.Folder);
                Directory.Delete(temp);
            }
        }
    }
}
