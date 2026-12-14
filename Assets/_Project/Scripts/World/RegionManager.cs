using UnityEngine;

namespace TuTien
{
    public class RegionManager : Singleton<RegionManager>
    {
        RegionData[] regions;
        public float wildernessMultiplier = 0.7f;

        public void Init() { regions = GameDatabase.Instance.regions; }

        public RegionData RegionAt(Vector3 pos)
        {
            if (regions == null) Init();
            RegionData best = null; float bd = float.MaxValue;
            foreach (var r in regions)
            {
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(r.center.x, r.center.z));
                if (d <= r.radius && d < bd) { bd = d; best = r; }
            }
            return best;
        }

        public float LinhKhiAt(Vector3 pos)
        {
            if (BiCanhSystem.HasInstance && BiCanhSystem.Instance.Active && pos.x > 500f) return 2.5f;
            var r = RegionAt(pos);
            return r != null ? r.linhKhiMultiplier : wildernessMultiplier;
        }
    }
}
