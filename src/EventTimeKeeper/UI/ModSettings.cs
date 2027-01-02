using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.Components.Settings;
using BeatSaberMarkupLanguage.Parser;
using UnityEngine;

namespace EventTimeKeeper
{
    internal sealed class ModSettings
    {
        private readonly StopwatchSession _session;
        private readonly AlarmPlayer _player;
        private readonly SoundFiles _files;
        private ModSettings _peer;
        private StopwatchConfig _config => _session.Config;
        internal event Action AlarmChanged;
        internal event Action PositionChanged;

        [UIParams] private BSMLParserParams _parser = null;

        [UIValue("mod-enabled")]
        private bool ModEnabled
        {
            get => _config.ModEnabled;
            set
            {
                if (_updating || _config.ModEnabled == value) return;
                _session.SetEnabled(value);
                if (!value) _player.Silence();
            }
        }

        [UIComponent("alarm-master")] private ToggleSetting _alarmMaster = null;

        [UIComponent("list-master")] private ToggleSetting _listMaster = null;

        [UIValue("alarm-enabled")]
        private bool AlarmEnabled
        {
            get => _config.AlarmEnabled;
            set
            {
                if (_updating || _config.AlarmEnabled == value) return;
                _session.SetAlarmEnabled(value);
                SyncAlarmSwitch();
                if (!value) _player.Silence();
                AlarmChanged?.Invoke();
            }
        }

        internal void SyncAlarmSwitch()
        {
            RefreshAlarmSwitch();
            _peer?.RefreshAlarmSwitch();
        }

        private void RefreshAlarmSwitch()
        {
            if (_alarmMaster != null) _alarmMaster.ReceiveValue();
            if (_listMaster != null) _listMaster.ReceiveValue();
        }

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

        [UIValue("panel-size")]
        private int PanelSize
        {
            get => _config.PanelSizePercent;
            set
            {
                if (_updating || _config.PanelSizePercent == value) return;
                _config.PanelSizePercent = value;
                PositionChanged?.Invoke();
            }
        }

        [UIValue("panel-menu")]
        private bool PanelMenu { get => _config.PanelMenu; set => _config.PanelMenu = value; }
        [UIValue("panel-game")]
        private bool PanelGameplay { get => _config.PanelGameplay; set => _config.PanelGameplay = value; }

        [UIValue("show-next-alarm")]
        private bool ShowNextAlarm { get => _config.ShowNextAlarm; set => _config.ShowNextAlarm = value; }

        [UIValue("camera-panel")]
        private bool ShowPanelInCameras
        {
            get => _config.ShowPanelInCameras;
            set { if (!_updating) _config.ShowPanelInCameras = value; }
        }

        [UIValue("desktop-enabled")]
        private bool DesktopEnabled { get => _config.DesktopEnabled; set => _config.DesktopEnabled = value; }
        [UIValue("desktop-menu")]
        private bool DesktopMenu { get => _config.DesktopMenu; set => _config.DesktopMenu = value; }
        [UIValue("desktop-game")]
        private bool DesktopGameplay { get => _config.DesktopGameplay; set => _config.DesktopGameplay = value; }
        [UIValue("desktop-ms")]
        private bool DesktopMilliseconds { get => _config.DesktopMilliseconds; set { _config.DesktopMilliseconds = value; RefreshPreview(); } }
        [UIValue("show-hours")]
        private bool ShowHours { get => _config.ShowHours; set => _config.ShowHours = value; }
        [UIValue("desktop-opacity")]
        private int DesktopOpacity { get => _config.DesktopOpacity; set { _config.DesktopOpacity = value; RefreshPreview(); } }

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
            set { _config.DesktopSize = Array.IndexOf(_sizes, value); RefreshPreview(); }
        }

        [UIValue("desktop-color")]
        private Color DesktopColor
        {
            get => DesktopClock.Unpack(_config.DesktopTextRgb);
            set { _config.DesktopTextRgb = DesktopClock.Pack(value); RefreshPreview(); }
        }

        [UIValue("desktop-background")]
        private Color DesktopBackground
        {
            get => DesktopClock.Unpack(_config.DesktopBackgroundRgb);
            set { _config.DesktopBackgroundRgb = DesktopClock.Pack(value); RefreshPreview(); }
        }

        [UIComponent("window-preview")] private TMPro.TMP_Text _preview = null;
        private WindowPreview _sample;

        private void InitializePreview()
        {
            _preview.text = "";
            _preview.raycastTarget = false;
            _sample = new WindowPreview(_preview.rectTransform);
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (_preview != null) _sample?.Show(_config);
        }

