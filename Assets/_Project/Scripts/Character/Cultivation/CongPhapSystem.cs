using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Công pháp đã học và công pháp đang vận hành (tăng tốc tu luyện, chỉ số, kỹ năng đi kèm).</summary>
    public class CongPhapSystem : MonoBehaviour
    {
        public List<string> learned = new List<string>();
        public string activeId = "";
        CharacterProgression prog;
        CharacterStats stats;
        readonly object src = new object();

        public CongPhapData Active { get { return string.IsNullOrEmpty(activeId) ? null : GameDatabase.Instance.GetCongPhap(activeId); } }

        void Awake() { prog = GetComponent<CharacterProgression>(); stats = GetComponent<CharacterStats>(); }

        public bool Has(string id) { return learned.Contains(id); }
        public bool Owns(object source) { return source == src; }

        public bool Learn(string id)
        {
            var cp = GameDatabase.Instance.GetCongPhap(id);
            if (cp == null) return false;
            if (Has(id)) { EventBus.Log("Đã học công pháp này rồi."); return false; }
            if (prog.tierIndex < cp.minTier)
            {
                EventBus.Log("Cảnh giới chưa đủ để lĩnh ngộ " + cp.tenCongPhap + " (cần tầng " + (cp.minTier + 1) + ").");
                return false;
            }
            learned.Add(id);
            EventBus.Log("<color=#ffd24a>Lĩnh ngộ công pháp: " + cp.tenCongPhap + "!</color>");
            if (string.IsNullOrEmpty(activeId) || cp.expBonus > (Active != null ? Active.expBonus : 0f)) Activate(id);
            return true;
        }

        public void Activate(string id)
        {
            if (!Has(id)) return;
            activeId = id;
            Reapply();
            var pc = GetComponent<PlayerController>();
            if (pc != null) pc.InvalidateLoadout();
        }

        public void Reapply()
        {
            if (stats == null) Awake();
            stats.RemoveAllFromSource(src);
            var cp = Active;
            prog.congPhapExpBonus = cp != null ? cp.expBonus : 0f;
            if (cp == null) return;
            foreach (var b in cp.bonuses) stats.AddModifier(b.stat, new StatModifier(b.value, b.mod, src));
            var h = GetComponent<HealthSystem>(); if (h != null) h.RefreshMax();
        }

        public void ResetLearned()
        {
            learned.Clear(); activeId = "";
            Reapply();
            Learn("tho_nap_quyet");
        }
    }
}
