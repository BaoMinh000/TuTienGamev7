using UnityEngine;

namespace TuTien
{
    [CreateAssetMenu(menuName = "TuTien/Skill", fileName = "Skill")]
    public class SkillData : ScriptableObject
    {
        public string id;
        public string tenSkill;
        public NguHanh element;
        public float heSo = 1.5f;
        public float linhLucTieuHao = 20;
        public float hoiChieu = 3f;
        public float tamXa = 3f;
        public bool aoe;
        public float banKinh = 4f;
        public Color mau = Color.white;
        [TextArea] public string moTa;
    }
}
