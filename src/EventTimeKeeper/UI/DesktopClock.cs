using UnityEngine;

namespace EventTimeKeeper
{
    // IMGUI draws once on the desktop output after the cameras, outside the VR canvas.
    internal sealed class DesktopClock : MonoBehaviour
    {
        internal StopwatchSession Session { get; set; }
        private GUIStyle _style;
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
            if (Event.current.type != EventType.Repaint || Session == null || !Session.ShowDesktop) return;
            int width = Screen.width, height = Screen.height;
            if (width <= 0 || height <= 0) return;

            var config = Session.Config;
            int size = config.DesktopSize == 0 ? 26 : config.DesktopSize == 2 ? 48 : 36;
            float scale = Mathf.Min(width / 1920f, height / 1080f);
            int font = Mathf.Max(12, Mathf.RoundToInt(size * scale));
            int margin = Mathf.Max(4, Mathf.RoundToInt(24 * scale));
            if (_style == null)
                _style = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _style.fontSize = font;
            _style.normal.textColor = Unpack(config.DesktopTextRgb);
            var time = Session.DisplayText(Time.frameCount);
            float digit = Mathf.Ceil(font * 0.64f);
            float separator = Mathf.Ceil(font * 0.34f);
            int separators = time.Separators;
            float w = (time.Length - separators) * digit + separators * separator + font;
            float h = Mathf.Ceil(font * 1.55f);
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
                    Color background = Unpack(config.DesktopBackgroundRgb);
                    background.a = Mathf.Clamp01(config.DesktopOpacity / 100f);
                    GUI.color = background;
                    GUI.DrawTexture(rect, Texture2D.whiteTexture);
                }
                GUI.color = Color.white;
                float x = rect.x + Mathf.Floor(font / 2f);
                foreach (char c in time.Digits)
                {
                    int index = c == ':' ? 10 : c == '.' ? 11 : c - '0';
                    float advance = index < 10 ? digit : separator;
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
