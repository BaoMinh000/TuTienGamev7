using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    [CreateAssetMenu(menuName = "TuTien/Cong Phap", fileName = "CongPhap")]
    public class CongPhapData : ScriptableObject
    {
        public string id;
        public string tenCongPhap;
        public DoHiem phamCap;
        public NguHanh element;
        public float expBonus = 0.1f;          // cộng vào tốc độ tu luyện
        public string skillId;                 // kỹ năng đi kèm (để trống = không có)
        public List<StatBonus> bonuses = new List<StatBonus>();
        public int minTier;                    // yêu cầu chỉ số tầng
        public long giaHoc;                    // học từ trưởng lão môn phái
        public string factionId;               // phái truyền dạy ("" = không có phái)
        [TextArea] public string moTa;
    }
}
