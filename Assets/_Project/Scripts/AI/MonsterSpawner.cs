using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Sinh quái theo vùng, hồi sinh sau một thời gian.</summary>
    public class MonsterSpawner : MonoBehaviour
    {
        public RegionData region;
        public float respawnDelay = 25f;
        readonly List<float> pendingRespawns = new List<float>();
        int alive;

        public void Init(RegionData r)
        {
            region = r;
            for (int i = 0; i < r.soLuongQuai; i++) SpawnOne();
        }

        void SpawnOne()
        {
            Vector2 p = Random.insideUnitCircle * (region.radius * 0.85f);
            Vector3 pos = region.center + new Vector3(p.x, 0, p.y);
            if (Vector3.Distance(pos, Vector3.zero) < 6f) pos += new Vector3(10, 0, 10); // không sinh quái ngay chỗ spawn
            int tier = Random.Range(region.minTier, region.maxTier + 1);
            var m = CharacterFactory.CreateMonster(region, tier, pos);
            m.GetComponent<EnemyAI>().spawner = this;
            alive++;
        }

        public void NotifyDeath(EnemyAI e) { alive--; pendingRespawns.Add(Time.time + respawnDelay); }

        void Update()
        {
            for (int i = pendingRespawns.Count - 1; i >= 0; i--)
                if (Time.time >= pendingRespawns[i]) { pendingRespawns.RemoveAt(i); SpawnOne(); }
        }
    }
}
