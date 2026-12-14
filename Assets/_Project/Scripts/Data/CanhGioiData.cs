using UnityEngine;

namespace TuTien
{
    public static class CanhGioiNames
    {
        public static string Dai(DaiCanhGioi d)
        {
            switch (d)
            {
                case DaiCanhGioi.LuyenKhi: return "Luyện Khí";
                case DaiCanhGioi.TrucCo: return "Trúc Cơ";
                case DaiCanhGioi.KimDan: return "Kim Đan";
                case DaiCanhGioi.NguyenAnh: return "Nguyên Anh";
                default: return "Hóa Thần";
            }
        }
    }

    [CreateAssetMenu(menuName = "TuTien/Canh Gioi", fileName = "CanhGioi")]
    public class CanhGioiData : ScriptableObject
    {
        public string id;
        public DaiCanhGioi daiCanhGioi;
        public int thuTu;
        public string danhHieu;
        public long expYeuCau = 100;
        [Range(0f, 1f)] public float tiLeDotPha = 1f;
        public float bonusHP;
        public float bonusCong;
        public float linhLucToiDa = 100;
        public float hoiLinhLuc = 1;
        [Header("Thiên kiếp khi RỜI đại cảnh giới này")]
        public float thienKiepDamage = 20;
        public int thienKiepSoDot = 3;
        public int thoNguyen = 120;

        public string TenDayDu { get { return CanhGioiNames.Dai(daiCanhGioi) + " " + danhHieu; } }
    }
}
