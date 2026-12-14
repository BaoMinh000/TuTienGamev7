using UnityEngine;

namespace TuTien
{
    /// <summary>Tiện ích dựng hình nguyên thủy (cube/capsule) cho prototype.</summary>
    public static class Fx
    {
        static Material baseMat;
        static Font font;

        public static Font DefaultFont
        {
            get
            {
                if (font == null)
                {
                    try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                    if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);
                }
                return font;
            }
        }

        public static Material MakeMaterial(Color c)
        {
            if (baseMat == null)
            {
                baseMat = Resources.Load<Material>("Materials/TuTien_Base");
                if (baseMat == null)
                {
                    Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                    if (sh == null) sh = Shader.Find("Standard");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    baseMat = new Material(sh);
                }
            }
            var m = new Material(baseMat);
            m.color = c;
            return m;
        }

        public static GameObject Prim(PrimitiveType type, Color color, Vector3 pos, Vector3 scale, Transform parent = null, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!keepCollider) { var col = go.GetComponent<Collider>(); if (col != null) Object.Destroy(col); }
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color);
            if (keepCollider) Physics.SyncTransforms();   // để raycast mặt đất thấy ngay vị trí mới
            return go;
        }

        public static TextMesh MakeLabel(string text, Transform parent, Vector3 localPos, Color color, float size = 0.12f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = DefaultFont;
            go.GetComponent<MeshRenderer>().sharedMaterial = DefaultFont.material;
            tm.text = text; tm.color = color; tm.characterSize = size; tm.fontSize = 48;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            go.AddComponent<Billboard>();
            return tm;
        }
    }

    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
