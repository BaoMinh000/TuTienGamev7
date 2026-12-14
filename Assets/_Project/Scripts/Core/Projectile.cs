using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>Đạn pháp thuật đơn giản bay tới mục tiêu rồi gọi callback.</summary>
    public class Projectile : MonoBehaviour
    {
        Transform target; Vector3 lastPos; Action onHit; float speed = 22f;

        public static void Launch(Vector3 from, Transform target, Color color, Action onHit, float speed = 22f, float size = 0.35f)
        {
            var go = Fx.Prim(PrimitiveType.Sphere, color, from + Vector3.up * 1.2f, Vector3.one * size);
            var p = go.AddComponent<Projectile>();
            p.target = target; p.onHit = onHit; p.speed = speed;
            p.lastPos = target != null ? target.position + Vector3.up * 0.9f : from;
        }

        void Update()
        {
            if (target != null) lastPos = target.position + Vector3.up * 0.9f;
            Vector3 dest = lastPos;
            transform.position = Vector3.MoveTowards(transform.position, dest, speed * Time.deltaTime);
            if ((transform.position - dest).sqrMagnitude < 0.4f)
            {
                if (onHit != null) onHit();
                Destroy(gameObject);
            }
        }

        /// <summary>Hiệu ứng vòng tròn mở rộng cho kỹ năng AoE.</summary>
        public static void Ring(Vector3 center, float radius, Color color)
        {
            var go = Fx.Prim(PrimitiveType.Cylinder, color, new Vector3(center.x, 0.05f, center.z), new Vector3(0.2f, 0.02f, 0.2f));
            var r = go.AddComponent<RingFx>();
            r.maxRadius = radius;
        }
    }

    public class RingFx : MonoBehaviour
    {
        public float maxRadius = 4f; float t;
        void Update()
        {
            t += Time.deltaTime / 0.35f;
            float d = Mathf.Lerp(0.2f, maxRadius * 2f, t);
            transform.localScale = new Vector3(d, 0.02f, d);
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
