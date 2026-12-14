using System.Collections.Generic;

namespace TuTien
{
    public struct StatLine
    {
        public string source;
        public float value;
    }

    /// <summary>Giải thích một chỉ số đến từ đâu, dùng cho bảng chỉ số chi tiết.</summary>
    public static class StatReport
    {
        public static List<StatLine> Explain(PlayerController pl, StatType type)
        {
            var stat = pl.Combat.Stats.Get(type);
            var lines = new List<StatLine>();
            if (stat.BaseValue != 0f) lines.Add(new StatLine { source = "Gốc", value = stat.BaseValue });
            stat.Breakdown((src, v) =>
            {
                if (v == 0f) return;
                string name = SourceName(pl, src);
                int i = lines.FindIndex(l => l.source == name);
                if (i < 0) lines.Add(new StatLine { source = name, value = v });
                else lines[i] = new StatLine { source = name, value = lines[i].value + v };
            });
            return lines;
        }

        static string SourceName(PlayerController pl, object src)
        {
            if (src is CharacterProgression) return "Cảnh giới";
            if (src is CharacterLinhCan) return "Linh căn";
            if (ReferenceEquals(src, typeof(LuanHoiSystem))) return "Đạo Vận";
            if (pl.CongPhap != null && pl.CongPhap.Owns(src)) return "Công pháp";
            if (pl.Pet != null && pl.Pet.Owns(src)) return "Linh thú";
            EquipSlot slot;
            if (pl.Inventory != null && pl.Inventory.TryGetSlotOfSource(src, out slot))
            {
                InventorySlot inst;
                return pl.Inventory.equipped.TryGetValue(slot, out inst) && inst.Item != null ? inst.Item.tenItem : "Trang bị";
            }
            return "Khác";
        }
    }
}
