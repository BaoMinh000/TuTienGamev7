using UnityEngine;

namespace TuTien
{
    /// <summary>Luân hồi: chết không phải hết. Giữ lại một phần tu vi và nhận Đạo Vận.</summary>
    public static class LuanHoiSystem
    {
        public const double KeepPercent = 0.15;

        public static void Reincarnate(GameObject player)
        {
            var gm = GameManager.Instance;
            var prog = player.GetComponent<CharacterProgression>();
            var health = player.GetComponent<HealthSystem>();
            var combat = player.GetComponent<CharacterCombat>();
            var linhCan = player.GetComponent<CharacterLinhCan>();
            var inv = player.GetComponent<Inventory>();

            // Đạo Vận = số tầng đã đạt + 1, dùng để tăng thiên phú vĩnh viễn
            gm.state.daoVan += prog.tierIndex + 1;
            gm.state.luanHoiCount++;
            double keep = prog.lifetimeExp * KeepPercent + gm.state.keptExp * 0.5;
            gm.state.keptExp = keep;

            // Roll lại linh căn, Đạo Vận cao làm tăng cơ hội ra linh căn tốt
            var db = GameDatabase.Instance;
            var rng = new System.Random();
            LinhCanData best = LinhCanRoller.Roll(db.linhCan, rng);
            int extraRolls = Mathf.Min(3, gm.state.daoVan / 10);
            for (int i = 0; i < extraRolls; i++)
            {
                var alt = LinhCanRoller.Roll(db.linhCan, rng);
                if (alt.tiLeXuatHien < best.tiLeXuatHien) best = alt;
            }
            linhCan.Assign(best);

            prog.lifetimeExp = 0;
            prog.pity = 0; prog.tamMaTimer = 0; prog.danDuocBonus = 0;
            prog.SetFromTotalExp(keep);
            ApplyDaoVanBonus(player, gm.state.daoVan);

            if (inv != null) inv.KeepOnlyHeirloom();
            health.FillAll();
            combat.ResetDeathFlag();
            if (BiCanhSystem.HasInstance && BiCanhSystem.Instance.Active) BiCanhSystem.Instance.Leave(false, false);
            player.transform.position = Ground.Snap(Vector3.zero);
            EventBus.Log(string.Format("<color=#b48cff>Luân hồi lần {0}. Linh căn mới: {1}. Đạo Vận: {2}.</color>", gm.state.luanHoiCount, best.tenLinhCan, gm.state.daoVan));
        }

        public static void ApplyDaoVanBonus(GameObject player, int daoVan)
        {
            var stats = player.GetComponent<CharacterStats>();
            stats.RemoveAllFromSource(typeof(LuanHoiSystem));
            stats.AddModifier(StatType.Cong, new StatModifier(daoVan * 1.5f, ModifierType.Flat, typeof(LuanHoiSystem)));
            stats.AddModifier(StatType.MaxHP, new StatModifier(daoVan * 10f, ModifierType.Flat, typeof(LuanHoiSystem)));
            stats.AddModifier(StatType.KhangThienKiep, new StatModifier(Mathf.Min(0.2f, daoVan * 0.003f), ModifierType.Flat, typeof(LuanHoiSystem)));
        }
    }
}
