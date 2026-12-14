using UnityEngine;

namespace TuTien
{
    [CreateAssetMenu(menuName = "TuTien/Linh Can", fileName = "LinhCan")]
    public class LinhCanData : ScriptableObject
    {
        public string id;
        public string tenLinhCan;
        public NguHanh type;
        public DoHiem rarity;
        [TextArea] public string moTa;
        public float tocDoTuLuyenMultiplier = 1f;
        public float bonusTiLeDotPha;
        public float khangThienKiep;
        public float bonusCong, bonusThu, bonusHP;
        public float bonusCritRate, bonusCritDamage;
        public bool coHoiPhucTuDong;
        public bool coDotPhaNhanh;
        [Tooltip("Trọng số xuất hiện (sẽ được chuẩn hóa khi random)")]
        public float tiLeXuatHien = 0.1f;
        public Color mau = Color.white;
    }
}
