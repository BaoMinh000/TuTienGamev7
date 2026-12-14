using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    [Serializable]
    public struct StatBonus
    {
        public StatType stat;
        public float value;
        public ModifierType mod;
        public StatBonus(StatType s, float v, ModifierType m = ModifierType.Flat) { stat = s; value = v; mod = m; }
    }

    [CreateAssetMenu(menuName = "TuTien/Item", fileName = "Item")]
    public class ItemData : ScriptableObject
    {
        public string id;
        public string tenItem;
        public ItemType type;
        public DoHiem doHiem;
        [TextArea] public string moTa;
        public int maxStack = 99;
        public EquipSlot slot;
        public List<StatBonus> bonuses = new List<StatBonus>();
        [Header("Hiệu ứng khi dùng")]
        public float hoiHP;
        public float expThuong;
        public float bonusDotPha;
        public float danDoc;                 // độc tích lũy khi dùng đan
        public float giaiDoc;                // giảm đan độc
        public string congPhapId;            // bí tịch: học công pháp
        public long giaBan = 10;
        public Color mau = Color.white;

        public bool IsEquipment { get { return slot != EquipSlot.None; } }
        public bool IsConsumable { get { return type == ItemType.Pill; } }
        public bool IsSocketGem { get { return type == ItemType.Gem && slot == EquipSlot.None; } }
        public bool IsBook { get { return !string.IsNullOrEmpty(congPhapId); } }
    }
}
