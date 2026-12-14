using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    public class Faction
    {
        public FactionData data;
        public readonly List<NPCController> members = new List<NPCController>();
        public readonly Dictionary<string, int> relations = new Dictionary<string, int>();
        public long funds = 500;
        public float power;
        public int pendingRecruits;
        public string Id { get { return data.id; } }
        public string Name { get { return data.tenPhai; } }

        public int GetRelation(string other)
        {
            int v; return relations.TryGetValue(other, out v) ? v : 0;
        }

        public void RecomputePower()
        {
            float p = 0f;
            foreach (var m in members)
            {
                if (m == null || m.Progression == null) continue;
                p += Mathf.Pow(m.Progression.tierIndex + 1, 1.5f);
            }
            power = p;
        }
    }
}
