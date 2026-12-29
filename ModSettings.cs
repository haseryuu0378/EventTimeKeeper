using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components.Settings;
using BeatSaberMarkupLanguage.Parser;
using UnityEngine;
using UnityEngine.UI;

namespace EventTimeKeeper
{
    internal sealed class ModSettings
    {
        private readonly StopwatchSession _session;
        private readonly AlarmPlayer _player;
        private readonly SoundFiles _files;
        private StopwatchConfig _config => _session.Config;
        internal event Action AlarmChanged;
        internal event Action PositionChanged;

        [UIParams] private BSMLParserParams _parser = null;

        [UIValue("alarm-volume")]
        private int AlarmVolume
        {
            get => _config.AlarmVolume;
            set
            {
                if (_updating) return;
                _config.AlarmVolume = Mathf.Clamp(value, 0, 300);
                RefreshPlaybackVolume();
            }
        }

        [UIComponent("entry-volume-slider")] private SliderSetting _entryVolume = null;
        [UIComponent("playback-volume")] private TMPro.TMP_Text _playbackVolume = null;

        [UIValue("entry-volume")]
        private int EntryVolume
        {
            get => Current?.Volume ?? 100;
            set
            {
                if (_updating || Current == null || Current.Volume == value) return;
                _session.EditAlarm(_index, Minutes, Enabled, Current.SoundFile, value);
                RefreshPlaybackVolume();
            }
        }

        private void RefreshPlaybackVolume()
        {
            if (_playbackVolume == null) return;
            if (Current == null)
            {
                _playbackVolume.text = "再生音量  —";
                return;
            }
            float percent = _session.PlaybackGain(Current) * 100f;
            string note = percent == 0f ? "（消音）" : percent >= 300f ? "（上限）" : "";
            _playbackVolume.text = $"再生音量  {percent:0.##}%{note}";
        }

        [UIValue("desktop-enabled")]
        private bool DesktopEnabled { get => _config.DesktopEnabled; set => _config.DesktopEnabled = value; }
        [UIValue("desktop-menu")]
        private bool DesktopMenu { get => _config.DesktopMenu; set => _config.DesktopMenu = value; }
        [UIValue("desktop-game")]
        private bool DesktopGameplay { get => _config.DesktopGameplay; set => _config.DesktopGameplay = value; }
        [UIValue("desktop-ms")]
        private bool DesktopMilliseconds { get => _config.DesktopMilliseconds; set => _config.DesktopMilliseconds = value; }
        [UIValue("show-hours")]
        private bool ShowHours { get => _config.ShowHours; set => _config.ShowHours = value; }
        [UIValue("desktop-opacity")]
        private int DesktopOpacity { get => _config.DesktopOpacity; set => _config.DesktopOpacity = value; }

        [UIValue("positions")] private readonly string[] _positions =
            { "左上", "上中央", "右上", "左中央", "中央", "右中央", "左下", "下中央", "右下", "カスタム" };
        [UIValue("sizes")] private readonly string[] _sizes = { "小", "中", "大" };
        [UIComponent("pc-location")] private DropDownListSetting _location = null;
        [UIComponent("pc-x")] private SliderSetting _desktopX = null;
        [UIComponent("pc-y")] private SliderSetting _desktopY = null;

        [UIValue("desktop-x")]
        private int DesktopX { get => _config.DesktopX; set => SetDesktopPosition(value, DesktopY); }
        [UIValue("desktop-y")]
        private int DesktopY { get => _config.DesktopY; set => SetDesktopPosition(DesktopX, value); }

        [UIValue("desktop-position")]
        private string DesktopPosition
        {
            get => _positions[DesktopX % 50 == 0 && DesktopY % 50 == 0 ? DesktopY / 50 * 3 + DesktopX / 50 : 9];
            set
            {
                int i = Array.IndexOf(_positions, value);
                if (i >= 0 && i < 9) SetDesktopPosition(i % 3 * 50, i / 3 * 50);
            }
        }

        private void SetDesktopPosition(int x, int y)
        {
            if (_updating || (x == DesktopX && y == DesktopY)) return;
            _updating = true;
            try
            {
                bool changeX = x != DesktopX, changeY = y != DesktopY;
                _config.DesktopX = x;
                _config.DesktopY = y;
                if (_location != null) _location.ReceiveValue();
                if (changeX && _desktopX != null) _desktopX.ReceiveValue();
                if (changeY && _desktopY != null) _desktopY.ReceiveValue();
            }
            finally { _updating = false; }
        }

        [UIValue("desktop-size")]
        private string DesktopSize
        {
            get => _sizes[Mathf.Clamp(_config.DesktopSize, 0, _sizes.Length - 1)];
            set => _config.DesktopSize = Array.IndexOf(_sizes, value);
        }

