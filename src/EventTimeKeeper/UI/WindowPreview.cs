using BeatSaberMarkupLanguage;
using UnityEngine;
using UnityEngine.UI;

namespace EventTimeKeeper
{
    // Render with the desktop font and pixel advances, scaled to the settings row.
    internal sealed class WindowPreview
    {
        private const string Sample = "12:34.567";
        private readonly RawImage _background;
        private readonly Text[] _digits = new Text[Sample.Length];

        internal WindowPreview(RectTransform parent)
        {
            _background = Add<RawImage>(parent);
            _background.texture = Texture2D.whiteTexture;
            for (int i = 0; i < Sample.Length; ++i)
            {
                var digit = Add<Text>(_background.rectTransform);
                digit.alignment = TextAnchor.MiddleCenter;
                digit.fontStyle = FontStyle.Bold;
                digit.horizontalOverflow = HorizontalWrapMode.Overflow;
                digit.verticalOverflow = VerticalWrapMode.Overflow;
                digit.text = Sample[i].ToString();
                _digits[i] = digit;
            }
        }

        private static T Add<T>(RectTransform parent) where T : Graphic
        {
            var go = new GameObject("Window preview", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var graphic = go.AddComponent<T>();
            graphic.material = Utilities.ImageResources.NoGlowMat;
            graphic.raycastTarget = false;
            return graphic;
        }

        internal void Show(StopwatchConfig config)
        {
            int count = config.DesktopMilliseconds ? Sample.Length : 5;
            var metrics = new DesktopClock.Metrics(config.DesktopSize, DesktopClock.Scale, count, count == 5 ? 1 : 2);
            var area = _background.rectTransform;
            area.sizeDelta = new Vector2(metrics.Width, metrics.Height);
            area.localScale = Vector3.one * (10f / Mathf.Ceil(48f * DesktopClock.Scale * 1.55f));
            _background.color = DesktopClock.Background(config);
            float x = metrics.FontSize / 2 - metrics.Width * 0.5f;
            for (int i = 0; i < _digits.Length; ++i)
            {
                var digit = _digits[i];
                digit.gameObject.SetActive(i < count);
                if (i >= count) continue;
                digit.font = DesktopClock.WindowFont;
                digit.fontSize = metrics.FontSize;
                digit.color = DesktopClock.Unpack(config.DesktopTextRgb);
                int width = char.IsDigit(Sample[i]) ? metrics.Digit : metrics.Separator;
                digit.rectTransform.sizeDelta = new Vector2(width, metrics.Height);
                digit.rectTransform.anchoredPosition = new Vector2(x + width * 0.5f, 0);
                x += width;
            }
        }
    }
}
