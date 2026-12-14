using UnityEngine;

namespace TuTien
{
    public class FloatingText : MonoBehaviour
    {
        float life = 1.1f;
        TextMesh tm;

        public static void Spawn(Vector3 pos, string text, Color color, float size = 0.14f)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = pos + Vector3.up * 2.2f;
            var ft = go.AddComponent<FloatingText>();
            ft.tm = go.AddComponent<TextMesh>();
            ft.tm.font = Fx.DefaultFont;
            go.GetComponent<MeshRenderer>().sharedMaterial = Fx.DefaultFont.material;
            ft.tm.text = text; ft.tm.color = color; ft.tm.characterSize = size; ft.tm.fontSize = 48;
            ft.tm.anchor = TextAnchor.MiddleCenter;
        }

        void Update()
        {
            life -= Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 1.4f;
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
            if (tm != null) { var c = tm.color; c.a = Mathf.Clamp01(life / 0.5f); tm.color = c; }
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
