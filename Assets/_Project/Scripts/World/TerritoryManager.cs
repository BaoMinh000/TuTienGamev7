using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Địa bàn: mỗi vùng thuộc một môn phái. Phái thắng 3 trận liên tiếp sẽ chiếm địa bàn của phái thua.
    /// Người chơi có môn phái có thể công thành: hạ đủ số đệ tử phòng thủ trong thời hạn để chiếm vùng, nhận thu nhập mỗi ngày.
    /// </summary>
    public class TerritoryManager : Singleton<TerritoryManager>
    {
        public const long SiegeCost = 1000;
        public const float SiegeTime = 300f;
        public readonly Dictionary<string, string> owner = new Dictionary<string, string>();
        readonly Dictionary<string, int> warScore = new Dictionary<string, int>();

        public bool SiegeActive { get; private set; }
        public string SiegeRegionId { get; private set; }
        public float SiegeTimeLeft { get; private set; }
        public int SiegeKills { get; private set; }
        public int SiegeNeeded { get; private set; }
        string siegeFaction;

        void OnEnable() { EventBus.OnKilled += OnKilled; EventBus.OnNewDay += Daily; }
        void OnDisable() { EventBus.OnKilled -= OnKilled; EventBus.OnNewDay -= Daily; }

        public void Init()
        {
            owner.Clear(); warScore.Clear();
            foreach (var r in GameDatabase.Instance.regions) owner[r.id] = "";
            foreach (var f in GameDatabase.Instance.factions) if (!string.IsNullOrEmpty(f.homeRegionId)) owner[f.homeRegionId] = f.id;
            foreach (var kv in owner) UpdateVisual(kv.Key);
        }

        public string OwnerOf(string regionId) { string o; return owner.TryGetValue(regionId, out o) ? o : ""; }

        public string OwnerName(string regionId)
        {
            var f = FactionManager.Instance.Get(OwnerOf(regionId));
            return f != null ? f.Name : "Vô chủ";
        }

        public List<string> RegionsOwnedBy(string factionId)
        {
            var l = new List<string>();
            foreach (var kv in owner) if (kv.Value == factionId) l.Add(kv.Key);
            return l;
        }

        public void SetOwner(string regionId, string factionId)
        {
            owner[regionId] = factionId;
            UpdateVisual(regionId);
        }

        public void RefreshVisuals() { foreach (var kv in owner) UpdateVisual(kv.Key); }

        void UpdateVisual(string regionId)
        {
            var go = GameObject.Find("Region_" + regionId);
            var r = GameDatabase.Instance.GetRegion(regionId);
            if (go == null || r == null) return;
            var f = FactionManager.Instance.Get(OwnerOf(regionId));
            Color c = f != null ? Color.Lerp(r.mau, f.data.mau, 0.5f) : r.mau;
            go.GetComponent<Renderer>().sharedMaterial = Fx.MakeMaterial(c);
        }

        /// <summary>Gọi khi phái w thắng phái l trong một trận giao tranh.</summary>
        public void RecordWin(Faction w, Faction l)
        {
            string key = w.Id + ">" + l.Id;
            int s; warScore.TryGetValue(key, out s); s++;
            warScore[l.Id + ">" + w.Id] = 0;
            if (s < 3) { warScore[key] = s; return; }
            warScore[key] = 0;
            var lost = RegionsOwnedBy(l.Id);
            if (lost.Count == 0) return;
            string rid = lost[Random.Range(0, lost.Count)];
            SetOwner(rid, w.Id);
            var r = GameDatabase.Instance.GetRegion(rid);
            string msg = string.Format("{0} chiếm được địa bàn {1} của {2}", w.Name, r != null ? r.tenVung : rid, l.Name);
            FactionManager.Instance.newsFeed.Add("Ngày " + TimeManager.Instance.Day + ": " + msg);
            EventBus.Log("<color=#c0c0ff>Tin tức: " + msg + "</color>");
        }

        public bool CanSiege(string regionId, out string reason)
        {
            reason = "";
            var sm = SectManager.Instance; var pl = PlayerController.Instance;
            string o = OwnerOf(regionId);
            if (!sm.hasSect) { reason = "Cần có môn phái."; return false; }
            sm.members.RemoveAll(m => m == null);
            if (sm.members.Count < 3) { reason = "Cần ít nhất 3 đệ tử."; return false; }
            if (SiegeActive) { reason = "Đang có một cuộc công thành."; return false; }
            if (o == "player_sect") { reason = "Đã là địa bàn của ngươi."; return false; }
            var rg = RegionManager.Instance.RegionAt(pl.transform.position);
            if (rg == null || rg.id != regionId) { reason = "Phải đang đứng trong vùng đó."; return false; }
            if (pl.Inventory.linhThach < SiegeCost) { reason = "Cần " + SiegeCost + " linh thạch."; return false; }
            return true;
        }

        public bool StartSiege(string regionId)
        {
            string reason;
            if (!CanSiege(regionId, out reason)) { EventBus.Log(reason); return false; }
            var pl = PlayerController.Instance;
            pl.Inventory.SpendLinhThach(SiegeCost);
            string o = OwnerOf(regionId);
            siegeFaction = o;
            SiegeRegionId = regionId; SiegeActive = true; SiegeKills = 0; SiegeTimeLeft = SiegeTime;
            var f = FactionManager.Instance.Get(o);
            int alive = 0;
            if (f != null)
                foreach (var m in f.members) if (m != null && m.Combat != null && m.Combat.IsAlive) { m.hostileToPlayer = true; m.target = pl.Combat; alive++; }
            SiegeNeeded = Mathf.Clamp(alive, 3, 6);
            // Bổ sung quân phòng thủ nếu thiếu
            if (f != null)
                for (int i = alive; i < SiegeNeeded; i++)
                {
                    var go = WorldBootstrap.SpawnFactionNpc(f.data, Mathf.Clamp(pl.Progression.tierIndex + 1, 0, 14));
                    go.GetComponent<NPCController>().hostileToPlayer = true;
                }
            if (f != null) FactionManager.Instance.AdjustStanding(o, -30f);
            EventBus.Log(string.Format("<color=#ff9966>Công thành bắt đầu! Hạ {0} đệ tử {1} trong {2} phút.</color>", SiegeNeeded, f != null ? f.Name : "?", Mathf.RoundToInt(SiegeTime / 60f)));
            return true;
        }

        void OnKilled(CharacterCombat victim, CharacterCombat killer)
        {
            if (!SiegeActive || killer == null || killer.team != Team.Player) return;
            var n = victim.GetComponent<NPCController>();
            if (n == null || n.factionId != siegeFaction) return;
            SiegeKills++;
            EventBus.Log("Công thành: " + SiegeKills + "/" + SiegeNeeded);
            if (SiegeKills >= SiegeNeeded)
            {
                SiegeActive = false;
                SetOwner(SiegeRegionId, "player_sect");
                var r = GameDatabase.Instance.GetRegion(SiegeRegionId);
                string msg = "Môn phái " + SectManager.Instance.sectName + " chiếm được địa bàn " + (r != null ? r.tenVung : SiegeRegionId);
                FactionManager.Instance.newsFeed.Add("Ngày " + TimeManager.Instance.Day + ": " + msg);
                EventBus.Log("<color=#ffd24a>" + msg + "! Mỗi ngày địa bàn sẽ đem lại linh thạch.</color>");
            }
        }

        void Update()
        {
            if (!SiegeActive) return;
            SiegeTimeLeft -= Time.deltaTime;
            if (SiegeTimeLeft <= 0f)
            {
                SiegeActive = false;
                EventBus.Log("<color=#ff8866>Công thành thất bại do hết thời gian.</color>");
            }
        }

        void Daily()
        {
            long income = 0;
            foreach (var rid in RegionsOwnedBy("player_sect"))
            {
                var r = GameDatabase.Instance.GetRegion(rid);
                income += (long)(100f * (r != null ? r.linhKhiMultiplier : 1f));
            }
            if (income > 0 && PlayerController.Instance != null)
            {
                PlayerController.Instance.Inventory.AddLinhThach(income);
                EventBus.Log("Thu nhập địa bàn: +" + income + " linh thạch.");
            }
        }
    }
}
