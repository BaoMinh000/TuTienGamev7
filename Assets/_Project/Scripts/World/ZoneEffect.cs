using UnityEngine;

namespace TuTien
{
    /// <summary>Vùng hiệu ứng định kỳ: bẫy gây sát thương hoặc suối hồi phục.</summary>
    public class ZoneEffect : MonoBehaviour
    {
        public bool heal;
        public float radius = 2f;
        public float percent = 0.08f;
        float t;

        void Update()
        {
            t += Time.deltaTime;
            if (t < 1.5f) return;
            t = 0f;
            var p = PlayerController.Instance;
            if (p == null || !p.Combat.IsAlive) return;
            Vector3 a = transform.position; a.y = 0; Vector3 b = p.transform.position; b.y = 0;
            if (Vector3.Distance(a, b) > radius) return;
            float amount = p.Combat.Health.MaxHP * percent;
            if (heal) { p.Combat.Health.Heal(amount); FloatingText.Spawn(p.transform.position, "+" + Mathf.RoundToInt(amount), new Color(0.5f, 1f, 0.6f)); }
            else { p.Combat.Health.TakeDamage(amount); FloatingText.Spawn(p.transform.position, "Bẫy! -" + Mathf.RoundToInt(amount), new Color(1f, 0.5f, 0.2f)); }
        }
    }
}
