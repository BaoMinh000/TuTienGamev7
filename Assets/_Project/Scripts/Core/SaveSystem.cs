using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TuTien
{
    [Serializable]
    public class ItemEntry
    {
        public string id; public int count; public int socketCap;
        public List<StatBonus> affixes = new List<StatBonus>();
        public List<string> sockets = new List<string>();
    }
    [Serializable] public class EquipEntry { public EquipSlot slot; public ItemEntry item; }
    [Serializable] public class OwnerEntry { public string region, faction; }
    [Serializable] public class StandingEntry { public string id; public float v; }
    [Serializable] public class BuildingEntry { public BuildingType type; public int level; }
    [Serializable]
    public class NpcSave
    {
        public string id, name, factionId, linhCanId;
        public int tier; public double exp; public Vector3 pos;
        public bool hostile, hunter, sect; public long linhThach;
        public Disciple disciple; public List<MemoryEntry> memories = new List<MemoryEntry>();
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public long savedAtTicks;
        public GameState state;
        public int tierIndex; public double exp, lifetimeExp; public float pity;
        public string linhCanId; public float hp, ll; public Vector3 pos; public long linhThach;
        public List<ItemEntry> items = new List<ItemEntry>();
        public List<EquipEntry> equipped = new List<EquipEntry>();
        public double gameSeconds; public string petId;
        public List<StandingEntry> standings = new List<StandingEntry>();
        public List<NpcSave> npcs = new List<NpcSave>();
        public bool hasSect; public string sectName; public Vector3 sectPos;
        public List<BuildingEntry> buildings = new List<BuildingEntry>();
        public float danDoc;
        public List<string> learnedCongPhap = new List<string>();
        public string activeCongPhap;
        public List<QuestData> quests = new List<QuestData>();
        public List<string> finishedQuests = new List<string>();
        public List<OwnerEntry> territory = new List<OwnerEntry>();
        public int petStage, petLevel; public float petExp, petHappiness;
    }

    /// <summary>Lưu/tải JSON có version, kèm backup xoay vòng 3 bản.</summary>
    public static class SaveSystem
    {
        public const double OfflineMaxSeconds = 8 * 3600;
        public const double OfflineEfficiency = 0.5;
        static string PathFor(int slot) { return Path.Combine(Application.persistentDataPath, slot == 0 ? "save.json" : "save_bak" + slot + ".json"); }
        static ItemEntry ToEntry(InventorySlot s)
        {
            return new ItemEntry { id = s.itemId, count = s.count, socketCap = s.socketCap, affixes = new List<StatBonus>(s.affixes), sockets = new List<string>(s.sockets) };
        }

        static InventorySlot FromEntry(ItemEntry e)
        {
            var s = new InventorySlot { itemId = e.id, count = e.count, socketCap = e.socketCap };
            if (e.affixes != null) s.affixes = new List<StatBonus>(e.affixes);
            if (e.sockets != null) s.sockets = new List<string>(e.sockets);
            return s;
        }

        public static bool HasSave { get { return File.Exists(PathFor(0)); } }

        public static void Save()
        {
            var p = PlayerController.Instance;
            if (p == null || GameManager.Instance.playerDead) return;
            if (BiCanhSystem.HasInstance && BiCanhSystem.Instance.Active) { EventBus.Log("Không thể lưu khi đang ở trong Bí Cảnh."); return; }
            var d = new SaveData { savedAtTicks = DateTime.UtcNow.Ticks, state = GameManager.Instance.state };
            var prog = p.Progression;
            d.tierIndex = prog.tierIndex; d.exp = prog.exp; d.lifetimeExp = prog.lifetimeExp; d.pity = prog.pity;
            d.linhCanId = p.Combat.LinhCan.data != null ? p.Combat.LinhCan.data.id : "tap";
            d.hp = p.Combat.Health.CurrentHP; d.ll = p.Combat.Health.CurrentLinhLuc; d.pos = p.transform.position;
            d.linhThach = p.Inventory.linhThach;
            foreach (var s in p.Inventory.slots) if (!s.IsEmpty) d.items.Add(ToEntry(s));
            foreach (var kv in p.Inventory.equipped) d.equipped.Add(new EquipEntry { slot = kv.Key, item = ToEntry(kv.Value) });
            d.danDoc = prog.danDoc;
            d.learnedCongPhap = new List<string>(p.CongPhap.learned); d.activeCongPhap = p.CongPhap.activeId;
            d.quests = new List<QuestData>(QuestManager.Instance.active);
            d.finishedQuests = new List<string>(QuestManager.Instance.finished);
            foreach (var kv in TerritoryManager.Instance.owner) d.territory.Add(new OwnerEntry { region = kv.Key, faction = kv.Value });
            if (p.Pet != null) { d.petStage = p.Pet.stage; d.petLevel = p.Pet.level; d.petExp = p.Pet.exp; d.petHappiness = p.Pet.happiness; }
            d.gameSeconds = TimeManager.Instance.totalSeconds;
            d.petId = p.Pet != null ? p.Pet.data.id : "";
            foreach (var f in FactionManager.Instance.factions.Values) d.standings.Add(new StandingEntry { id = f.Id, v = FactionManager.Instance.GetStanding(f.Id) });
            foreach (var n in NPCController.All)
            {
                if (n == null || !n.Combat.IsAlive) continue;
                d.npcs.Add(new NpcSave
                {
                    id = n.npcId, name = n.npcName, factionId = n.factionId, tier = n.Progression.tierIndex, exp = n.Progression.exp,
                    pos = n.transform.position, hostile = n.hostileToPlayer, hunter = n.isHunter, sect = n.isSectMember,
                    linhThach = n.linhThach, disciple = n.disciple, memories = n.memory.entries,
                    linhCanId = n.GetComponent<CharacterLinhCan>().data != null ? n.GetComponent<CharacterLinhCan>().data.id : "tap"
                });
            }
            var sm = SectManager.Instance;
            d.hasSect = sm.hasSect; d.sectName = sm.sectName; d.sectPos = sm.sectPos;
            foreach (var kv in sm.buildings) d.buildings.Add(new BuildingEntry { type = kv.Key, level = kv.Value });

            Directory.CreateDirectory(Application.persistentDataPath);
            // xoay vòng backup
            if (File.Exists(PathFor(2))) File.Copy(PathFor(2), PathFor(3), true);
            if (File.Exists(PathFor(1))) File.Copy(PathFor(1), PathFor(2), true);
            if (File.Exists(PathFor(0))) File.Copy(PathFor(0), PathFor(1), true);
            File.WriteAllText(PathFor(0), JsonUtility.ToJson(d));
            EventBus.Log("Đã lưu game.");
        }

        public static bool Load()
        {
            if (!HasSave) return false;
            SaveData d;
            try { d = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor(0))); }
            catch (Exception e) { Debug.LogError("Save lỗi: " + e.Message); return false; }
            if (d == null) return false;
            var db = GameDatabase.Instance;
            var p = PlayerController.Instance;
            var gm = GameManager.Instance;
            gm.state = d.state ?? new GameState();
            gm.playerDead = false;
            p.ApplySavedAppearance();

            p.Combat.ResetDeathFlag();
            p.Combat.LinhCan.Assign(db.GetLinhCan(d.linhCanId) ?? db.linhCan[0]);
            var prog = p.Progression;
            prog.tierIndex = Mathf.Clamp(d.tierIndex, 0, prog.chain.Length - 1);
            prog.exp = d.exp; prog.lifetimeExp = d.lifetimeExp; prog.pity = d.pity;
            prog.ApplyRealm();
            LuanHoiSystem.ApplyDaoVanBonus(p.gameObject, gm.state.daoVan);

            var inv = p.Inventory;
            foreach (var s in inv.slots) s.Clear();
            inv.equipped.Clear(); inv.ReapplyAllEquipment();
            foreach (var it in d.items) inv.AddInstance(FromEntry(it), false);
            foreach (var e in d.equipped) inv.equipped[e.slot] = FromEntry(e.item);
            inv.ReapplyAllEquipment();
            prog.danDoc = d.danDoc;
            p.CongPhap.learned = d.learnedCongPhap != null && d.learnedCongPhap.Count > 0 ? new List<string>(d.learnedCongPhap) : new List<string> { "tho_nap_quyet" };
            p.CongPhap.activeId = string.IsNullOrEmpty(d.activeCongPhap) ? "tho_nap_quyet" : d.activeCongPhap;
            p.CongPhap.Reapply(); p.InvalidateLoadout();
            var qm = QuestManager.Instance;
            qm.active.Clear(); qm.finished.Clear();
            if (d.quests != null) qm.active.AddRange(d.quests);
            if (d.finishedQuests != null) foreach (var f in d.finishedQuests) qm.finished.Add(f);
            if (d.territory != null) foreach (var o in d.territory) TerritoryManager.Instance.SetOwner(o.region, o.faction);
            inv.linhThach = d.linhThach;

            p.Combat.Health.SetValues(d.hp, d.ll);
            p.transform.position = d.pos;
            TimeManager.Instance.SetTime(d.gameSeconds);

            foreach (var s in d.standings) FactionManager.Instance.SetStanding(s.id, s.v);

            // Dựng lại NPC
            foreach (var n in new List<NPCController>(NPCController.All)) { n.gameObject.SetActive(false); UnityEngine.Object.Destroy(n.gameObject); }
            foreach (var f in FactionManager.Instance.factions.Values) { f.members.Clear(); f.pendingRecruits = 0; }
            var sm = SectManager.Instance;
            sm.members.Clear(); sm.buildings.Clear();
            if (d.hasSect) sm.Restore(d.sectName, d.sectPos);
            foreach (var b in d.buildings) sm.buildings[b.type] = b.level;
            foreach (var ns in d.npcs)
            {
                var fd = db.GetFaction(ns.factionId);
                var go = CharacterFactory.CreateNpc(ns.name, fd, ns.pos, ns.tier, new System.Random(), ns.hunter);
                var npc = go.GetComponent<NPCController>();
                npc.npcId = ns.id; npc.hostileToPlayer = ns.hostile; npc.linhThach = ns.linhThach;
                if (ns.disciple != null) npc.disciple = ns.disciple;
                npc.memory.entries = ns.memories ?? new List<MemoryEntry>();
                npc.Progression.exp = ns.exp;
                go.GetComponent<CharacterLinhCan>().Assign(db.GetLinhCan(ns.linhCanId));
                if (ns.sect && d.hasSect)
                {
                    FactionManager.Instance.Unregister(npc);
                    npc.factionId = "player_sect"; npc.isSectMember = true;
                    go.GetComponent<CharacterCombat>().factionId = "player_sect";
                    sm.members.Add(npc); FactionManager.Instance.Register(npc);
                }
            }
            sm.ApplyBuildingBonuses();

            if (p.Pet != null) { var oldPet = p.Pet.gameObject; p.Pet.Unbind(); UnityEngine.Object.Destroy(oldPet); }
            if (!string.IsNullOrEmpty(d.petId))
            {
                var pd = db.GetLinhThu(d.petId);
                if (pd != null)
                {
                    var pet = CharacterFactory.CreateLinhThu(pd, d.pos + Vector3.right * 2f).GetComponent<LinhThuController>();
                    pet.stage = d.petStage; pet.level = Mathf.Max(1, d.petLevel); pet.exp = d.petExp; pet.happiness = d.petHappiness > 0 ? d.petHappiness : 70f;
                    pet.transform.localScale *= Mathf.Pow(1.15f, pet.stage);
                    p.SetPet(pet);
                }
            }

            // Tu luyện ngoại tuyến
            double away = Math.Min(OfflineMaxSeconds, (DateTime.UtcNow - new DateTime(d.savedAtTicks, DateTimeKind.Utc)).TotalSeconds);
            if (away > 60)
            {
                double gain = away * prog.ExpPerSecond * OfflineEfficiency;
                prog.AddExp(gain);
                EventBus.Log(string.Format("Tu luyện ngoại tuyến {0} phút: +{1} tu vi", (int)(away / 60), (long)gain));
            }
            EventBus.Log("Đã tải game.");
            return true;
        }

        public static void DeleteSave() { if (File.Exists(PathFor(0))) File.Delete(PathFor(0)); }
    }
}
