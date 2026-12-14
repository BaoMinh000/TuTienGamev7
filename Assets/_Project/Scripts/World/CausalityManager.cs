using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Nhân quả: Điều kiện → Sự kiện → Hệ quả.
    /// Ví dụ: giết đệ tử phái A → thiện cảm phái A giảm, nhân chứng ghi nhớ, vài ngày sau có đội truy sát.
    /// </summary>
    public class CausalityManager : Singleton<CausalityManager>
    {
        public float witnessRadius = 22f;
        public float huntDelay = 20f;
        readonly HashSet<string> activeHunts = new HashSet<string>();

        void OnEnable() { EventBus.OnKilled += OnKilled; }
        void OnDisable() { EventBus.OnKilled -= OnKilled; }

        void OnKilled(CharacterCombat victim, CharacterCombat killer)
        {
            if (victim == null || killer == null) return;
            bool byPlayer = killer.team == Team.Player;
            var vNpc = victim.GetComponent<NPCController>();
            var gm = GameManager.Instance;

            foreach (var w in NPCController.All)
            {
                if (w == null || w == vNpc || w.Combat == null || !w.Combat.IsAlive) continue;
                float d = Vector3.Distance(w.transform.position, victim.transform.position);
                if (d > witnessRadius) continue;

                if (byPlayer && vNpc != null)
                {
                    w.memory.Remember(NPCController.PlayerId, MemoryType.WitnessedKill, -35f);
                    if (!string.IsNullOrEmpty(vNpc.factionId) && w.factionId == vNpc.factionId)
                        w.memory.Remember(NPCController.PlayerId, MemoryType.KilledFriend, -30f);
                }
                else if (byPlayer && victim.team == Team.Monster)
                {
                    // Cứu người: quái đang tấn công NPC này
                    var ai = victim.GetComponent<EnemyAI>();
                    if (ai != null && ai.Target == w.Combat)
                    {
                        w.memory.Remember(NPCController.PlayerId, MemoryType.Helped, 35f);
                        gm.AddKarma(2f, 0f);
                        EventBus.Log(w.npcName + " ghi nhớ ân cứu mạng của ngươi.");
                    }
                }
            }

            if (byPlayer && vNpc != null)
            {
                bool wasInnocent = !vNpc.IsHostileToPlayer || vNpc.AffinityToPlayer > -60f;
                gm.AddKarma(0f, wasInnocent ? 12f : 2f);
                if (!string.IsNullOrEmpty(vNpc.factionId) && vNpc.factionId != "player_sect")
                {
                    FactionManager.Instance.AdjustStanding(vNpc.factionId, -35f);
                    EventBus.Log(string.Format("<color=#ff9966>{0} sẽ không tha cho ngươi vì cái chết của {1}.</color>",
                        FactionManager.Instance.Get(vNpc.factionId).Name, vNpc.npcName));
                    if (!activeHunts.Contains(vNpc.factionId)) StartCoroutine(HuntRoutine(vNpc.factionId, vNpc.Progression.tierIndex));
                }
            }
            else if (byPlayer && victim.team == Team.Monster)
            {
                gm.AddKarma(0.1f, 0f);
            }
        }

        IEnumerator HuntRoutine(string factionId, int victimTier)
        {
            activeHunts.Add(factionId);
            yield return new WaitForSeconds(huntDelay);
            var f = FactionManager.Instance.Get(factionId);
            var player = PlayerController.Instance;
            if (f != null && player != null && !GameManager.Instance.playerDead)
            {
                int count = 2 + Mathf.Clamp(Mathf.RoundToInt(-FactionManager.Instance.GetStanding(factionId) / 40f), 0, 3);
                for (int i = 0; i < count; i++)
                {
                    Vector3 pos = player.transform.position + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * 25f;
                    pos.y = 1f;
                    var go = CharacterFactory.CreateNpc("Sát thủ " + f.Name, f.data, pos, Mathf.Min(victimTier + 1, 12), new System.Random(), true);
                    go.GetComponent<NPCController>().hostileToPlayer = true;
                }
                EventBus.Log(string.Format("<color=#ff6666>Đội truy sát của {0} đã xuất hiện!</color>", f.Name));
            }
            yield return new WaitForSeconds(60f);
            activeHunts.Remove(factionId);
        }
    }
}