        // Both settings entry points share the session but own their BSML components.
        internal void RefreshView()
        {
            if (_parser == null || _alarms == null) return;
            ShowList();
            _updating = true;
            try
            {
                // The shortcut may have reloaded sounds while this view was closed.
                if (_dropdown != null && !ReferenceEquals(_dropdown.Values, Files))
                    RefreshChoices(_dropdown, Files);
                _parser.EmitEvent("cancel");
                RefreshPreview();
            }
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
            var view = new ModSettings(_session, _player, _files) { _peer = this };
            _peer = view;
            view.PositionChanged += () => PositionChanged?.Invoke();
            view.AlarmChanged += () => AlarmChanged?.Invoke();
            return view;
        }

        private int _index = -1;
        private bool _updating;
        private AlarmEntry Current => _index >= 0 && _index < _session.Alarms.Count ? _session.Alarms[_index] : null;

        [UIComponent("tabs")] private TabSelector _tabs = null;
        [UIObject("overview")] private GameObject _overview = null;
        [UIObject("editor")] private GameObject _editor = null;
        [UIObject("confirm-delete")] private GameObject _confirmation = null;
        [UIComponent("delete-question")] private TMPro.TMP_Text _question = null;
        [UIComponent("alarm-count")] private TMPro.TMP_Text _count = null;
        [UIComponent("empty")] private TMPro.TMP_Text _empty = null;
        [UIComponent("editor-title")] private TMPro.TMP_Text _title = null;
        [UIComponent("alarm-list")] private CustomCellListTableData _alarms = null;
        [UIComponent("enabled-toggle")] private ToggleSetting _enabled = null;
        [UIComponent("minutes-slider")] private SliderSetting _minutes = null;
        [UIComponent("seconds-slider")] private SliderSetting _seconds = null;

        // The custom-list template binds to an individual row, not to ModSettings.
        private sealed class AlarmRow
        {
            private readonly ModSettings _owner;
            private readonly int _index;
            [UIValue("row-status")] private string Status { get; }
            [UIValue("row-label")] private string Label { get; }

            internal AlarmRow(ModSettings owner, int index, AlarmEntry alarm)
            {
                _owner = owner;
                _index = index;
                Status = alarm.Enabled ? "<color=#60FFB5><b>ON</b></color>" : "<color=#FFB467><b>OFF</b></color>";
                string time = alarm.Due == TimeSpan.Zero ? "未設定" : alarm.TimeLabel;
                string details = $"#{index + 1}    {time}    {alarm.Volume}%";
                Label = alarm.Active ? details : $"<color=#ADB5C5>{details}</color>";
            }

            [UIAction("toggle-row")] private void Toggle() => _owner.ToggleRow(_index);
            [UIAction("edit-row")] private void Edit() => _owner.Edit(_index);
            [UIAction("delete-row")] private void Delete() => _owner.AskToDelete(_index);
        }

        [UIValue("alarm-rows")]
        private List<AlarmRow> Rows => _session.Alarms.Select((a, i) => new AlarmRow(this, i, a)).ToList();

        [UIAction("#post-parse")]
        private void InitializePages()
        {
            InitializePreview();
            _tabs.TextSegmentedControl.didSelectCellEvent += TabChanged;
            ShowList();
        }

        private void TabChanged(HMUI.SegmentedControl control, int index)
        {
            if (_index >= 0) ShowList();
        }

        [UIAction("back-to-list")]
        private void ShowList()
        {
            if (_index >= 0) _player.StopPreview();
            _index = -1;
            _editor.SetActive(false);
            _confirmation.SetActive(false);
            _overview.SetActive(true);
            RefreshRows(false);
        }

        private void ToggleRow(int index)
        {
            if (_index >= 0 || index < 0 || index >= _session.Alarms.Count) return;
            _session.ToggleEntry(index);
            RefreshRows(true);
            AlarmChanged?.Invoke();
        }

        private void RefreshRows(bool keepPosition)
        {
            int count = _session.Alarms.Count;
            int enabled = _session.Alarms.Count(a => a.Active);
            _count.text = $"アラーム  {count} 件    ON  {enabled} 件";
            _empty.gameObject.SetActive(count == 0);
            _alarms.Data = Rows;
            if (keepPosition) _alarms.TableView.ReloadDataKeepingPosition();
            else _alarms.TableView.ReloadData();
        }

        internal bool TryBack()
        {
            if (_index < 0) return false;
            ShowList();
            return true;
        }

        private void Edit(int index)
        {
            if (index < 0 || index >= _session.Alarms.Count) return;
            _index = index;
            _overview.SetActive(false);
            _confirmation.SetActive(false);
            _editor.SetActive(true);
            _updating = true;
            try
            {
                UpdateEditorTitle();
                _enabled.ReceiveValue();
                _minutes.ReceiveValue();
                _seconds.ReceiveValue();
                _entryVolume.ReceiveValue();
                RefreshChoices(_dropdown, Files);
                RefreshPlaybackVolume();
                _reloadStatus.text = $"音声  {_files.FileCount} 件";
            }
            finally { _updating = false; }
        }

