using System;
using System.Collections;
using System.Linq;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.FloatingScreen;
using IPA.Loader;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EventTimeKeeper
{
    internal sealed class StopwatchController : MonoBehaviour
    {
        private StopwatchSession _timer;
        private AlarmPlayer _player;
        private ModSettings _settings;
        private Action _registerSettings;
        private FloatingScreen _screen;
        private bool _dragging;
        private bool _positionLocked;
        private PadlockIcon _padlock;
        private int _lastVersion = -1;
        private int _lastLength;

        [UIComponent("position-lock")] private Button _positionLock = null;
        [UIComponent("controls-lock")] private Button _controlsLock = null;

        [UIComponent("alarm-button")] private Button _alarm = null;
        [UIComponent("time")] private TMP_Text _time = null;
        [UIComponent("timer-button")] private Button _timerButton = null;
        [UIComponent("reset-button")] private Button _reset = null;

        internal void Initialize(StopwatchSession timer, ModSettings settings, AlarmPlayer player, Action registerSettings)
        {
            _timer = timer;
            _player = player;
            _settings = settings;
            _registerSettings = registerSettings;
        }

        private IEnumerator Start()
        {
            // Let the menu's Zenject installers initialize the BSML parser first.
            yield return null;
            try
            {
                _registerSettings();
            }
            catch (Exception ex)
            {
                Plugin.Log.Error("Cannot register settings: " + ex);
            }

            try
            {
                _screen = FloatingScreen.CreateFloatingScreen(
                    new Vector2(118f, 34f), false, _settings.Position, _settings.Rotation, 0f, true);
                _screen.transform.SetParent(transform, true);
                _screen.transform.localScale = Vector3.one * _timer.PanelScale;
                var markup = Utilities.GetResourceContent(
                    typeof(StopwatchController).Assembly, "EventTimeKeeper.Clock.bsml");
                BSMLParser.Instance.Parse(markup, _screen.gameObject, this);
                // Fit long labels such as ALARM OFF and multi-digit alarm counts on one line.
                foreach (var button in new[] { _controlsLock, _timerButton, _reset, _alarm })
                {
                    var label = button.GetComponentInChildren<TMP_Text>(true);
                    label.enableWordWrapping = false;
                    label.fontSizeMin = 2.5f;
                    label.fontSizeMax = label.fontSize;
                    label.enableAutoSizing = true;
                }
                _time.enableAutoSizing = false;
                _time.richText = true;
                _time.raycastTarget = false;
                // Use BSML's invisible handle over the digits only, clear of all buttons.
                _screen.HandleSide = FloatingScreen.Side.Full;
                _screen.Handle.transform.localPosition = new Vector3(-14f, 8f, -0.6f);
                _screen.Handle.transform.localScale = new Vector3(78f, 14f, 1f);
                _screen.HandleGrabbed += Grabbed;
                _screen.HandleReleased += Released;
                _padlock = PadlockIcon.Create(_positionLock);
                UpdatePositionLock();
                RefreshControls();
                _settings.PositionChanged += MoveScreen;
                _settings.AlarmChanged += UpdateAlarm;
                ConfigureCameras();
                _screen.gameObject.SetActive(_timer.Config.ModEnabled);
            }
            catch (Exception ex)
            {
                Plugin.Log.Error(ex.ToString());
                gameObject.SetActive(false);
            }
        }

        private int _headsetLayer = -1;
        private bool _headsetReady;
        private int _normalLayer;
        private Type _cameraPlus, _camera2;
        private Canvas _panelCanvas;
        private Camera _hiddenFor;

        private void ConfigureCameras()
        {
            _panelCanvas = _screen.GetComponent<Canvas>();
            _normalLayer = _screen.gameObject.layer;
            _cameraPlus = PluginManager.GetPluginFromId("CameraPlus")?.Assembly?.GetType("CameraPlus.Behaviours.CameraPlusBehaviour");
            _camera2 = PluginManager.GetPluginFromId("Camera2")?.Assembly?.GetType("Camera2.Behaviours.Cam2");
            try
            {
                var layers = PluginManager.GetPluginFromId("NalulunaUtils")?.Assembly?.GetType("NalulunaUtils.Layers");
                if (layers?.GetField("hmdOnly")?.GetValue(null) is int layer && layer > 0 && layer < 32)
                    _headsetLayer = layer;
            }
            catch (Exception ex)
            {
                Plugin.Log.Warn("Cannot detect the optional headset layer: " + ex.Message);
            }
            if (_cameraPlus == null && _camera2 == null && _headsetLayer < 0) return;
            Camera.onPreCull += BeforeCamera;
            Camera.onPostRender += AfterCamera;
        }

        private void BeforeCamera(Camera camera)
        {
            if (_panelCanvas == null || !_timer.Config.ModEnabled) return;
            bool show = _timer.Config.ShowPanelInCameras;
            if (camera.stereoEnabled && _headsetLayer >= 0 && (camera.cullingMask & (1 << _headsetLayer)) != 0)
                _headsetReady = true;

            // Keep the VR pointer collider on its original layer. Only move UI on mode changes.
            int layer = !show && _headsetReady ? _headsetLayer : _normalLayer;
            if (_screen.gameObject.layer != layer)
                foreach (var child in _screen.GetComponentsInChildren<Transform>(true))
                    if (child.gameObject != _screen.Handle) child.gameObject.layer = layer;

            // Without a dedicated HMD layer, hide this canvas only for the camera
            // rendering a spectator view. Leave camera masks and other UI intact.
            if (show || camera.stereoEnabled || (camera.cullingMask & (1 << layer)) == 0 || !_panelCanvas.enabled) return;
            if ((_cameraPlus == null || camera.GetComponentInParent(_cameraPlus) == null) &&
                (_camera2 == null || camera.GetComponentInParent(_camera2) == null)) return;
            _hiddenFor = camera;
            _panelCanvas.enabled = false;
        }

        private void AfterCamera(Camera camera)
        {
            if (_hiddenFor != camera) return;
            if (_panelCanvas != null) _panelCanvas.enabled = true;
            _hiddenFor = null;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= BeforeCamera;
            Camera.onPostRender -= AfterCamera;
            if (_hiddenFor != null) AfterCamera(_hiddenFor);
        }

        private void OnDestroy()
        {
            if (_screen != null)
            {
                _screen.HandleGrabbed -= Grabbed;
                _screen.HandleReleased -= Released;
            }
            if (_settings != null)
            {
                _settings.PositionChanged -= MoveScreen;
                _settings.AlarmChanged -= UpdateAlarm;
            }
        }

        private void MoveScreen()
        {
            _screen.transform.SetPositionAndRotation(_settings.Position, _settings.Rotation);
            _screen.transform.localScale = Vector3.one * _timer.PanelScale;
        }

        private void Grabbed(object sender, FloatingScreenHandleEventArgs args)
        {
            _dragging = true;
            _positionLock.interactable = false;
        }

        private void Released(object sender, FloatingScreenHandleEventArgs args)
        {
            if (!_dragging) return;
            _dragging = false;
            _positionLock.interactable = true;
            _settings.SavePlacement(args.Position, args.Rotation);
            UpdatePositionLock();
        }

        [UIAction("toggle-position")]
        private void TogglePosition()
        {
            if (_dragging) return;
            _settings.PositionLocked = !_settings.PositionLocked;
            UpdatePositionLock();
        }

        private void UpdatePositionLock()
        {
            _positionLocked = _settings.PositionLocked;
            _screen.ShowHandle = !_positionLocked;
            _time.color = _positionLocked ? new Color32(103, 244, 255, 255) : new Color32(255, 214, 97, 255);
            _padlock.SetLocked(_positionLocked);
        }

        [UIAction("toggle-controls")]
        private void ToggleControls()
        {
            _timer.Config.ControlsLocked = !_timer.Config.ControlsLocked;
            RefreshControls();
        }

        [UIAction("toggle-timer")]
        private void ToggleTimer()
        {
            _timer.ToggleRunning();
            RefreshControls();
        }

        [UIAction("reset")]
        private void ResetTimer()
        {
            if (!_timer.Config.ControlsLocked && !_timer.IsRunning)
            {
                _timer.Reset();
                _player.Silence();
                RefreshControls();
            }
        }

        [UIAction("toggle-alarm")]
        private void ToggleAlarm()
        {
            if (_timer.Config.ControlsLocked) return;
            _timer.ToggleAlarm();
            _settings.SyncAlarmSwitch();
            if (!_timer.Config.AlarmEnabled) _player.Silence();
            UpdateAlarm();
        }

        private void UpdateAlarm()
        {
            int count = _timer.Alarms.Count(alarm => alarm.Active);
            BeatSaberUI.SetButtonText(_alarm, _timer.Config.AlarmEnabled
                ? $"ON  {count}/{_timer.Alarms.Count}" : "ALARM OFF");
        }

        private void RefreshControls()
        {
            BeatSaberUI.SetButtonText(_timerButton, _timer.IsRunning ? "STOP" : "START");
            bool unlocked = !_timer.Config.ControlsLocked;
            BeatSaberUI.SetButtonText(_controlsLock, unlocked ? "LOCK" : "UNLOCK");
            _timerButton.interactable = _alarm.interactable = unlocked;
            _reset.interactable = unlocked && !_timer.IsRunning && _timer.Elapsed.Ticks > 0;
            UpdateAlarm();
            RenderTime();
        }

        private void Update()
        {
            if (_screen == null || _time == null) return;
            if (!_dragging && _positionLocked != _settings.PositionLocked) UpdatePositionLock();
            bool enabled = _timer.Config.ModEnabled;
            if (_screen.gameObject.activeSelf != enabled)
            {
                _screen.gameObject.SetActive(enabled);
                if (enabled) RefreshControls();
            }
            if (enabled) RenderTime();
        }

        // BSML moves the handle in Update. Read the resulting pose afterwards.
        private void LateUpdate()
        {
            if (!_dragging || _screen == null || !_timer.Config.ModEnabled) return;
            var panel = _screen.transform;
            _settings.PreviewPlacement(panel.position, panel.rotation);
        }

        private void RenderTime()
        {
            var text = _timer.DisplayText(Time.frameCount);
            if (text.Version == _lastVersion) return;
            if (text.Length != _lastLength)
            {
                _time.fontSize = Mathf.Min(11f, 76f / (0.65f * text.Length));
                _lastLength = text.Length;
            }
            _time.SetCharArray(text.Buffer, 0, text.RichLength);
            _lastVersion = text.Version;
        }
    }
}
