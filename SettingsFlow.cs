using BeatSaberMarkupLanguage;
using HMUI;
using UnityEngine;

namespace EventTimeKeeper
{
    internal sealed class SettingsFlow : FlowCoordinator
    {
        private FlowCoordinator _parent;
        private ViewController _page;
        private ModSettings _regular;
        private ModSettings _shortcut;

        internal void Open(ModSettings settings)
        {
            _parent = BeatSaberUI.MainFlowCoordinator.YoungestChildFlowCoordinatorOrSelf();
            if (_parent == null || _parent == this || _parent.isInTransition) return;
            if (_page == null)
            {
                _regular = settings;
                _shortcut = settings.CreateShortcutView();
                _shortcut.RefreshFiles();
                var page = BeatSaberUI.CreateViewController<ViewController>();
                var rect = page.rectTransform;
                rect.anchorMin = new Vector2(0.5f, 0);
                rect.anchorMax = new Vector2(0.5f, 1);
                rect.sizeDelta = new Vector2(110, 0);
                try
                {
                    var content = Utilities.GetResourceContent(typeof(SettingsFlow).Assembly, "EventTimeKeeper.Settings.bsml");
                    BSMLParser.Instance.Parse(content, page.gameObject, _shortcut);
                    _page = page;
                }
                catch (System.Exception ex)
                {
                    Destroy(page.gameObject);
                    Plugin.Log.Error($"Cannot open {Plugin.DisplayName}: " + ex);
                    return;
                }
            }
            else
            {
                _shortcut.RefreshFiles();
                _shortcut.RefreshView();
            }
            _parent.PresentFlowCoordinator(this);
        }

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (!firstActivation) return;
            SetTitle(Plugin.DisplayName);
            showBackButton = true;
            ProvideInitialViewControllers(_page);
        }

        protected override void BackButtonWasPressed(ViewController topViewController)
        {
            if (isInTransition || _shortcut.TryBack()) return;
            _parent.DismissFlowCoordinator(this, finishedCallback: _regular.RefreshView);
        }
    }
}
