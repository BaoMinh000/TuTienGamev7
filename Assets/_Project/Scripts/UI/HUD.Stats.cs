using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TuTien
{
    /// <summary>Bảng chỉ số chi tiết (mở từ Túi đồ bằng nút "Xem chi tiết").</summary>
    public partial class HUD
    {
        static readonly string[] StatTabs = { "Chỉ số", "Chiến đấu", "Tu luyện", "Thân phận" };
        int statTab;
        Vector2 statScroll;
        readonly HashSet<StatType> expanded = new HashSet<StatType>();

        static string StatName(StatType t)
        {
            switch (t)
            {
                case StatType.MaxHP: return "Sinh lực tối đa";
                case StatType.MaxLinhLuc: return "Linh lực tối đa";
                case StatType.HoiLinhLuc: return "Hồi linh lực /giây";
                case StatType.Cong: return "Công";
                case StatType.Thu: return "Thủ";
                case StatType.Toc: return "Tốc";
                case StatType.CritRate: return "Tỷ lệ bạo kích";
                case StatType.CritDamage: return "Bạo thương";
                case StatType.MayMan: return "May mắn";
                case StatType.NeTranh: return "Né tránh";
                case StatType.KhangThienKiep: return "Kháng thiên kiếp";
                default: return t.ToString();
            }
        }

        static string Format(StatType t, float v)
        {
            bool pct = t == StatType.CritRate || t == StatType.CritDamage || t == StatType.NeTranh || t == StatType.KhangThienKiep;
            return pct ? (v * 100f).ToString("0.#") + "%" : v.ToString("0.#");
        }

        static string Pct(float v) { return (v * 100f).ToString("0.#") + "%"; }

        void DrawStats(PlayerController pl)
        {
            Rect w = new Rect(vw / 2 - 360, 40, 720, 640);
            GUI.Box(w, "", box);
            GUI.Label(new Rect(w.x + 14, w.y + 8, 400, 30), "CHỈ SỐ CHI TIẾT", title);
            if (GUI.Button(new Rect(w.xMax - 190, w.y + 6, 90, 32), "« Túi đồ", btn)) panel = Panel.Inventory;
            if (GUI.Button(new Rect(w.xMax - 92, w.y + 6, 80, 32), "[X] Đóng", btn)) panel = Panel.None;
            for (int i = 0; i < StatTabs.Length; i++)
                if (GUI.Toggle(new Rect(w.x + 14 + i * 174, w.y + 46, 168, 34), statTab == i, StatTabs[i], btn) && statTab != i) { statTab = i; statScroll = Vector2.zero; }

            var area = new Rect(w.x + 14, w.y + 90, 692, 538);
            if (statTab == 0) DrawStatList(pl, area);
            else
            {
                string text = statTab == 1 ? CombatText(pl) : statTab == 2 ? CultivationText(pl) : IdentityText(pl);
                float h = label.CalcHeight(new GUIContent(text), 660);
                statScroll = GUI.BeginScrollView(area, statScroll, new Rect(0, 0, 668, h));
                GUI.Label(new Rect(4, 0, 660, h), text, label);
                GUI.EndScrollView();
            }
        }

        void DrawStatList(PlayerController pl, Rect area)
        {
            var types = (StatType[])System.Enum.GetValues(typeof(StatType));
            float height = 0;
            foreach (var t in types) height += 40 + (expanded.Contains(t) ? Mathf.Max(1, StatReport.Explain(pl, t).Count) * 22 + 6 : 0);
            statScroll = GUI.BeginScrollView(area, statScroll, new Rect(0, 0, 668, height));
            float y = 0;
            foreach (var t in types)
            {
                bool open = expanded.Contains(t);
                if (GUI.Button(new Rect(0, y, 668, 36), "", btn)) { if (open) expanded.Remove(t); else expanded.Add(t); }
                GUI.Label(new Rect(12, y + 7, 420, 24), (open ? "▼  " : "►  ") + StatName(t), label);
                GUI.Label(new Rect(470, y + 7, 180, 24), "<b><color=#ffd24a>" + Format(t, pl.Combat.Stats.Value(t)) + "</color></b>", label);
                y += 40;
                if (!open) continue;
                var lines = StatReport.Explain(pl, t);
                if (lines.Count == 0) { GUI.Label(new Rect(44, y, 500, 22), "Chưa có nguồn cộng nào.", small); y += 22; }
                foreach (var line in lines)
                {
                    GUI.Label(new Rect(44, y, 400, 22), line.source, small);
                    GUI.Label(new Rect(470, y, 180, 22), (line.value >= 0 ? "+" : "") + Format(t, line.value), small);
                    y += 22;
                }
                y += 6;
            }
            GUI.EndScrollView();
        }

        string CombatText(PlayerController pl)
        {
            var st = pl.Combat.Stats; var h = pl.Combat.Health;
            float cong = st.Value(StatType.Cong);
            float crit = Mathf.Clamp01(st.Value(StatType.CritRate) + st.Value(StatType.MayMan) * 0.001f);
            float critDmg = st.Value(StatType.CritDamage);
            float dodge = Mathf.Clamp(st.Value(StatType.NeTranh), 0f, 0.75f);
            float avg = 1f + crit * (critDmg - 1f);
            var sb = new StringBuilder();
            sb.AppendLine("<b>Tổng quan</b>");
            sb.AppendLine("Sinh lực: " + Mathf.CeilToInt(h.CurrentHP) + " / " + Mathf.CeilToInt(h.MaxHP));
            sb.AppendLine("Linh lực: " + Mathf.FloorToInt(h.CurrentLinhLuc) + " / " + Mathf.FloorToInt(h.MaxLinhLuc));
            sb.AppendLine("Tỷ lệ bạo thực tế (gồm May mắn): " + Pct(crit));
            sb.AppendLine("Né tránh thực tế (tối đa 75%): " + Pct(dodge));
            sb.AppendLine("Thủ chặn mỗi đòn: " + (st.Value(StatType.Thu) * 0.5f).ToString("0.#") + " sát thương");
            sb.AppendLine("Máu hiệu dụng (tính né): " + Mathf.RoundToInt(h.MaxHP / (1f - dodge)));
            sb.AppendLine("Tốc độ chạy: " + (pl.Mounted ? pl.Pet.data.tocDoChay : pl.baseSpeed + st.Value(StatType.Toc) * 0.1f).ToString("0.#") + " m/s");
            sb.AppendLine("Tự hồi sinh lực: " + (h.autoRegen ? Pct(h.hpRegenPercentPerSec) + " /giây" : "không"));
            sb.AppendLine();
            sb.AppendLine("<b>Kỹ năng</b> (sát thương trung bình lên mục tiêu 0 Thủ, chưa tính ngũ hành)");
            if (pl.Loadout != null)
                for (int i = 0; i < pl.Loadout.Length; i++)
                {
                    var s = pl.Loadout[i];
                    float cd = i == 0 ? pl.Combat.basicInterval : s.hoiChieu;
                    float dmg = cong * s.heSo * avg;
                    sb.AppendLine("• <b>" + s.tenSkill + "</b> [" + s.element + "]: " + Mathf.RoundToInt(dmg) + " sát thương · hồi " + cd.ToString("0.#") + "s · tốn " + s.linhLucTieuHao + " linh lực · " + (s.aoe ? "diện rộng " + s.banKinh.ToString("0.#") + "m" : "tầm " + s.tamXa.ToString("0.#") + "m") + (i == 0 && cd > 0 ? " · " + Mathf.RoundToInt(dmg / cd) + " ST/giây" : ""));
                }
            var el = ElementChart.Base(pl.Combat.Element);
            if (ElementChart.Khac(el) != NguHanh.None) sb.AppendLine("\nKhắc: <color=#8f8>" + ElementChart.Khac(el) + "</color>");
            foreach (NguHanh other in System.Enum.GetValues(typeof(NguHanh)))
                if (other != NguHanh.None && el != NguHanh.None && ElementChart.Khac(other) == el) { sb.AppendLine("Bị khắc bởi: <color=#f88>" + other + "</color>"); break; }
            return sb.ToString();
        }

        string CultivationText(PlayerController pl)
        {
            var p = pl.Progression;
            var lc = pl.Combat.LinhCan.data;
            var sb = new StringBuilder();
            sb.AppendLine("<b>Cảnh giới:</b> " + p.Current.TenDayDu + (p.Next != null ? "  →  " + p.Next.TenDayDu : " (đỉnh)"));
            sb.AppendLine("Tu vi: " + (long)p.exp + " / " + (long)p.ExpRequired + "   ·   Tích lũy cả kiếp: " + (long)p.lifetimeExp);
            sb.AppendLine();
            sb.AppendLine("<b>Tốc độ tu luyện: " + p.ExpPerSecond.ToString("0.0") + " tu vi/giây</b>");
            sb.AppendLine("Gốc: " + p.baseExpPerSecond.ToString("0.#") + "/giây");
            sb.AppendLine("Linh căn: x" + (lc != null ? lc.tocDoTuLuyenMultiplier : 1f).ToString("0.##"));
            sb.AppendLine("Linh khí khu vực: x" + p.zoneMultiplier.ToString("0.##"));
            sb.AppendLine("Công pháp: +" + Pct(p.congPhapExpBonus) + "   ·   Cộng thêm khác: +" + Pct(p.expBonusPercent));
            if (p.danDoc > 0f) sb.AppendLine("<color=#fa8>Đan độc " + Mathf.RoundToInt(p.danDoc) + "/100: tốc độ -" + Pct(p.danDoc / 200f) + "</color>");
            if (p.tamMaTimer > 0f) sb.AppendLine("<color=#f88>Tâm ma: tốc độ -30%, đột phá -10% (còn " + Mathf.CeilToInt(p.tamMaTimer) + "s)</color>");
            sb.AppendLine();
            if (p.Next != null)
            {
                sb.AppendLine("<b>Tỷ lệ đột phá: " + Pct(p.SuccessChance) + "</b>" + (p.IsMajorBreakthrough ? "  (kèm Thiên kiếp)" : ""));
                sb.AppendLine("Theo cảnh giới: " + Pct(p.Current.tiLeDotPha));
                sb.AppendLine("Linh căn: +" + Pct(lc != null ? lc.bonusTiLeDotPha : 0f) + "   ·   Đan dược: +" + Pct(p.danDuocBonus) + "   ·   Tích lũy thất bại: +" + Pct(p.pity));
                if (p.danDoc > 70f) sb.AppendLine("<color=#fa8>Đan độc trên 70: -10%</color>");
            }
            return sb.ToString();
        }

        string IdentityText(PlayerController pl)
        {
            var gs = GameManager.Instance.state;
            var lc = pl.Combat.LinhCan.data;
            var sm = SectManager.Instance;
            var cp = pl.CongPhap.Active;
            var sb = new StringBuilder();
            sb.AppendLine("<b>" + gs.playerName + "</b> · " + gs.gender.Label());
            if (lc != null) sb.AppendLine("Linh căn: <color=#9ad>" + lc.tenLinhCan + "</color> (hệ " + lc.type + ", " + lc.rarity + ")\n" + lc.moTa);
            sb.AppendLine();
            sb.AppendLine("Môn phái: " + (sm.hasSect ? sm.sectName + " (" + sm.members.Count + " đệ tử)" : "Tán tu"));
            sb.AppendLine("Công pháp đang vận hành: " + (cp != null ? cp.tenCongPhap : "-") + "   ·   Đã học: " + pl.CongPhap.learned.Count);
            sb.AppendLine("Linh thú: " + (pl.Pet != null ? pl.Pet.DisplayName + " cấp " + pl.Pet.level + " (vui " + Mathf.RoundToInt(pl.Pet.happiness) + ")" : "chưa có"));
            sb.AppendLine("Linh thạch: " + pl.Inventory.linhThach);
            sb.AppendLine();
            sb.AppendLine("<b>Nhân quả & Luân hồi</b>");
            sb.AppendLine("Công đức: " + gs.congDuc.ToString("0") + "   ·   Nghiệp lực: " + gs.nghiepLuc.ToString("0"));
            sb.AppendLine("Hệ số thiên kiếp: x" + GameManager.Instance.TribulationKarmaMultiplier().ToString("0.##"));
            sb.AppendLine("Đạo Vận: " + gs.daoVan + "   ·   Luân hồi: " + gs.luanHoiCount + "   ·   Phi thăng: " + gs.phiThang);
            return sb.ToString();
        }
    }
}
