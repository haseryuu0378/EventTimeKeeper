using UnityEngine;
using UnityEngine.UI;

namespace EventTimeKeeper
{
    // Draw the two states without relying on an emoji font in the headset.
    internal sealed class PadlockIcon : MaskableGraphic
    {
        private bool _locked;

        internal static PadlockIcon Create(Button button)
        {
            var go = new GameObject("Position lock", typeof(RectTransform), typeof(LayoutElement));
            go.layer = button.gameObject.layer;
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            go.transform.SetParent(button.transform, false);
            var icon = go.AddComponent<PadlockIcon>();
            icon.raycastTarget = false;
            icon.rectTransform.sizeDelta = new Vector2(10, 9);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            return icon;
        }

        internal void SetLocked(bool locked)
        {
            _locked = locked;
            color = locked ? Color.white : (Color)new Color32(255, 214, 97, 255);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float x = _locked ? 0 : -0.8f;
            float center = _locked ? x : x + 3.2f;
            float y = _locked ? 1.3f : 1.9f;
            var ink = (Color32)color;
            Bar(mesh, x - 2.7f, -3.5f, x + 2.7f, 0.45f, ink);
            Bar(mesh, x - 0.5f, -1.65f, x + 0.5f, -0.7f, new Color32(23, 36, 53, 255));
            Bar(mesh, x - 0.25f, -2.65f, x + 0.25f, -1.6f, new Color32(23, 36, 53, 255));
            Bar(mesh, center - 2.1f, 0.4f, center - 1.1f, y, ink);
            Bar(mesh, center + 1.1f, _locked ? 0.4f : 1.1f, center + 2.1f, y, ink);
            for (int i = 0; i <= 16; ++i)
            {
                float angle = i * Mathf.PI / 16;
                var axis = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                var origin = new Vector3(center, y);
                mesh.AddVert(origin + axis * 1.1f, ink, Vector2.zero);
                mesh.AddVert(origin + axis * 2.1f, ink, Vector2.zero);
                if (i == 0) continue;
                int n = mesh.currentVertCount - 4;
                mesh.AddTriangle(n, n + 2, n + 3);
                mesh.AddTriangle(n, n + 3, n + 1);
            }
        }

        private static void Bar(VertexHelper mesh, float left, float bottom, float right, float top, Color32 color)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
            mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
            mesh.AddVert(new Vector3(right, top), color, Vector2.zero);
            mesh.AddVert(new Vector3(right, bottom), color, Vector2.zero);
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
