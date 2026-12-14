using UnityEngine;

namespace TuTien
{
    public struct DamageResult
    {
        public float amount;
        public bool dodged;
        public bool crit;
        public float elementMult;
    }

    public static class DamageSystem
    {
        /// <summary>
        /// Dmg = (Cong x HeSoSkill - Thu x 0.5) x HeNguHanh x (Crit ? CritDmg : 1) x Random(0.95..1.05)
        /// </summary>
        public static DamageResult Calculate(CharacterStats atk, NguHanh atkEl, float skillMult, CharacterStats def, NguHanh defEl, System.Random rng)
        {
            var r = new DamageResult { elementMult = ElementChart.Multiplier(atkEl, defEl) };
            if (def == null) return r;
            float dodge = Mathf.Clamp(def.Value(StatType.NeTranh), 0f, 0.75f);
            if (rng.NextDouble() < dodge) { r.dodged = true; return r; }

            float cong = atk != null ? atk.Value(StatType.Cong) : 10f;
            float critRate = atk != null ? atk.Value(StatType.CritRate) + atk.Value(StatType.MayMan) * 0.001f : 0.05f;
            float critDmg = atk != null ? atk.Value(StatType.CritDamage) : 1.5f;

            float raw = cong * skillMult - def.Value(StatType.Thu) * 0.5f;
            raw = Mathf.Max(raw, cong * skillMult * 0.1f);        // luôn gây ít nhất 10%
            r.crit = rng.NextDouble() < Mathf.Clamp01(critRate);
            float rand = 0.95f + (float)rng.NextDouble() * 0.1f;
            r.amount = Mathf.Max(1f, raw * r.elementMult * (r.crit ? critDmg : 1f) * rand);
            return r;
        }
    }
}
