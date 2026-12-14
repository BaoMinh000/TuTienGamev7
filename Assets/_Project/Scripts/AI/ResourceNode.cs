using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Điểm tài nguyên (linh thảo, khoáng): có thể thu thập và tự hồi sinh.</summary>
    public class ResourceNode : MonoBehaviour
    {
        public static readonly List<ResourceNode> All = new List<ResourceNode>();
        public string itemId = "linh_thao";
        public int amount = 1;
        public float respawnTime = 45f;
        public long linhThachDrop = 8;
        public bool Available { get; private set; }
        float respawnAt;
        Renderer[] rends;

        void OnEnable() { All.Add(this); Available = true; }
        void OnDisable() { All.Remove(this); }

        void Update()
        {
            if (!Available && Time.time >= respawnAt) { Available = true; SetVisible(true); }
        }

        void SetVisible(bool v)
        {
            if (rends == null) rends = GetComponentsInChildren<Renderer>();
            foreach (var r in rends) if (r != null) r.enabled = v;
        }

        public bool Harvest(CharacterCombat who)
        {
            if (!Available) return false;
            Available = false; respawnAt = Time.time + respawnTime; SetVisible(false);
            var inv = who != null ? who.GetComponent<Inventory>() : null;
            if (inv != null)
            {
                inv.Add(GameDatabase.Instance.GetItem(itemId), amount);
                inv.AddLinhThach(linhThachDrop);
                EventBus.Log("Thu thập được " + amount + " " + GameDatabase.Instance.GetItem(itemId).tenItem);
            }
            else
            {
                var npc = who != null ? who.GetComponent<NPCController>() : null;
                if (npc != null) npc.linhThach += linhThachDrop;
            }
            return true;
        }

        public static ResourceNode Nearest(Vector3 pos, float maxDist)
        {
            ResourceNode best = null; float bd = maxDist * maxDist;
            foreach (var r in All)
            {
                if (!r.Available) continue;
                float d = (r.transform.position - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = r; }
            }
            return best;
        }
    }
}