        [UIValue("desktop-color")]
        private Color DesktopColor
        {
            get => DesktopClock.Unpack(_config.DesktopTextRgb);
            set => _config.DesktopTextRgb = DesktopClock.Pack(value);
        }

        [UIValue("desktop-background")]
        private Color DesktopBackground
        {
            get => DesktopClock.Unpack(_config.DesktopBackgroundRgb);
            set => _config.DesktopBackgroundRgb = DesktopClock.Pack(value);
        }

        // Both settings entry points share the session but own their BSML components.
        internal void RefreshView()
        {
            if (_parser == null || _alarms == null) return;
            RefreshFiles();
            RefreshEditor();
            _updating = true;
            try { _parser.EmitEvent("cancel"); } // BSML reloads controls from the saved values.
            finally { _updating = false; }
        }

        [UIComponent("x-slider")] private SliderSetting _xSlider = null;
        [UIComponent("y-slider")] private SliderSetting _ySlider = null;
        [UIComponent("z-slider")] private SliderSetting _zSlider = null;
        [UIComponent("tilt-slider")] private SliderSetting _tiltSlider = null;

        [UIComponent("file-list")] private DropDownListSetting _dropdown = null;

        internal ModSettings(StopwatchSession session, AlarmPlayer player, SoundFiles files)
        {
            _session = session;
            _player = player;
            _files = files;
        }

        internal ModSettings CreateShortcutView()
        {
            var view = new ModSettings(_session, _player, _files);
            view.PositionChanged += () => PositionChanged?.Invoke();
            view.AlarmChanged += () => AlarmChanged?.Invoke();
            return view;
        }

        private int _index;
        private bool _updating;
        private AlarmEntry Current => _index < _session.Alarms.Count ? _session.Alarms[_index] : null;

        [UIComponent("alarm-list")] private DropDownListSetting _alarms = null;
        [UIComponent("enabled-toggle")] private ToggleSetting _enabled = null;
        [UIComponent("minutes-slider")] private SliderSetting _minutes = null;
        [UIComponent("delete")] private Button _delete = null;
        [UIComponent("preview-button")] private Button _preview = null;
        [UIComponent("output-list")] private DropDownListSetting _output = null;

        [UIValue("alarm-labels")]
        private List<string> Labels => _session.Alarms.Count == 0
            ? new List<string> { "未登録" }
            : _session.Alarms.Select((a, i) => $"{i + 1}   {a.Minutes}分   {(a.Enabled ? "ON" : "OFF")}").ToList();

        [UIValue("alarm-choice")]
        private string Choice
        {
            get => Current == null ? Labels[0] : Labels[_index];
            set
            {
                if (_updating) return;
                int index = Labels.IndexOf(value);
                if (index < 0 || index == _index) return;
                _index = index;
                RefreshEditor();
            }
        }

        [UIAction("#post-parse")]
        private void RefreshEditor()
        {
            _updating = true;
            try
            {
                RefreshChoices(_alarms, Labels);
                bool exists = Current != null;
                _delete.interactable = _preview.interactable = exists;
                _enabled.Interactable = _minutes.Interactable = _dropdown.Interactable = exists;
                _entryVolume.Interactable = exists;
                _alarms.Interactable = exists;
                _enabled.ReceiveValue();
                _minutes.ReceiveValue();
                _entryVolume.ReceiveValue();
                RefreshPlaybackVolume();
                _dropdown.ReceiveValue();
            }
            finally { _updating = false; }
            AlarmChanged?.Invoke();
        }

        private static void RefreshChoices(DropDownListSetting control, System.Collections.IList options)
        {
            control.Values = options;
            control.UpdateChoices();
            control.ReceiveValue();
        }

        [UIAction("add-alarm")]
        private void AddAlarm()
        {
            _session.AddAlarm();
            _index = _session.Alarms.Count - 1;
            RefreshEditor();
        }

        [UIAction("delete-alarm")]
        private void DeleteAlarm()
        {
            if (Current == null) return;
            _player.StopPreview();
            _session.DeleteAlarm(_index);
            _index = Math.Max(0, Math.Min(_index, _session.Alarms.Count - 1));
            RefreshEditor();
        }

        private void ChangeAlarm(int minutes, bool enabled, string file)
        {
            if (_updating || Current == null) return;
            if (Current.Minutes == minutes && Current.Enabled == enabled && Current.SoundFile == file) return;
            _session.EditAlarm(_index, minutes, enabled, file);
            _updating = true;
            try { RefreshChoices(_alarms, Labels); }
            finally { _updating = false; }
            AlarmChanged?.Invoke();
        }

        [UIValue("enabled")]
        private bool Enabled
        {
            get => Current?.Enabled ?? false;
            set => ChangeAlarm(Minutes, value, Selected);
        }

