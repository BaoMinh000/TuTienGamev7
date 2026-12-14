using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Quản lý môn phái của người chơi: lập phái, thu nhận đệ tử, xây công trình, Karma ảnh hưởng đệ tử.</summary>
    public class SectManager : Singleton<SectManager>
    {
        public const int FoundTierRequired = 3;
        public const long FoundCost = 500;
        public bool hasSect;
        public string sectName = "";
        public Vector3 sectPos;
        public readonly List<NPCController> members = new List<NPCController>();
        public readonly Dictionary<BuildingType, int> buildings = new Dictionary<BuildingType, int>();

        void OnEnable() { EventBus.OnNewDay += DailyUpdate; }
        void OnDisable() { EventBus.OnNewDay -= DailyUpdate; }

        public static string BuildingName(BuildingType t)
        {
            switch (t)
            {
                case BuildingType.LinhTuyen: return "Linh Tuyền (+10% tu vi/cấp)";
                case BuildingType.DanPhong: return "Đan Phòng (đan dược mỗi ngày)";
                case BuildingType.KhoLuong: return "Kho Lương (linh thạch mỗi ngày)";
                default: return "Võ Đường (+5% tu vi/cấp)";
            }
        }

        public int LevelOf(BuildingType t) { int v; return buildings.TryGetValue(t, out v) ? v : 0; }
        public long BuildCost(BuildingType t) { return 300L * (LevelOf(t) + 1) * (LevelOf(t) + 1); }

        public bool CanFound(out string reason)
        {
            var p = PlayerController.Instance;
            reason = "";
            if (hasSect) { reason = "Đã có môn phái."; return false; }
            if (p.Progression.tierIndex < FoundTierRequired) { reason = "Cần đạt Luyện Khí tầng " + (FoundTierRequired + 1) + "."; return false; }
            if (p.Inventory.linhThach < FoundCost) { reason = "Cần " + FoundCost + " linh thạch."; return false; }
            return true;
        }

        public bool Found(string name)
        {
            string r;
            if (!CanFound(out r)) { EventBus.Log(r); return false; }
            var p = PlayerController.Instance;
            p.Inventory.SpendLinhThach(FoundCost);
            hasSect = true; sectName = name; sectPos = p.transform.position;
            var d = ScriptableObject.CreateInstance<FactionData>();
            d.id = "player_sect"; d.tenPhai = name; d.alignment = FactionAlignment.TrungLap; d.mau = new Color(1f, 0.85f, 0.2f);
            d.congPhapTranPhai = "Vô Danh Quyết";
            FactionManager.Instance.AddFaction(d);
            GameManager.Instance.state.congDuc += 0f;
            // Sức hút môn phái: mở màn đồng minh/thù theo Karma sẽ do CausalityManager xử lý
            Vector3 mark = sectPos; mark.y = 0.5f;
            var banner = Fx.Prim(PrimitiveType.Cylinder, d.mau, mark, new Vector3(1f, 0.5f, 1f));
            banner.name = "SectBanner";
            Fx.MakeLabel(name, null, new Vector3(banner.transform.position.x, 4f, banner.transform.position.z), d.mau, 0.2f);
            EventBus.Log("<color=#ffd24a>Đã lập môn phái " + name + "!</color>");
            return true;
        }

        public void Restore(string name, Vector3 pos)
        {
            if (hasSect) return;
            hasSect = true; sectName = name; sectPos = pos;
            var d = ScriptableObject.CreateInstance<FactionData>();
            d.id = "player_sect"; d.tenPhai = name; d.alignment = FactionAlignment.TrungLap; d.mau = new Color(1f, 0.85f, 0.2f);
            FactionManager.Instance.AddFaction(d);
            var banner = Fx.Prim(PrimitiveType.Cylinder, d.mau, new Vector3(pos.x, 0.5f, pos.z), new Vector3(1f, 0.5f, 1f));
            banner.name = "SectBanner";
            Fx.MakeLabel(name, null, new Vector3(banner.transform.position.x, 4f, banner.transform.position.z), d.mau, 0.2f);
        }

        public bool Recruit(NPCController npc, out string reason)
        {
            reason = "";
            if (!hasSect) { reason = "Chưa có môn phái."; return false; }
            if (npc.isSectMember) { reason = "Đã là đệ tử."; return false; }
            if (npc.AffinityToPlayer < 30f) { reason = "Thiện cảm chưa đủ (cần 30)."; return false; }
            if (!string.IsNullOrEmpty(npc.factionId) && npc.factionId != "player_sect" && npc.disciple.Has("Trung thành")) { reason = "Người này trung thành với môn phái cũ."; return false; }
            FactionManager.Instance.Unregister(npc);
            npc.factionId = "player_sect"; npc.isSectMember = true; npc.home = sectPos;
            npc.GetComponent<CharacterCombat>().factionId = "player_sect";
            members.Add(npc);
            FactionManager.Instance.Register(npc);
            npc.disciple.loyalty = 60;
            EventBus.Log(npc.npcName + " gia nhập " + sectName + ".");
            return true;
        }

        public bool Build(BuildingType t)
        {
            if (!hasSect) return false;
            long cost = BuildCost(t);
            if (!PlayerController.Instance.Inventory.SpendLinhThach(cost)) { EventBus.Log("Không đủ linh thạch (" + cost + ")."); return false; }
            buildings[t] = LevelOf(t) + 1;
            EventBus.Log("Đã xây " + BuildingName(t) + " cấp " + buildings[t]);
            ApplyBuildingBonuses();
            return true;
        }

        public float MemberExpBonus { get { return 0.1f * LevelOf(BuildingType.LinhTuyen) + 0.05f * LevelOf(BuildingType.VoDuong); } }

        public void ApplyBuildingBonuses()
        {
            foreach (var m in members) if (m != null) m.Progression.expBonusPercent = MemberExpBonus + m.disciple.TalentExpBonus;
        }

        public void OnMemberDied(NPCController n) { members.Remove(n); }

        void DailyUpdate()
        {
            if (!hasSect) return;
            var inv = PlayerController.Instance.Inventory;
            members.RemoveAll(m => m == null);
            long income = 0;
            var gm = GameManager.Instance.state;
            float karmaDiff = gm.congDuc - gm.nghiepLuc;
            foreach (var m in members)
            {
                income += m.disciple.talent / 10;
                // Karma cá nhân ảnh hưởng lòng trung thành
                m.disciple.loyalty = Mathf.Clamp(m.disciple.loyalty + (karmaDiff > 20f ? 1 : karmaDiff < -20f ? -2 : 0), 0, 100);
                if (m.disciple.loyalty <= 5 && !m.disciple.Has("Trung thành"))
                {
                    EventBus.Log(m.npcName + " thất vọng và rời khỏi môn phái.");
                    m.isSectMember = false; m.factionId = ""; m.GetComponent<CharacterCombat>().factionId = "";
                    m.memory.Remember(NPCController.PlayerId, MemoryType.Betrayal, -30f);
                }
            }
            members.RemoveAll(m => !m.isSectMember);
            inv.AddLinhThach(income + 100L * LevelOf(BuildingType.KhoLuong));
            int dan = 2 * LevelOf(BuildingType.DanPhong);
            if (dan > 0) inv.Add(GameDatabase.Instance.GetItem("tu_khi_dan"), dan);
            ApplyBuildingBonuses();
        }
    }
}
