using UnityEngine;

namespace TuTien
{
    [CreateAssetMenu(menuName = "TuTien/Region", fileName = "Region")]
    public class RegionData : ScriptableObject
    {
        public string id;
        public string tenVung;
        public string canhGioiDeNghi;
        public float linhKhiMultiplier = 1f;
        public Vector3 center;
        public float radius = 35f;
        public int minTier;
        public int maxTier = 3;
        public NguHanh monsterElement = NguHanh.None;
        public string monsterName = "Yêu thú";
        public Color mau = Color.green;
        public int soLuongQuai = 8;
    }
}
