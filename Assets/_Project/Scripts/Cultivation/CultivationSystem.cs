using UnityEngine;

namespace TuTien
{
    /// <summary>Công thức tu luyện thuần (dễ unit test).</summary>
    public static class CultivationSystem
    {
        public const float PityPerFail = 0.02f;

        public static float SuccessChance(float tiLeCanhGioi, float bonusLinhCan, float bonusDan, float pity, bool tamMa)
        {
            return Mathf.Clamp01(tiLeCanhGioi + bonusLinhCan + bonusDan + pity - (tamMa ? 0.1f : 0f));
        }

        public static float SuccessChance(CharacterProgression p)
        {
            var c = p.Current;
            if (c == null) return 0f;
            float lc = p.LinhCan != null && p.LinhCan.data != null ? p.LinhCan.data.bonusTiLeDotPha : 0f;
            float raw = SuccessChance(c.tiLeDotPha, lc, p.danDuocBonus, p.pity, p.tamMaTimer > 0f);
            return Mathf.Clamp01(raw - (p.danDoc > 70f ? 0.1f : 0f));
        }

        public static float ExpPerSecond(CharacterProgression p)
        {
            float mult = 1f;
            if (p.LinhCan != null && p.LinhCan.data != null) mult = p.LinhCan.data.tocDoTuLuyenMultiplier;
            float tamMa = p.tamMaTimer > 0f ? 0.7f : 1f;
            float doc = 1f - Mathf.Clamp(p.danDoc, 0f, 100f) / 200f;           // đan độc làm chậm tu luyện tối đa 50%
            return p.baseExpPerSecond * mult * p.zoneMultiplier * (1f + p.expBonusPercent + p.congPhapExpBonus) * tamMa * doc * p.speedCheat;
        }
    }
}
