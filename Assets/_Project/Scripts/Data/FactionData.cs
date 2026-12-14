using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    [Serializable]
    public struct RelationEntry { public string factionId; public int value; }

    [CreateAssetMenu(menuName = "TuTien/Faction", fileName = "Faction")]
    public class FactionData : ScriptableObject
    {
        public string id;
        public string tenPhai;
        public FactionAlignment alignment;
        public NguHanh nguHanhChuDao;
        public Color mau = Color.white;
        public string congPhapTranPhai;
        public string homeRegionId;
        public List<RelationEntry> quanHeBanDau = new List<RelationEntry>();
    }
}
