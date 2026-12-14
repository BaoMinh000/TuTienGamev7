using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Kho dữ liệu trung tâm. Nạp từ Resources/GameDatabase.asset, nếu không có thì dựng dữ liệu mặc định trong bộ nhớ.</summary>
    public class GameDatabase : ScriptableObject
    {
        public CanhGioiData[] canhGioi;
        public LinhCanData[] linhCan;
        public SkillData[] skills;
        public ItemData[] items;
        public LinhThuData[] linhThu;
        public FactionData[] factions;
        public RegionData[] regions;
        public CongPhapData[] congPhap;

        static GameDatabase inst;
        Dictionary<string, Object> lookup;

        public static GameDatabase Instance
        {
            get
            {
                if (inst == null)
                {
                    inst = Resources.Load<GameDatabase>("GameDatabase");
                    if (inst == null) inst = DefaultGameData.CreateDatabase();
                    inst.BuildLookup();
                }
                return inst;
            }
        }

        public static void ResetCache() { inst = null; }

        void BuildLookup()
        {
            lookup = new Dictionary<string, Object>();
            Add(canhGioi); Add(linhCan); Add(skills); Add(items); Add(linhThu); Add(factions); Add(regions); Add(congPhap);
            System.Array.Sort(canhGioi, (a, b) => a.thuTu.CompareTo(b.thuTu));
        }

        void Add<T>(T[] arr) where T : ScriptableObject
        {
            if (arr == null) return;
            foreach (var o in arr)
            {
                if (o == null) continue;
                string id = (string)typeof(T).GetField("id").GetValue(o);
                lookup[typeof(T).Name + ":" + id] = o;
            }
        }

        T Get<T>(string id) where T : ScriptableObject
        {
            if (string.IsNullOrEmpty(id)) return null;
            Object o;
            return lookup.TryGetValue(typeof(T).Name + ":" + id, out o) ? (T)o : null;
        }

        public LinhCanData GetLinhCan(string id) { return Get<LinhCanData>(id); }
        public ItemData GetItem(string id) { return Get<ItemData>(id); }
        public SkillData GetSkill(string id) { return Get<SkillData>(id); }
        public FactionData GetFaction(string id) { return Get<FactionData>(id); }
        public RegionData GetRegion(string id) { return Get<RegionData>(id); }
        public LinhThuData GetLinhThu(string id) { return Get<LinhThuData>(id); }
        public CongPhapData GetCongPhap(string id) { return Get<CongPhapData>(id); }
    }
}