        private void AskToDelete(int index)
        {
            if (index < 0 || index >= _session.Alarms.Count) return;
            _index = index;
            _question.text = $"#{index + 1}  {Current.TimeLabel}のアラームを削除しますか？";
            _overview.SetActive(false);
            _confirmation.SetActive(true);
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
            AlarmChanged?.Invoke();
            Edit(_session.Alarms.Count - 1);
        }

        [UIAction("confirm-delete")]
        private void DeleteAlarm()
        {
            if (!_confirmation.activeSelf || Current == null) return;
            _session.DeleteAlarm(_index);
            ShowList();
            AlarmChanged?.Invoke();
        }

        private void UpdateEditorTitle()
        {
            string time = Current.Due == TimeSpan.Zero ? "未設定" : Current.TimeLabel;
            _title.text = $"アラーム  #{_index + 1}    {time}";
        }

        private void ChangeAlarm(int minutes, bool enabled, string file, int? seconds = null)
        {
            if (_updating || Current == null) return;
            var before = Current;
            _session.EditAlarm(_index, minutes, enabled, file, seconds: seconds);
            if (ReferenceEquals(Current, before)) return;
            UpdateEditorTitle();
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

        [UIValue("seconds")]
        private int Seconds
        {
            get => Current?.Seconds ?? 0;
            set => ChangeAlarm(Minutes, Enabled, Selected, value);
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
            if (_index >= _session.Alarms.Count) _index = -1;
            _updating = true;
            try
            {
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
            if (!_config.ModEnabled)
            {
                _reloadStatus.text = "全機能 OFF";
                return;
            }
            if (Current != null) _player.Play(Current, true);
        }

        [UIAction("silence")]
        private void Silence() => _player.Silence();

        internal Vector3 Position => new Vector3(X, Y, Z);
        internal Quaternion Rotation => Quaternion.Euler(Tilt, _config.Yaw, _config.Roll);

        [UIComponent("position-lock-toggle")] private ToggleSetting _positionLock = null;

        [UIValue("position-locked")]
        internal bool PositionLocked
        {
            get => _config.PositionLocked;
            set
            {
                if (_updating || _config.PositionLocked == value) return;
                _config.PositionLocked = value;
                RefreshPositionLock();
                _peer?.RefreshPositionLock();
            }
        }

        private void RefreshPositionLock()
        {
            if (_positionLock == null) return;
            _updating = true;
            try { _positionLock.ReceiveValue(); }
            finally { _updating = false; }
        }

        private static Vector3 ClampPosition(Vector3 position) => new Vector3(
            Mathf.Clamp(position.x, -3f, 3f), Mathf.Clamp(position.y, 0.01f, 2.51f), Mathf.Clamp(position.z, 0.5f, 4f));

        // Preview the live transform without committing slider rounding or moving the handle.
        internal void PreviewPlacement(Vector3 position, Quaternion rotation)
        {
            var clamped = ClampPosition(position);
            float tilt = Mathf.DeltaAngle(0f, rotation.eulerAngles.x);
            ShowPlacement(clamped, tilt);
            _peer?.ShowPlacement(clamped, tilt);
        }

        internal void SavePlacement(Vector3 position, Quaternion rotation)
        {
            var clamped = ClampPosition(position);
            var angles = rotation.eulerAngles;
            _config.X = clamped.x;
            _config.Y = clamped.y;
            _config.Z = clamped.z;
            _config.Tilt = Mathf.DeltaAngle(0f, angles.x);
            _config.Yaw = angles.y;
            _config.Roll = angles.z;
            ShowPlacement(clamped, _config.Tilt);
            PlacementChanged();
        }

        private void PlacementChanged()
        {
            _peer?.ShowPlacement(Position, Tilt);
            PositionChanged?.Invoke();
        }

        private void ShowPlacement(Vector3 position, float tilt)
        {
            if (_xSlider == null) return;
            _updating = true;
            try
            {
                _xSlider.Value = position.x;
                _ySlider.Value = position.y;
                _zSlider.Value = position.z;
                _tiltSlider.Value = tilt;
            }
            finally { _updating = false; }
        }

        [UIValue("x")]
        private float X
        {
            get => _config.X;
            set { if (!_updating) { _config.X = value; PlacementChanged(); } }
        }

        [UIValue("y")]
        private float Y
        {
            get => _config.Y;
            set { if (!_updating) { _config.Y = value; PlacementChanged(); } }
        }

        [UIValue("z")]
        private float Z
        {
            get => _config.Z;
            set { if (!_updating) { _config.Z = value; PlacementChanged(); } }
        }

        [UIValue("tilt")]
        private float Tilt
        {
            get => _config.Tilt;
            set { if (!_updating) { _config.Tilt = value; PlacementChanged(); } }
        }

        [UIAction("defaults")]
        private void RestorePosition()
        {
            var defaults = new StopwatchConfig();
            SavePlacement(new Vector3(defaults.X, defaults.Y, defaults.Z), Quaternion.Euler(defaults.Tilt, defaults.Yaw, defaults.Roll));
        }
    }
}