        [UIValue("minutes")]
        private int Minutes
        {
            get => Current?.Minutes ?? 10;
            set => ChangeAlarm(value, Enabled, Selected);
        }

        [UIValue("outputs")]
        private List<DeviceOutput.Endpoint> Outputs { get; set; }

        [UIValue("output")]
        private DeviceOutput.Endpoint Output
        {
            get => Outputs.FirstOrDefault(d => d.Id == _config.OutputDevice) ?? Outputs[0];
            set
            {
                if (_updating || value == null || _config.OutputDevice == value.Id) return;
                _player.Silence();
                _config.OutputDevice = value.Id;
            }
        }

        private void RefreshOutputs()
        {
            Outputs = new List<DeviceOutput.Endpoint> { new DeviceOutput.Endpoint { Id = "", Name = "ゲーム音" } };
            try { Outputs.AddRange(DeviceOutput.Enumerate()); }
            catch (Exception ex) { Plugin.Log.Warn("Cannot list audio devices: " + ex.Message); }
            if (!string.IsNullOrEmpty(_config.OutputDevice) && Outputs.All(d => d.Id != _config.OutputDevice))
                Outputs.Add(new DeviceOutput.Endpoint { Id = _config.OutputDevice, Name = "未接続（消音）" });
            if (_output != null) RefreshChoices(_output, Outputs);
        }

        [UIValue("immediate")]
        private bool Immediate
        {
            get => _config.PlayImmediately;
            set => _config.PlayImmediately = value;
        }

        [UIValue("files")]
        private List<string> Files => _files.Names;

        [UIValue("selected")]
        private string Selected
        {
            get => Current?.SoundFile ?? Files[0];
            set
            {
                if (Files.Contains(value)) ChangeAlarm(Minutes, Enabled, value);
            }
        }

        [UIComponent("reload-status")] private TMPro.TMP_Text _reloadStatus = null;

        [UIAction("refresh-files")]
        internal void RefreshFiles()
        {
            if (_index >= _session.Alarms.Count) _index = 0;
            _updating = true;
            try
            {
                RefreshOutputs();
                _files.Refresh(_session);
                if (_dropdown != null) RefreshChoices(_dropdown, Files);
                if (_reloadStatus != null) _reloadStatus.text = $"読込完了  {_files.FileCount} 件";
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                if (_reloadStatus != null) _reloadStatus.text = "読込失敗";
                Plugin.Log.Warn("Cannot refresh alarm files: " + ex.Message);
            }
            finally { _updating = false; }
        }

        [UIAction("preview")]
        private void Preview()
        {
            if (Current != null) _player.Play(Current, true);
        }

        [UIAction("silence")]
        private void Silence() => _player.Silence();

        internal Vector3 Position => new Vector3(X, Y, Z);
        internal Quaternion Rotation => Quaternion.Euler(Tilt, _config.Yaw, _config.Roll);

        internal void SavePlacement(Vector3 position, Quaternion rotation)
        {
            var angles = rotation.eulerAngles;
            _config.X = Mathf.Clamp(position.x, -3f, 3f);
            _config.Y = Mathf.Clamp(position.y, 0.01f, 2.51f);
            _config.Z = Mathf.Clamp(position.z, 0.5f, 4f);
            _config.Tilt = Mathf.DeltaAngle(0f, angles.x);
            _config.Yaw = angles.y;
            _config.Roll = angles.z;
            PositionChanged?.Invoke();
            RefreshPlacement();
        }

        private void RefreshPlacement()
        {
            if (_xSlider == null) return;
            _updating = true;
            try
            {
                _xSlider.ReceiveValue();
                _ySlider.ReceiveValue();
                _zSlider.ReceiveValue();
                _tiltSlider.ReceiveValue();
            }
            finally { _updating = false; }
        }

        [UIValue("x")]
        private float X
        {
            get => _config.X;
            set { if (!_updating) { _config.X = value; PositionChanged?.Invoke(); } }
        }

        [UIValue("y")]
        private float Y
        {
            get => _config.Y;
            set { if (!_updating) { _config.Y = value; PositionChanged?.Invoke(); } }
        }

        [UIValue("z")]
        private float Z
        {
            get => _config.Z;
            set { if (!_updating) { _config.Z = value; PositionChanged?.Invoke(); } }
        }

        [UIValue("tilt")]
        private float Tilt
        {
            get => _config.Tilt;
            set { if (!_updating) { _config.Tilt = value; PositionChanged?.Invoke(); } }
        }

        [UIAction("defaults")]
        private void RestorePosition()
        {
            var defaults = new StopwatchConfig();
            SavePlacement(new Vector3(defaults.X, defaults.Y, defaults.Z), Quaternion.Euler(defaults.Tilt, 0, 0));
        }
    }
}
