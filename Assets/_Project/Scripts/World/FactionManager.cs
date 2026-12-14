using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TuTien
{
    /// <summary>Quản lý môn phái: quan hệ, sức mạnh, bảng xếp hạng, chiến tranh môn phái tự động theo ngày.</summary>
    public class FactionManager : Singleton<FactionManager>
    {
        public readonly Dictionary<string, Faction> factions = new Dictionary<string, Faction>();
        readonly Dictionary<string, float> standing = new Dictionary<string, float>();   // thiện cảm môn phái với Player
        public readonly List<string> newsFeed = new List<string>();

        void OnEnable() { EventBus.OnNewDay += DailyUpdate; }
        void OnDisable() { EventBus.OnNewDay -= DailyUpdate; }

        public void Init()
        {
            factions.Clear();
            foreach (var d in GameDatabase.Instance.factions) AddFaction(d);
            foreach (var f in factions.Values)
                foreach (var r in f.data.quanHeBanDau)
                {
                    f.relations[r.factionId] = r.value;
                    Faction other;
                    if (factions.TryGetValue(r.factionId, out other) && !other.relations.ContainsKey(f.Id)) other.relations[f.Id] = r.value;
                }
        }

        public Faction AddFaction(FactionData d)
        {
            var f = new Faction { data = d };
            factions[d.id] = f;
            if (!standing.ContainsKey(d.id)) standing[d.id] = 0f;
            return f;
        }

        public Faction Get(string id)
        {
            Faction f; return id != null && factions.TryGetValue(id, out f) ? f : null;
        }

        public float GetStanding(string id)
        {
            float v; return id != null && standing.TryGetValue(id, out v) ? v : 0f;
        }

        public void SetStanding(string id, float v) { standing[id] = Mathf.Clamp(v, -100f, 100f); }
        public void AdjustStanding(string id, float delta)
        {
            if (string.IsNullOrEmpty(id)) return;
            SetStanding(id, GetStanding(id) + delta);
        }

        public void Register(NPCController npc)
        {
            var f = Get(npc.factionId);
            if (f != null && !f.members.Contains(npc)) f.members.Add(npc);
        }

        public void Unregister(NPCController npc)
        {
            var f = Get(npc.factionId);
            if (f != null) f.members.Remove(npc);
        }

        public void OnMemberDied(NPCController npc)
        {
            var f = Get(npc.factionId);
            if (f == null) return;
            f.members.Remove(npc);
            if (f.Id != "player_sect") f.pendingRecruits++;
        }

        public List<Faction> Ranking()
        {
            foreach (var f in factions.Values) f.RecomputePower();
            return factions.Values.OrderByDescending(f => f.power).ToList();
        }

        void DailyUpdate()
        {
            foreach (var f in factions.Values)
            {
                f.RecomputePower();
                f.funds += f.members.Count * 10;
                // thiện cảm với Player phai dần về 0
                float s = GetStanding(f.Id);
                SetStanding(f.Id, Mathf.MoveTowards(s, 0f, 0.5f));
            }
            // Chiến tranh môn phái: hai phái thù địch có thể giao tranh
            var list = factions.Values.Where(f => f.Id != "player_sect").ToList();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    var a = list[i]; var b = list[j];
                    if (a.GetRelation(b.Id) < -40 && Random.value < 0.35f) Skirmish(a, b);
                }
            // Tuyển đệ tử bù vào chỗ trống
            foreach (var f in list)
            {
                while (f.pendingRecruits > 0)
                {
                    f.pendingRecruits--;
                    WorldBootstrap.SpawnFactionNpc(f.data, Random.Range(0, 6));
                }
            }
            if (newsFeed.Count > 30) newsFeed.RemoveRange(0, newsFeed.Count - 30);
        }

        void Skirmish(Faction a, Faction b)
        {
            a.RecomputePower(); b.RecomputePower();
            float ra = a.power * Random.Range(0.6f, 1.4f);
            float rb = b.power * Random.Range(0.6f, 1.4f);
            var win = ra >= rb ? a : b;
            var lose = win == a ? b : a;
            TerritoryManager.Instance.RecordWin(win, lose);
            long loot = lose.funds / 10;
            lose.funds -= loot; win.funds += loot;
            var victim = lose.members.Where(m => m != null && m.Combat != null && m.Combat.IsAlive).OrderBy(m => Random.value).FirstOrDefault();
            string msg = string.Format("{0} đánh bại {1} trong một trận giao tranh", win.Name, lose.Name);
            if (victim != null && Random.value < 0.6f)
            {
                msg += string.Format(", {0} tử trận", victim.npcName);
                victim.Health.TakeDamage(float.MaxValue / 4f);
            }
            newsFeed.Add("Ngày " + TimeManager.Instance.Day + ": " + msg);
            EventBus.Log("<color=#c0c0ff>Tin tức: " + msg + "</color>");
            // quan hệ càng xấu đi
            lose.relations[win.Id] = Mathf.Max(-100, lose.GetRelation(win.Id) - 5);
            win.relations[lose.Id] = Mathf.Max(-100, win.GetRelation(lose.Id) - 5);
        }
    }
}
