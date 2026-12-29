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
        private PadlockIcon _padlock;
        private string _lastTime;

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
                _screen.transform.localScale = Vector3.one * 0.010f;
                var markup = Utilities.GetResourceContent(
                    typeof(StopwatchController).Assembly, "EventTimeKeeper.Clock.bsml");
                BSMLParser.Instance.Parse(markup, _screen.gameObject, this);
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
                ConfigureHeadsetLayer();
            }
            catch (Exception ex)
            {
                Plugin.Log.Error(ex.ToString());
                gameObject.SetActive(false);
            }
        }

        // NalulunaUtils also configures CameraPlus to exclude this layer.
        // Keep the normal UI layer in desktop-only mode and on unpatched cameras.
        private int _headsetLayer;

        private void ConfigureHeadsetLayer()
        {
            try
            {
                var layers = PluginManager.GetPluginFromId("NalulunaUtils")?.Assembly?.GetType("NalulunaUtils.Layers");
                if (layers?.GetField("hmdOnly")?.GetValue(null) is int layer && layer > 0 && layer < 32)
                {
                    _headsetLayer = layer;
                    Camera.onPreCull += CheckHeadsetCamera;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.Warn("Cannot detect the optional headset layer: " + ex.Message);
            }
        }

        private void CheckHeadsetCamera(Camera camera)
        {
            if (!camera.stereoEnabled || (camera.cullingMask & (1 << _headsetLayer)) == 0) return;
            Camera.onPreCull -= CheckHeadsetCamera;
            foreach (var child in _screen.GetComponentsInChildren<Transform>(true))
                // Keep the invisible collider on the layer used by the VR pointer.
                if (child.gameObject != _screen.Handle) child.gameObject.layer = _headsetLayer;
        }

        private void OnDisable() => Camera.onPreCull -= CheckHeadsetCamera;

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
        }

        [UIAction("toggle-position")]
        private void TogglePosition()
        {
            if (_dragging) return;
            _timer.Config.PositionLocked = !_timer.Config.PositionLocked;
            UpdatePositionLock();
        }

        private void UpdatePositionLock()
        {
            bool locked = _timer.Config.PositionLocked;
            _screen.ShowHandle = !locked;
            _time.color = locked ? new Color32(103, 244, 255, 255) : new Color32(255, 214, 97, 255);
            _padlock.SetLocked(locked);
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
            if (!_timer.Config.AlarmEnabled) _player.Silence();
            UpdateAlarm();
        }

        private void UpdateAlarm()
        {
            int count = _timer.Alarms.Count(alarm => alarm.Enabled);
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
            if (_time != null) RenderTime();
        }

        private void RenderTime()
        {
            string text = _timer.DisplayText(Time.frameCount);
            if (text == _lastTime) return;
            if (text.Length != _lastTime?.Length)
                _time.fontSize = Mathf.Min(11f, 76f / (0.65f * text.Length));
            _lastTime = text;
            _time.text = "<mspace=0.65em>" + text + "</mspace>";
        }
    }
}
