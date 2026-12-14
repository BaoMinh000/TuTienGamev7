using UnityEngine;

namespace TuTien
{
    [CreateAssetMenu(menuName = "TuTien/Linh Thu", fileName = "LinhThu")]
    public class LinhThuData : ScriptableObject
    {
        public string id;
        public string tenLinhThu;
        public PhamCap phamCap;
        public LinhThuRole vaiTro;
        public NguHanh element;
        public float tocDoDi = 2f;
        public float tocDoChay = 6f;
        public float tocDoXoay = 180f;
        public float doCaoNhay = 3f;
        public int ngoTinh = 1;
        public float hp = 100;
        public Color mau = Color.white;
        public Vector3 kichThuoc = Vector3.one;
        public PrimitiveType hinhDang = PrimitiveType.Capsule;
    }
}
