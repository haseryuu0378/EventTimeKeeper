using UnityEngine;

namespace EventTimeKeeper
{
    // IMGUI draws once on the desktop output after the cameras, outside the VR canvas.
    internal sealed class DesktopClock : MonoBehaviour
    {
        internal StopwatchSession Session { get; set; }
        private GUIStyle _style;
        internal static Font WindowFont { get; private set; }

        internal readonly struct Metrics
        {
            internal readonly int FontSize, Digit, Separator, Width, Height;

            internal Metrics(int size, float scale, int length, int separators)
            {
                FontSize = Mathf.Max(12, Mathf.RoundToInt((size == 0 ? 26 : size == 2 ? 48 : 36) * scale));
                Digit = Mathf.CeilToInt(FontSize * 0.64f);
                Separator = Mathf.CeilToInt(FontSize * 0.34f);
                Width = (length - separators) * Digit + separators * Separator + FontSize;
                Height = Mathf.CeilToInt(FontSize * 1.55f);
            }
        }

        internal static float Scale => Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        internal static Color Background(StopwatchConfig config)
        {
            Color color = Unpack(config.DesktopBackgroundRgb);
            color.a = Mathf.Clamp01(config.DesktopOpacity / 100f);
            return color;
        }
        private readonly GUIContent[] _glyphs = new GUIContent[12];

        internal static int Pack(Color32 color) => color.r << 16 | color.g << 8 | color.b;
        internal static Color32 Unpack(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private void Awake()
        {
            useGUILayout = false;
            const string alphabet = "0123456789:.";
            for (int i = 0; i < alphabet.Length; i++)
                _glyphs[i] = new GUIContent(alphabet[i].ToString());
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Session == null) return;
            if (WindowFont == null) WindowFont = GUI.skin.font ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!Session.ShowDesktop) return;
            int width = Screen.width, height = Screen.height;
            if (width <= 0 || height <= 0) return;

            var config = Session.Config;
            var time = Session.DisplayText(Time.frameCount);
            var metrics = new Metrics(config.DesktopSize, Scale, time.Length, time.Separators);
            int font = metrics.FontSize;
            int margin = Mathf.Max(4, Mathf.RoundToInt(24 * Scale));
            if (_style == null)
                _style = new GUIStyle { font = WindowFont, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _style.fontSize = font;
            _style.normal.textColor = Unpack(config.DesktopTextRgb);
            float w = metrics.Width, h = metrics.Height;
            var rect = new Rect(StopwatchSession.DesktopOffset(width, (int)w, margin, config.DesktopX),
                StopwatchSession.DesktopOffset(height, (int)h, margin, config.DesktopY), w, h);

            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;
            int previousDepth = GUI.depth;
            try
            {
                GUI.depth = -1000;
                GUI.matrix = Matrix4x4.identity;
                if (config.DesktopOpacity > 0)
                {
                    GUI.color = Background(config);
                    GUI.DrawTexture(rect, Texture2D.whiteTexture);
                }
                GUI.color = Color.white;
                float x = rect.x + Mathf.Floor(font / 2f);
                foreach (char c in time.Digits)
                {
                    int index = c == ':' ? 10 : c == '.' ? 11 : c - '0';
                    float advance = index < 10 ? metrics.Digit : metrics.Separator;
                    GUI.Label(new Rect(x + (advance - font) / 2f, rect.y, font, h), _glyphs[index], _style);
                    x += advance;
                }
            }
            finally
            {
                GUI.color = previousColor;
                GUI.matrix = previousMatrix;
                GUI.depth = previousDepth;
            }
        }
    }
}
