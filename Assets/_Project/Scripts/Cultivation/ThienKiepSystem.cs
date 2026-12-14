using System;
using System.Collections;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Thiên Kiếp: người chơi phải né các vòng đỏ cảnh báo trước khi sét giáng xuống.
    /// NPC được giải quyết bằng xác suất.
    /// </summary>
    public class ThienKiepSystem : Singleton<ThienKiepSystem>
    {
        public bool Active { get; private set; }
        public int CurrentWave { get; private set; }
        public int TotalWaves { get; private set; }

        public void Begin(CharacterProgression p, Action<bool> onFinished)
        {
            var combat = p.GetComponent<CharacterCombat>();
            bool isPlayer = combat != null && combat.team == Team.Player;
            var health = p.GetComponent<HealthSystem>();
            float damage = p.Current.thienKiepDamage;
            float resist = p.GetComponent<CharacterStats>().Value(StatType.KhangThienKiep);

            if (!isPlayer)
            {
                float chance = Mathf.Clamp01(0.65f + resist + (health.CurrentHP / health.MaxHP) * 0.2f);
                bool ok = UnityEngine.Random.value < chance;
                if (!ok) health.TakeDamage(health.MaxHP * 0.5f);
                onFinished(ok);
                return;
            }
            StartCoroutine(PlayerTribulation(p, health, damage, resist, onFinished));
        }

        IEnumerator PlayerTribulation(CharacterProgression p, HealthSystem health, float damage, float resist, Action<bool> onFinished)
        {
            Active = true;
            TotalWaves = p.Current.thienKiepSoDot;
            float karmaMult = GameManager.HasInstance ? GameManager.Instance.TribulationKarmaMultiplier() : 1f;
            damage = damage * karmaMult * (1f - Mathf.Clamp(resist, 0f, 0.8f));
            EventBus.Log("<color=#ffd24a>Thiên kiếp giáng xuống! Hãy tránh các vòng đỏ!</color>");
            yield return new WaitForSeconds(2f);

            bool survived = true;
            for (int i = 0; i < TotalWaves; i++)
            {
                CurrentWave = i + 1;
                // 1 đến 3 điểm đánh, một điểm nhắm thẳng vào người chơi
                int count = 1 + Mathf.Min(2, i / 3);
                var points = new Vector3[count];
                var marks = new GameObject[count];
                for (int k = 0; k < count; k++)
                {
                    Vector3 pos = p.transform.position;
                    if (k > 0) pos += new Vector3(UnityEngine.Random.Range(-5f, 5f), 0, UnityEngine.Random.Range(-5f, 5f));
                    pos.y = 0.06f;
                    points[k] = pos;
                    marks[k] = Fx.Prim(PrimitiveType.Cylinder, new Color(1f, 0.2f, 0.2f), pos, new Vector3(5f, 0.02f, 5f));
                }
                yield return new WaitForSeconds(Mathf.Max(0.8f, 1.5f - i * 0.05f));

                for (int k = 0; k < count; k++)
                {
                    var bolt = Fx.Prim(PrimitiveType.Cylinder, new Color(1f, 1f, 0.6f), points[k] + Vector3.up * 8f, new Vector3(0.4f, 8f, 0.4f));
                    Destroy(bolt, 0.25f);
                    Destroy(marks[k]);
                    Vector3 a = p.transform.position; a.y = 0;
                    Vector3 b = points[k]; b.y = 0;
                    if (Vector3.Distance(a, b) <= 2.5f)
                    {
                        health.TakeDamage(damage);
                        FloatingText.Spawn(p.transform.position, "Sét! -" + Mathf.RoundToInt(damage), new Color(1f, 0.9f, 0.3f), 0.2f);
                    }
                }
                if (health.IsDead) { survived = false; break; }
                yield return new WaitForSeconds(0.6f);
            }
            Active = false;
            CurrentWave = 0;
            if (survived) EventBus.Log("<color=#ffd24a>Thiên kiếp đã qua!</color>");
            onFinished(survived);
        }
    }
}
