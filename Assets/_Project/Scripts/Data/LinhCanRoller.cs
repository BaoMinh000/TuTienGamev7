using System;

namespace TuTien
{
    public static class LinhCanRoller
    {
        /// <summary>Random có trọng số, tự chuẩn hóa nên tổng không cần đúng 1.</summary>
        public static LinhCanData Roll(LinhCanData[] all, Random rng)
        {
            if (all == null || all.Length == 0) return null;
            double total = 0;
            for (int i = 0; i < all.Length; i++) total += Math.Max(0f, all[i].tiLeXuatHien);
            if (total <= 0) return all[0];
            double r = rng.NextDouble() * total;
            double acc = 0;
            for (int i = 0; i < all.Length; i++)
            {
                acc += Math.Max(0f, all[i].tiLeXuatHien);
                if (r <= acc) return all[i];
            }
            return all[all.Length - 1];
        }
    }
}
