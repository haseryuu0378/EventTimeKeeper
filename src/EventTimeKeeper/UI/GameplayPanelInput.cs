using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VRUIControls;

namespace EventTimeKeeper
{
    // During play the sabers are active but the pause menu's UI pointer is normally off.
    // Only test the panel buttons, without enabling a second event system or pausing the song.
    internal sealed class GameplayPanelInput
    {
        private readonly Transform _panel;
        private readonly Button[] _buttons;
        private PlayerVRControllersManager _hands;
        private bool _playing;
        private bool _leftReady, _rightReady;

        internal GameplayPanelInput(Transform panel, params Button[] buttons)
        {
            _panel = panel;
            _buttons = buttons;
        }

        internal void ChangeScene(bool playing)
        {
            _playing = playing;
            _hands = null;
            _leftReady = _rightReady = false;
        }

        internal void Update()
        {
            if (!_playing) return;
            var events = EventSystem.current;
            // In pause the game's own pointer drives the normal BSML buttons.
            if (events != null && events.currentInputModule is VRInputModule module &&
                module.isActiveAndEnabled && module.vrPointer != null && module.vrPointer.isActiveAndEnabled)
            {
                _leftReady = _rightReady = false;
                return;
            }
            if (_hands == null)
            {
                if (Time.frameCount % 30 != 0) return;
                _hands = Object.FindObjectOfType<PlayerVRControllersManager>();
                if (_hands == null) return;
            }
            var left = Press(_hands.leftHandVRController, ref _leftReady);
            var right = Press(_hands.rightHandVRController, ref _rightReady);
            var target = left != null ? left : right;
            if (target != null) target.onClick.Invoke();
        }

        private Button Press(VRController hand, ref bool ready)
        {
            if (hand == null || !hand.isActiveAndEnabled)
            {
                ready = false;
                return null;
            }
            float pressure = hand.triggerValue;
            if (pressure < 0.1f) ready = true;
            if (!ready || pressure < 0.75f) return null;
            ready = false;
            var ray = new Ray(hand.position, hand.forward);
            var plane = new Plane(_panel.forward, _panel.position);
            if (!plane.Raycast(ray, out float distance) || distance > 6f) return null;
            Vector3 hit = ray.GetPoint(distance);
            foreach (var button in _buttons)
            {
                if (button == null || !button.isActiveAndEnabled || !button.IsInteractable()) continue;
                var rect = (RectTransform)button.transform;
                if (rect.rect.Contains(rect.InverseTransformPoint(hit))) return button;
            }
            return null;
        }
    }
}
