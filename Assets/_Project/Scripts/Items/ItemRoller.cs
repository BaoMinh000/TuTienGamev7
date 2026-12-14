using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Sinh thuộc tính phụ và ổ khảm ngẫu nhiên cho trang bị.</summary>
    public static class ItemRoller
    {
        struct Affix { public StatType stat; public float min, max; public ModifierType mod; }

        static readonly Affix[] Pool =
        {
            new Affix { stat = StatType.Cong, min = 2, max = 10, mod = ModifierType.Flat },
            new Affix { stat = StatType.Thu, min = 2, max = 8, mod = ModifierType.Flat },
            new Affix { stat = StatType.MaxHP, min = 10, max = 60, mod = ModifierType.Flat },
            new Affix { stat = StatType.MaxLinhLuc, min = 15, max = 80, mod = ModifierType.Flat },
            new Affix { stat = StatType.CritRate, min = 0.01f, max = 0.05f, mod = ModifierType.Flat },
            new Affix { stat = StatType.CritDamage, min = 0.05f, max = 0.15f, mod = ModifierType.Flat },
            new Affix { stat = StatType.Toc, min = 1, max = 3, mod = ModifierType.Flat },
            new Affix { stat = StatType.MayMan, min = 3, max = 12, mod = ModifierType.Flat },
            new Affix { stat = StatType.NeTranh, min = 0.01f, max = 0.04f, mod = ModifierType.Flat },
        };

        public static int AffixCount(DoHiem r)
        {
            switch (r) { case DoHiem.Uncommon: return 1; case DoHiem.Rare: return 2; case DoHiem.Epic: return 3; case DoHiem.Legendary: return 4; default: return 0; }
        }

        public static int SocketCount(DoHiem r, System.Random rng)
        {
            switch (r)
            {
                case DoHiem.Uncommon: return rng.NextDouble() < 0.3 ? 1 : 0;
                case DoHiem.Rare: return 1;
                case DoHiem.Epic: return 2;
                case DoHiem.Legendary: return 3;
                default: return 0;
            }
        }

        /// <summary>Tạo một thể hiện trang bị. tier càng cao, chỉ số phụ càng mạnh.</summary>
        public static InventorySlot Roll(ItemData item, int tier, System.Random rng)
        {
            var s = new InventorySlot { itemId = item.id, count = 1 };
            if (!item.IsEquipment) return s;
            float scale = 1f + tier * 0.25f;
            var used = new HashSet<int>();
            int n = AffixCount(item.doHiem);
            for (int i = 0; i < n; i++)
            {
                int idx; int guard = 0;
                do { idx = rng.Next(Pool.Length); } while (!used.Add(idx) && guard++ < 20);
                var a = Pool[idx];
                float v = a.min + (float)rng.NextDouble() * (a.max - a.min);
                v = a.max <= 1f ? Mathf.Round(v * scale * 1000f) / 1000f : Mathf.Round(v * scale);
                s.affixes.Add(new StatBonus(a.stat, v, a.mod));
            }
            s.socketCap = SocketCount(item.doHiem, rng);
            return s;
        }

        public static long PriceOf(InventorySlot s)
        {
            var it = s.Item; if (it == null) return 0;
            long p = it.giaBan;
            p += (long)(it.giaBan * 0.5f * s.affixes.Count);
            return p;
        }

        public static string StatText(StatBonus b)
        {
            string name;
            switch (b.stat)
            {
                case StatType.MaxHP: name = "HP"; break;
                case StatType.MaxLinhLuc: name = "Linh lực"; break;
                case StatType.Cong: name = "Công"; break;
                case StatType.Thu: name = "Thủ"; break;
                case StatType.Toc: name = "Tốc"; break;
                case StatType.CritRate: name = "Bạo kích"; break;
                case StatType.CritDamage: name = "Bạo thương"; break;
                case StatType.MayMan: name = "May mắn"; break;
                case StatType.NeTranh: name = "Né tránh"; break;
                case StatType.KhangThienKiep: name = "Kháng kiếp"; break;
                default: name = b.stat.ToString(); break;
            }
            bool pct = b.stat == StatType.CritRate || b.stat == StatType.CritDamage || b.stat == StatType.NeTranh || b.stat == StatType.KhangThienKiep || b.mod != ModifierType.Flat;
            return "+" + (pct ? (b.value * 100f).ToString("0.#") + "%" : b.value.ToString("0.#")) + " " + name;
        }
    }
}
