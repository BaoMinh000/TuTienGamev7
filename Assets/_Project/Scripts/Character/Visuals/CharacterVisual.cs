using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Gắn model thành con của object logic. Object cha luôn có pivot ở CHÂN, nên model nào cũng dùng được
    /// mà không phải chỉnh tay vị trí.
    /// </summary>
    public static class CharacterVisual
    {
        public const string ModelName = "Model";

        public static GameObject Attach(GameObject root, GameObject prefab, float targetHeight = 0f, float yaw = 0f)
        {
            var model = Object.Instantiate(prefab, root.transform, false);
            model.name = ModelName;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // Va chạm do object logic quản lý, model chỉ để nhìn
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var r in model.GetComponentsInChildren<Rigidbody>(true)) Object.Destroy(r);

            Bounds b;
            if (TryBounds(model, out b) && b.size.y > 0.01f)
            {
                if (targetHeight > 0f)
                {
                    model.transform.localScale *= targetHeight * root.transform.lossyScale.y / b.size.y;
                    TryBounds(model, out b);
                }
                model.transform.position += Vector3.up * (root.transform.position.y - b.min.y);
            }
            return model;
        }

        public static bool TryBounds(GameObject go, out Bounds bounds)
        {
            bounds = new Bounds();
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!(r is SkinnedMeshRenderer) && r.GetComponent<MeshFilter>() == null) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return any;
        }

        /// <summary>Nhuộm màu theo môn phái mà không tạo material mới.</summary>
        public static void Tint(GameObject go, Color tint, float strength)
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r.GetComponent<TextMesh>() != null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    Color baseColor = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
                    Color c = baseColor * Color.Lerp(Color.white, tint, strength);
                    c.a = baseColor.a;
                    r.GetPropertyBlock(block, i);
                    block.SetColor("_BaseColor", c);
                    block.SetColor("_Color", c);
                    r.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
