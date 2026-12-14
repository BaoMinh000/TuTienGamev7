namespace TuTien
{
    /// <summary>Bảng ngũ hành: tương khắc, tương sinh.</summary>
    public static class ElementChart
    {
        public const float KhacMult = 1.3f;
        public const float BiKhacMult = 0.8f;

        // Kim khắc Mộc, Mộc khắc Thổ, Thổ khắc Thủy, Thủy khắc Hỏa, Hỏa khắc Kim
        public static NguHanh Khac(NguHanh e)
        {
            switch (e)
            {
                case NguHanh.Kim: return NguHanh.Moc;
                case NguHanh.Moc: return NguHanh.Tho;
                case NguHanh.Tho: return NguHanh.Thuy;
                case NguHanh.Thuy: return NguHanh.Hoa;
                case NguHanh.Hoa: return NguHanh.Kim;
                default: return NguHanh.None;
            }
        }

        // Mộc sinh Hỏa, Hỏa sinh Thổ, Thổ sinh Kim, Kim sinh Thủy, Thủy sinh Mộc
        public static NguHanh Sinh(NguHanh e)
        {
            switch (e)
            {
                case NguHanh.Moc: return NguHanh.Hoa;
                case NguHanh.Hoa: return NguHanh.Tho;
                case NguHanh.Tho: return NguHanh.Kim;
                case NguHanh.Kim: return NguHanh.Thuy;
                case NguHanh.Thuy: return NguHanh.Moc;
                default: return NguHanh.None;
            }
        }

        /// <summary>Hành mà e được sinh bởi (ứng với trường "sinhHe" trong bản thiết kế gốc).</summary>
        public static NguHanh DuocSinhBoi(NguHanh e)
        {
            switch (e)
            {
                case NguHanh.Hoa: return NguHanh.Moc;
                case NguHanh.Tho: return NguHanh.Hoa;
                case NguHanh.Kim: return NguHanh.Tho;
                case NguHanh.Thuy: return NguHanh.Kim;
                case NguHanh.Moc: return NguHanh.Thuy;
                default: return NguHanh.None;
            }
        }

        public static bool IsKhac(NguHanh attacker, NguHanh defender)
        {
            return attacker != NguHanh.None && Khac(attacker) == defender;
        }

        /// <summary>Dị linh căn quy về hành gốc: Băng thuộc Thủy, Phong thuộc Mộc; Lôi đứng riêng.</summary>
        public static NguHanh Base(NguHanh e)
        {
            if (e == NguHanh.Bang) return NguHanh.Thuy;
            if (e == NguHanh.Phong) return NguHanh.Moc;
            return e;
        }

        public static bool IsDi(NguHanh e) { return e == NguHanh.Loi || e == NguHanh.Bang || e == NguHanh.Phong; }

        public static float Multiplier(NguHanh attacker, NguHanh defender)
        {
            if (defender == NguHanh.Thien) return 1f;                // Thiên linh căn không bị khắc
            if (attacker == NguHanh.Thien) return 1.1f;
            float di = IsDi(attacker) ? 1.1f : 1f;                   // dị linh căn mạnh hơn một chút
            NguHanh a = Base(attacker), d = Base(defender);
            if (IsKhac(a, d)) return KhacMult * di;
            if (IsKhac(d, a)) return BiKhacMult;
            return di;
        }
    }
}
