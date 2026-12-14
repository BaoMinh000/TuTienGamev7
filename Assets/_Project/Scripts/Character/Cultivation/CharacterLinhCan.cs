using UnityEngine;

namespace TuTien
{
    /// <summary>Quản lý linh căn và các buff do linh căn mang lại.</summary>
    [RequireComponent(typeof(CharacterStats))]
    public class CharacterLinhCan : MonoBehaviour
    {
        public LinhCanData data;
        CharacterStats stats;
        HealthSystem health;

        public NguHanh Element { get { return data != null ? data.type : NguHanh.None; } }

        void Awake() { stats = GetComponent<CharacterStats>(); health = GetComponent<HealthSystem>(); }

        public void Assign(LinhCanData d)
        {
            if (stats == null) stats = GetComponent<CharacterStats>();
            if (health == null) health = GetComponent<HealthSystem>();
            stats.RemoveAllFromSource(this);
            data = d;
            if (d == null) return;
            stats.AddModifier(StatType.Cong, new StatModifier(d.bonusCong, ModifierType.Flat, this));
            stats.AddModifier(StatType.Thu, new StatModifier(d.bonusThu, ModifierType.Flat, this));
            stats.AddModifier(StatType.MaxHP, new StatModifier(d.bonusHP, ModifierType.Flat, this));
            stats.AddModifier(StatType.CritRate, new StatModifier(d.bonusCritRate, ModifierType.Flat, this));
            stats.AddModifier(StatType.CritDamage, new StatModifier(d.bonusCritDamage, ModifierType.Flat, this));
            stats.AddModifier(StatType.KhangThienKiep, new StatModifier(d.khangThienKiep, ModifierType.Flat, this));
            if (health != null) { health.autoRegen = d.coHoiPhucTuDong; health.RefreshMax(); }
        }
    }
}
