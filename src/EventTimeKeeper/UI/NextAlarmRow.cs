using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EventTimeKeeper
{
    internal sealed class NextAlarmRow
    {
        private const float Separation = 4f;
        private const float Padding = 1f;
        private readonly RectTransform _row;
        private readonly RectTransform _viewport;
        private readonly TMP_Text _time;
        private readonly TMP_Text _file;
        private readonly TMP_Text _repeat;
        private AlarmEntry _alarm;
        private bool _hours;
        private AlarmScroll _scroll;
        private double _start;

        internal NextAlarmRow(TMP_Text time, TMP_Text file)
        {
            _time = time;
            _file = file;
            _row = (RectTransform)time.transform.parent;
            _viewport = (RectTransform)file.transform.parent;
            _viewport.gameObject.AddComponent<RectMask2D>();
            foreach (var label in new[] { time, file })
            {
                label.enableAutoSizing = false;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Overflow;
                label.richText = false;
                label.raycastTarget = false;
            }
            // Create before camera filtering collects the panel's children.
            _repeat = Object.Instantiate(file, _viewport, false);
            _repeat.gameObject.SetActive(false);
            _row.gameObject.SetActive(false);
        }

        internal void Restart() => _start = Time.unscaledTimeAsDouble;

        internal void Render(AlarmEntry alarm, bool hours, RectTransform panel)
        {
            if (alarm != _alarm || (alarm != null && hours != _hours))
            {
                if ((alarm == null) != (_alarm == null))
                {
                    // Grow upward without moving the lock, timer, grab handle or buttons.
                    float height = alarm == null ? 34f : 47f;
                    panel.pivot = new Vector2(0.5f, 17f / height);
                    panel.sizeDelta = new Vector2(118f, height);
                    _row.gameObject.SetActive(alarm != null);
                }
                _alarm = alarm;
                _hours = hours;
                if (alarm != null) Layout(alarm.PanelTime(hours), alarm.PanelFile);
            }

            if (alarm == null || !_scroll.Active) return;
            float offset = _scroll.Offset(Time.unscaledTimeAsDouble - _start);
            if (_file.rectTransform.anchoredPosition.x == -offset) return;
            _file.rectTransform.anchoredPosition = new Vector2(-offset, 0f);
            _repeat.rectTransform.anchoredPosition = new Vector2(_scroll.RepeatAt - offset, 0f);
        }

        private void Layout(string time, string file)
        {
            _time.text = time;
            _file.text = file;
            float timeWidth = _time.preferredWidth + Padding;
            float fileWidth = _file.preferredWidth + Padding;
            float available = _row.sizeDelta.x - timeWidth - Separation;
            float visible = Mathf.Min(fileWidth, available);
            float left = (available - visible) * 0.5f;
            _time.rectTransform.sizeDelta = new Vector2(timeWidth, 0);
            _time.rectTransform.anchoredPosition = new Vector2(left, 0);
            _viewport.sizeDelta = new Vector2(visible, 0);
            _viewport.anchoredPosition = new Vector2(left + timeWidth + Separation, 0);
            _file.rectTransform.sizeDelta = new Vector2(fileWidth, 0);
            _file.rectTransform.anchoredPosition = Vector2.zero;
            _scroll = new AlarmScroll(fileWidth, visible);
            _repeat.gameObject.SetActive(_scroll.Active);
            if (!_scroll.Active) return;
            _repeat.text = file;
            _repeat.rectTransform.sizeDelta = _file.rectTransform.sizeDelta;
            _repeat.rectTransform.anchoredPosition = new Vector2(_scroll.RepeatAt, 0);
            Restart();
        }
    }
}
