using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Hub chỉ số của nhân vật: giữ các CharacterStat theo StatType.</summary>
    public class CharacterStats : MonoBehaviour
    {
        readonly Dictionary<StatType, CharacterStat> stats = new Dictionary<StatType, CharacterStat>();
        bool init;
        public event Action StatsChanged;

        void Awake() { Init(); }

        void Add(StatType t, float v)
        {
            var s = new CharacterStat(v);
            s.Changed += () => { if (StatsChanged != null) StatsChanged(); };
            stats[t] = s;
        }

        void Init()
        {
            if (init) return;
            init = true;
            Add(StatType.MaxHP, 100f);
            Add(StatType.MaxLinhLuc, 100f);
            Add(StatType.HoiLinhLuc, 1f);
            Add(StatType.Cong, 12f);
            Add(StatType.Thu, 5f);
            Add(StatType.Toc, 5f);
            Add(StatType.CritRate, 0.05f);
            Add(StatType.CritDamage, 1.5f);
            Add(StatType.MayMan, 10f);
            Add(StatType.NeTranh, 0.05f);
            Add(StatType.KhangThienKiep, 0f);
        }

        public CharacterStat Get(StatType t) { Init(); return stats[t]; }
        public float Value(StatType t) { return Get(t).Value; }
        public void SetBase(StatType t, float v) { Get(t).BaseValue = v; }
        public void AddModifier(StatType t, StatModifier m) { Get(t).AddModifier(m); }

        public void RemoveAllFromSource(object source)
        {
            Init();
            foreach (var kv in stats) kv.Value.RemoveAllModifiersFromSource(source);
        }
    }
}
