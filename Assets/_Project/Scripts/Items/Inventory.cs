using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Một ô túi đồ / một món trang bị cụ thể (có thuộc tính phụ và ổ khảm riêng).</summary>
    [Serializable]
    public class InventorySlot
    {
        public string itemId;
        public int count;
        public List<StatBonus> affixes = new List<StatBonus>();
        public int socketCap;
        public List<string> sockets = new List<string>();

        public bool IsEmpty { get { return string.IsNullOrEmpty(itemId) || count <= 0; } }
        public ItemData Item { get { return IsEmpty ? null : GameDatabase.Instance.GetItem(itemId); } }
        public int FreeSockets { get { return socketCap - sockets.Count; } }

        public void Clear() { itemId = null; count = 0; affixes = new List<StatBonus>(); sockets = new List<string>(); socketCap = 0; }

        public void CopyFrom(InventorySlot o)
        {
            itemId = o.itemId; count = o.count; socketCap = o.socketCap;
            affixes = new List<StatBonus>(o.affixes); sockets = new List<string>(o.sockets);
        }
    }

    /// <summary>Túi đồ + 8 ô trang bị (thể hiện riêng) + Linh thạch.</summary>
    public class Inventory : MonoBehaviour
    {
        public const int SlotCount = 40;
        public List<InventorySlot> slots = new List<InventorySlot>();
        public readonly Dictionary<EquipSlot, InventorySlot> equipped = new Dictionary<EquipSlot, InventorySlot>();
        public long linhThach = 100;
        public event Action OnChanged;

        CharacterStats stats;
        CharacterProgression progression;
        HealthSystem health;
        readonly System.Random rng = new System.Random();
        readonly Dictionary<EquipSlot, object> keys = new Dictionary<EquipSlot, object>();

        void Awake()
        {
            stats = GetComponent<CharacterStats>();
            progression = GetComponent<CharacterProgression>();
            health = GetComponent<HealthSystem>();
            while (slots.Count < SlotCount) slots.Add(new InventorySlot());
        }

        public int Add(ItemData item, int amount)
        {
            if (item == null || amount <= 0) return 0;
            int added = 0;
            if (item.IsEquipment)
            {
                int tier = progression != null ? progression.tierIndex : 0;
                for (int i = 0; i < amount; i++) if (AddInstance(ItemRoller.Roll(item, tier, rng), false)) added++;
                if (added > 0) { EventBus.RaiseItemAdded(item, added); Notify(); }
                return added;
            }
            int left = amount;
            foreach (var s in slots)
                if (!s.IsEmpty && s.itemId == item.id && s.count < item.maxStack)
                {
                    int put = Mathf.Min(left, item.maxStack - s.count);
                    s.count += put; left -= put;
                    if (left == 0) break;
                }
            if (left > 0)
                foreach (var s in slots)
                    if (s.IsEmpty)
                    {
                        int put = Mathf.Min(left, item.maxStack);
                        s.Clear(); s.itemId = item.id; s.count = put; left -= put;
                        if (left == 0) break;
                    }
            added = amount - left;
            if (added > 0) { EventBus.RaiseItemAdded(item, added); Notify(); }
            return added;
        }

        /// <summary>Thêm nguyên một thể hiện (giữ thuộc tính phụ, ổ khảm). Dùng khi tải game, mua đồ, tháo trang bị.</summary>
        public bool AddInstance(InventorySlot inst, bool notify = true)
        {
            foreach (var s in slots)
                if (s.IsEmpty)
                {
                    s.CopyFrom(inst);
                    if (notify) Notify();
                    return true;
                }
            return false;
        }

        public int CountOf(string id)
        {
            int n = 0;
            foreach (var s in slots) if (!s.IsEmpty && s.itemId == id) n += s.count;
            return n;
        }

        public bool Remove(string id, int amount)
        {
            if (CountOf(id) < amount) return false;
            foreach (var s in slots)
            {
                if (s.IsEmpty || s.itemId != id) continue;
                int take = Mathf.Min(amount, s.count);
                s.count -= take; amount -= take;
                if (s.count <= 0) s.Clear();
                if (amount == 0) break;
            }
            Notify();
            return true;
        }

        public void RemoveAt(int index, int amount = 1)
        {
            var s = slots[index];
            if (s.IsEmpty) return;
            s.count -= amount;
            if (s.count <= 0) s.Clear();
            Notify();
        }

        public bool Use(int index)
        {
            var s = slots[index];
            var item = s.Item;
            if (item == null) return false;
            if (item.IsEquipment) return Equip(index);
            if (item.IsBook)
            {
                var cp = GetComponent<CongPhapSystem>();
                if (cp != null && cp.Learn(item.congPhapId)) { RemoveAt(index); return true; }
                return false;
            }
            if (!item.IsConsumable) return false;
            if (item.hoiHP > 0 && health != null) health.Heal(item.hoiHP);
            if (item.expThuong > 0 && progression != null) progression.AddExp(item.expThuong);
            if (item.bonusDotPha > 0 && progression != null) progression.danDuocBonus = Mathf.Max(progression.danDuocBonus, item.bonusDotPha);
            if (progression != null)
            {
                if (item.giaiDoc > 0) progression.AddDanDoc(-item.giaiDoc);
                if (item.danDoc > 0) progression.AddDanDoc(item.danDoc);
            }
            EventBus.Log("Đã dùng " + item.tenItem);
            RemoveAt(index);
            return true;
        }

        public bool UseById(string id)
        {
            for (int i = 0; i < slots.Count; i++) if (!slots[i].IsEmpty && slots[i].itemId == id) return Use(i);
            return false;
        }

        public bool Equip(int index)
        {
            var inst = slots[index];
            var item = inst.Item;
            if (item == null || !item.IsEquipment) return false;
            EquipSlot target = item.slot;
            if (target == EquipSlot.Nhan1 && equipped.ContainsKey(EquipSlot.Nhan1) && !equipped.ContainsKey(EquipSlot.Nhan2)) target = EquipSlot.Nhan2;
            var moved = new InventorySlot(); moved.CopyFrom(inst); moved.count = 1;
            inst.Clear();
            InventorySlot old;
            if (equipped.TryGetValue(target, out old)) { RemoveModifiers(target); AddInstance(old, false); }
            equipped[target] = moved;
            ApplyModifiers(target, moved);
            Notify();
            return true;
        }

        public void Unequip(EquipSlot slot)
        {
            InventorySlot inst;
            if (!equipped.TryGetValue(slot, out inst)) return;
            if (!AddInstance(inst, false)) { EventBus.Log("Túi đồ đã đầy."); return; }
            RemoveModifiers(slot);
            equipped.Remove(slot);
            Notify();
        }

        /// <summary>Khảm ngọc từ túi đồ vào trang bị đang mặc.</summary>
        public bool Socket(EquipSlot slot, int gemIndex)
        {
            InventorySlot inst;
            if (!equipped.TryGetValue(slot, out inst) || inst.FreeSockets <= 0) return false;
            var gem = slots[gemIndex].Item;
            if (gem == null || !gem.IsSocketGem) return false;
            inst.sockets.Add(gem.id);
            RemoveAt(gemIndex);
            RemoveModifiers(slot);
            ApplyModifiers(slot, inst);
            EventBus.Log("Đã khảm " + gem.tenItem + " vào " + inst.Item.tenItem);
            Notify();
            return true;
        }

        public bool TryGetSlotOfSource(object source, out EquipSlot slot)
        {
            foreach (var kv in keys) if (kv.Value == source) { slot = kv.Key; return true; }
            slot = EquipSlot.None;
            return false;
        }

        object SourceKey(EquipSlot s)
        {
            object k;
            if (!keys.TryGetValue(s, out k)) { k = new object(); keys[s] = k; }
            return k;
        }

        void ApplyModifiers(EquipSlot slot, InventorySlot inst)
        {
            var item = inst.Item; if (item == null) return;
            object src = SourceKey(slot);
            foreach (var b in item.bonuses) stats.AddModifier(b.stat, new StatModifier(b.value, b.mod, src));
            foreach (var b in inst.affixes) stats.AddModifier(b.stat, new StatModifier(b.value, b.mod, src));
            foreach (var gid in inst.sockets)
            {
                var g = GameDatabase.Instance.GetItem(gid);
                if (g == null) continue;
                foreach (var b in g.bonuses) stats.AddModifier(b.stat, new StatModifier(b.value, b.mod, src));
            }
            health.RefreshMax();
        }

        void RemoveModifiers(EquipSlot slot)
        {
            stats.RemoveAllFromSource(SourceKey(slot));
            health.RefreshMax();
        }

        public void ReapplyAllEquipment()
        {
            foreach (var kv in keys) stats.RemoveAllFromSource(kv.Value);
            foreach (var kv in equipped) ApplyModifiers(kv.Key, kv.Value);
            health.RefreshMax();
        }

        /// <summary>Khi luân hồi: chỉ giữ lại trang bị Hiếm trở lên (vật phẩm truyền thừa).</summary>
        public void KeepOnlyHeirloom()
        {
            foreach (var s in slots)
            {
                var it = s.Item;
                if (it == null || it.doHiem < DoHiem.Rare) s.Clear();
            }
            var list = new List<EquipSlot>(equipped.Keys);
            foreach (var k in list)
            {
                var it = equipped[k].Item;
                if (it == null || it.doHiem < DoHiem.Rare) { RemoveModifiers(k); equipped.Remove(k); }
            }
            linhThach = linhThach / 10;
            Notify();
        }

        public void AddLinhThach(long n) { linhThach += n; Notify(); }
        public bool SpendLinhThach(long n) { if (linhThach < n) return false; linhThach -= n; Notify(); return true; }
        void Notify() { if (OnChanged != null) OnChanged(); }

        public void SortSlots()
        {
            slots.Sort((a, b) =>
            {
                if (a.IsEmpty && b.IsEmpty) return 0;
                if (a.IsEmpty) return 1;
                if (b.IsEmpty) return -1;
                return string.CompareOrdinal(a.itemId, b.itemId);
            });
            Notify();
        }
    }
}
