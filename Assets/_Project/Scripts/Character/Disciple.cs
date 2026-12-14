using System;
using System.Collections.Generic;

namespace TuTien
{
    [Serializable]
    public class Disciple
    {
        public static readonly string[] AllTraits = { "Nóng nảy", "Tham lam", "Nhân hậu", "Cẩn thận", "Kiêu ngạo", "Trung thành", "Báo thù", "Hiếu học" };

        public int talent = 50;     // tư chất 1-100: tăng tốc độ tu luyện
        public int luck = 50;       // may mắn 1-100: tăng tỷ lệ đột phá/rơi đồ
        public int loyalty = 50;    // trung thành với môn phái
        public List<string> traits = new List<string>();

        public static Disciple Random(System.Random rng, int traitCount = 2)
        {
            var d = new Disciple { talent = rng.Next(20, 100), luck = rng.Next(10, 100), loyalty = rng.Next(30, 80) };
            while (d.traits.Count < traitCount)
            {
                string t = AllTraits[rng.Next(AllTraits.Length)];
                if (!d.traits.Contains(t)) d.traits.Add(t);
            }
            return d;
        }

        public bool Has(string trait) { return traits.Contains(trait); }
        public float TalentExpBonus { get { return (talent - 50) / 200f; } }       // -0.25 .. +0.25
        public float LuckBreakthroughBonus { get { return (luck - 50) / 1000f; } } // -0.05 .. +0.05
    }
}
