using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.MenuButtons;
using BeatSaberMarkupLanguage.Settings;
using IPA;
using Config = IPA.Config.Config;
using IPA.Config.Stores;
using IPA.Utilities;
using UnityEngine;
using UnityEngine.SceneManagement;
using Logger = IPA.Logging.Logger;

namespace EventTimeKeeper
{
    [Plugin(RuntimeOptions.SingleStartInit)]
    public sealed class Plugin
    {
        internal const string DisplayName = "EventTimeKeeper";

        // Build the BSML panel in the menu and retain it for gameplay and pause.
        private readonly StopwatchSession _session;
        private AlarmPlayer _alarm;
        private ModSettings _settings;
        private StopwatchController _display;
        private BSMLSettings _registeredMenu;
        private MenuButtons _buttons;
        private SettingsFlow _flow;

        internal static Logger Log { get; private set; }

        [Init]
        public Plugin(Logger logger, [Config.NameAttribute(DisplayName)] Config config)
        {
            Log = logger;
            _session = new StopwatchSession(config.Generated<StopwatchConfig>());
        }

        [OnStart]
        public void OnApplicationStart()
        {
            var files = new SoundFiles(UnityGame.UserDataPath);
            var host = new GameObject("EventTimeKeeper.Alarm");
            Object.DontDestroyOnLoad(host);
            _alarm = host.AddComponent<AlarmPlayer>();
            _alarm.Initialize(_session, files);
            host.AddComponent<DesktopClock>().Session = _session;
            _settings = new ModSettings(_session, _alarm, files);
            SceneManager.activeSceneChanged += SceneChanged;
            UpdateScene(SceneManager.GetActiveScene());
        }

        [OnExit]
        public void OnApplicationQuit()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            HideDisplay();
            if (_alarm != null) Object.Destroy(_alarm.gameObject);
        }

        private void SceneChanged(Scene previous, Scene next) => UpdateScene(next);

        private void UpdateScene(Scene scene)
        {
            _session.SceneName = scene.name;
            if (_session.InMenu)
            {
                HideDisplay();
                _display = new GameObject("EventTimeKeeper").AddComponent<StopwatchController>();
                Object.DontDestroyOnLoad(_display.gameObject);
                _display.Initialize(_session, _settings, _alarm, RegisterSettings);
            }
            else
            {
                _alarm.StopPreview();
                if (_display != null) _display.SceneChanged();
            }
        }

        private void RegisterSettings()
        {
            try
            {
                var buttons = MenuButtons.Instance;
                if (buttons != null && _buttons != buttons)
                {
                    _flow = null;
                    buttons.RegisterButton(new MenuButton(DisplayName, OpenSettings));
                    _buttons = buttons;
                }
            }
            catch (System.Exception ex)
            {
                Log.Error($"Cannot add {DisplayName} to the MODS list: " + ex);
            }

            var menu = BSMLSettings.Instance;
            if (_registeredMenu != menu)
            {
                _settings.RefreshFiles();
                menu.AddSettingsMenu(DisplayName, "EventTimeKeeper.Settings.bsml", _settings);
                _registeredMenu = menu;
            }
        }

        private void OpenSettings()
        {
            if (!_session.InMenu || (_flow != null && (_flow.isActivated || _flow.isInTransition))) return;
            if (_flow == null) _flow = BeatSaberUI.CreateFlowCoordinator<SettingsFlow>();
            _flow.Open(_settings);
        }

        private void HideDisplay()
        {
            if (_display != null)
            {
                _display.gameObject.SetActive(false);
                Object.Destroy(_display.gameObject);
                _display = null;
            }
        }
    }
}
