using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    [Serializable]
    public class QuestData
    {
        public string id, title, desc, giverFactionId, giverName, rewardItemId, rewardCongPhapId;
        public QuestType type;
        public string targetId;            // Collect: id vật phẩm
        public int amount, progress;
        public long rewardLinhThach;
        public float rewardExp, standingReward;
        public bool claimed;
    }

    /// <summary>Nhiệm vụ: NPC phát nhiệm vụ sinh theo ngày, theo dõi tiến độ qua EventBus, nhận thưởng ảnh hưởng thiện cảm môn phái.</summary>
    public class QuestManager : Singleton<QuestManager>
    {
        public const int MaxActive = 5;
        public readonly List<QuestData> active = new List<QuestData>();
        public readonly HashSet<string> finished = new HashSet<string>();

        void OnEnable()
        {
            EventBus.OnKilled += OnKilled;
            EventBus.OnBreakthrough += OnBreakthrough;
            EventBus.OnBiCanhCleared += OnBiCanh;
        }

        void OnDisable()
        {
            EventBus.OnKilled -= OnKilled;
            EventBus.OnBreakthrough -= OnBreakthrough;
            EventBus.OnBiCanhCleared -= OnBiCanh;
        }

        void OnKilled(CharacterCombat victim, CharacterCombat killer)
        {
            if (killer == null || killer.team != Team.Player || victim.team != Team.Monster) return;
            foreach (var q in active)
                if (q.type == QuestType.KillMonsters && !q.claimed) q.progress = Mathf.Min(q.amount, q.progress + 1);
        }

        void OnBreakthrough(CharacterProgression p) { }   // ReachTier được kiểm tra trực tiếp theo cảnh giới hiện tại

        void OnBiCanh()
        {
            foreach (var q in active)
                if (q.type == QuestType.ClearBiCanh && !q.claimed) q.progress = q.amount;
        }

        public int ProgressOf(QuestData q)
        {
            var p = PlayerController.Instance;
            if (p == null) return q.progress;
            if (q.type == QuestType.Collect) return Mathf.Min(q.amount, p.Inventory.CountOf(q.targetId));
            if (q.type == QuestType.ReachTier) return p.Progression.tierIndex >= q.amount ? q.amount : 0;
            return q.progress;
        }

        public bool IsComplete(QuestData q) { return ProgressOf(q) >= q.amount; }

        /// <summary>NPC giao một nhiệm vụ. Cùng NPC trong cùng ngày luôn ra cùng một nhiệm vụ.</summary>
        public bool Offer(NPCController npc, out string message)
        {
            message = "";
            int day = TimeManager.Instance.Day;
            string id = npc.npcId + "_d" + day;
            if (finished.Contains(id) || active.Exists(x => x.id == id)) { message = "Hôm nay ta không còn việc gì nhờ ngươi."; return false; }
            if (active.Count >= MaxActive) { message = "Ngươi đang gánh quá nhiều việc rồi."; return false; }
            if (npc.AffinityToPlayer <= -20f) { message = "Ta không tin ngươi để giao việc."; return false; }

            var pl = PlayerController.Instance;
            int tier = pl.Progression.tierIndex;
            var rng = new System.Random(id.GetHashCode());
            var q = new QuestData { id = id, giverFactionId = npc.factionId, giverName = npc.npcName };
            double req = pl.Progression.Current.expYeuCau;
            int kind = rng.Next(4);
            if (kind == 3 && tier < 2) kind = 0;
            if (kind == 2 && pl.Progression.Next == null) kind = 0;
            switch (kind)
            {
                case 0:
                    q.type = QuestType.KillMonsters; q.amount = 4 + rng.Next(5) + tier / 2;
                    q.title = "Diệt yêu thú"; q.desc = "Tiêu diệt " + q.amount + " yêu thú quanh vùng.";
                    break;
                case 1:
                    q.type = QuestType.Collect; q.targetId = "linh_thao"; q.amount = 3 + rng.Next(4);
                    q.title = "Thu thập linh thảo"; q.desc = "Mang về " + q.amount + " Linh Thảo.";
                    break;
                case 2:
                    q.type = QuestType.ReachTier; q.amount = Mathf.Min(tier + 1, pl.Progression.chain.Length - 1);
                    q.title = "Tinh tiến tu vi"; q.desc = "Đột phá lên " + pl.Progression.chain[q.amount].TenDayDu + ".";
                    break;
                default:
                    q.type = QuestType.ClearBiCanh; q.amount = 1;
                    q.title = "Thám hiểm Bí Cảnh"; q.desc = "Hoàn thành một Bí Cảnh.";
                    break;
            }
            float scale = 1f + tier * 0.5f;
            q.rewardLinhThach = (long)((60 + rng.Next(60)) * scale);
            q.rewardExp = (float)(req * (0.05 + rng.NextDouble() * 0.08));
            q.standingReward = 8f;
            if (rng.NextDouble() < 0.5) q.rewardItemId = "hoi_huyet_dan";
            else if (rng.NextDouble() < 0.5) q.rewardItemId = "giai_doc_dan";
            // Trưởng lão trao công pháp trấn phái cho người có thiện cảm cao
            var f = FactionManager.Instance.Get(npc.factionId);
            if (f != null && FactionManager.Instance.GetStanding(f.Id) >= 40f && kind == 3)
                foreach (var cp in GameDatabase.Instance.congPhap) if (cp.factionId == f.Id) q.rewardCongPhapId = cp.id;
            active.Add(q);
            message = "Nhiệm vụ mới: " + q.title + " — " + q.desc;
            EventBus.Log("<color=#ffd24a>" + message + "</color>");
            return true;
        }

        public bool Claim(QuestData q)
        {
            if (q.claimed || !IsComplete(q)) return false;
            var pl = PlayerController.Instance;
            if (q.type == QuestType.Collect && !pl.Inventory.Remove(q.targetId, q.amount)) return false;
            q.claimed = true;
            pl.Inventory.AddLinhThach(q.rewardLinhThach);
            pl.Progression.AddExp(q.rewardExp);
            if (!string.IsNullOrEmpty(q.rewardItemId)) pl.Inventory.Add(GameDatabase.Instance.GetItem(q.rewardItemId), 1);
            if (!string.IsNullOrEmpty(q.rewardCongPhapId)) pl.CongPhap.Learn(q.rewardCongPhapId);
            if (!string.IsNullOrEmpty(q.giverFactionId)) FactionManager.Instance.AdjustStanding(q.giverFactionId, q.standingReward);
            GameManager.Instance.AddKarma(1f, 0f);
            // NPC giao việc nhớ ơn
            foreach (var n in NPCController.All)
                if (n.npcName == q.giverName) { n.memory.Remember(NPCController.PlayerId, MemoryType.Helped, 15f); break; }
            finished.Add(q.id);
            active.Remove(q);
            EventBus.Log("<color=#8f8>Hoàn thành nhiệm vụ: " + q.title + " (+" + q.rewardLinhThach + " linh thạch)</color>");
            return true;
        }

        public void Abandon(QuestData q) { active.Remove(q); }
    }
}
