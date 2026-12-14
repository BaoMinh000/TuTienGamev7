using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Tâm Ma: trước Thiên Kiếp của đại cảnh giới, người chơi có thể phải đánh bại bản sao bóng tối của chính mình.
    /// Xác suất tăng theo Nghiệp lực, giảm theo Công đức.
    /// </summary>
    public class TamMaSystem : Singleton<TamMaSystem>
    {
        public bool Active { get; private set; }
        public float TimeLeft { get; private set; }
        public float fightTime = 90f;

        GameObject clone;
        Action<bool> callback;

        public float ChanceFor()
        {
            var st = GameManager.Instance.state;
            return Mathf.Clamp(0.25f + st.nghiepLuc / 400f - st.congDuc / 800f, 0.1f, 0.75f);
        }

        public void Begin(CharacterProgression p, Action<bool> onFinished)
        {
            var combat = p.GetComponent<CharacterCombat>();
            if (combat == null || combat.team != Team.Player || UnityEngine.Random.value > ChanceFor()) { onFinished(true); return; }

            callback = onFinished; Active = true; TimeLeft = fightTime;
            var region = ScriptableObject.CreateInstance<RegionData>();
            region.monsterName = "Tâm Ma"; region.mau = Color.black;
            Vector3 pos = p.transform.position + p.transform.forward * 7f; pos.y = 0f;
            clone = CharacterFactory.CreateMonster(region, p.tierIndex, pos);

            var cs = clone.GetComponent<CharacterStats>();
            var ps = p.GetComponent<CharacterStats>();
            foreach (var t in new[] { StatType.MaxHP, StatType.Cong, StatType.Thu, StatType.CritRate, StatType.CritDamage, StatType.NeTranh })
                cs.SetBase(t, ps.Value(t) * 0.9f);
            clone.GetComponent<HealthSystem>().FillAll();
            var cc = clone.GetComponent<CharacterCombat>();
            cc.displayName = "Tâm Ma của " + combat.displayName;
            cc.monsterElement = combat.Element;
            cc.OnDied += (self, killer) => Finish(true);
            var ai = clone.GetComponent<EnemyAI>();
            ai.expReward = 0; ai.linhThachReward = 0; ai.aggroRadius = 80f; ai.leashRadius = 200f; ai.moveSpeed = 4.5f;
            CharacterVisual.Tint(clone, new Color(0.08f, 0.03f, 0.15f), 1f);
            EventBus.Log("<color=#b070ff>Tâm Ma xuất hiện! Hãy đánh bại bóng tối trong chính ngươi (" + Mathf.RoundToInt(fightTime) + "s).</color>");
        }

        void Update()
        {
            if (!Active) return;
            TimeLeft -= Time.deltaTime;
            var p = PlayerController.Instance;
            if (p == null || !p.Combat.IsAlive) { Finish(false); return; }
            if (TimeLeft <= 0f) { EventBus.Log("Tâm Ma chưa diệt, đạo tâm lung lay..."); Finish(false); }
        }

        void Finish(bool win)
        {
            if (!Active) return;
            Active = false;
            if (!win && clone != null) Destroy(clone);
            clone = null;
            if (win)
            {
                GameManager.Instance.AddKarma(3f, 0f);
                EventBus.Log("<color=#b070ff>Đã diệt Tâm Ma, đạo tâm kiên định!</color>");
            }
            var cb = callback; callback = null;
            if (cb != null) cb(win);
        }
    }
}
