using System.Collections.Generic;
using System.Linq;

namespace TuTien
{
    public static class SkillSystem
    {
        /// <summary>Trả về [đánh thường, skill1, skill2...] phù hợp hệ.</summary>
        public static SkillData[] LoadoutFor(NguHanh element, string extraSkillId = null)
        {
            var db = GameDatabase.Instance;
            var list = new List<SkillData>();
            list.Add(db.GetSkill("co_ban"));
            if (element == NguHanh.None) list.Add(db.GetSkill("tap_khi_pha"));
            else
            {
                var matching = db.skills.Where(s => s.element == element).ToArray();
                list.AddRange(matching);
                if (element == NguHanh.Thien) list.Add(db.GetSkill("kim_phong_tram"));
                if (element == NguHanh.Loi) list.Add(db.GetSkill("hoa_cau"));
            }
            if (!string.IsNullOrEmpty(extraSkillId))
            {
                var extra = db.GetSkill(extraSkillId);
                if (extra != null && !list.Contains(extra)) list.Add(extra);
            }
            return list.Where(s => s != null).Take(3).ToArray();
        }
    }
}
