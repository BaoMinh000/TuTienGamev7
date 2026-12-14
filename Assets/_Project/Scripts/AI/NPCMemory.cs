using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    [Serializable]
    public class MemoryEntry
    {
        public string subjectId;
        public MemoryType type;
        public float emotion;     // -100..+100
        public float clarity = 1f; // 0..1, giảm dần theo thời gian
        public float timestamp;
        public float decayPerSecond = 0.0015f;
    }

    /// <summary>Trí nhớ của NPC: thiện cảm với từng đối tượng, quên dần, lan truyền tin đồn.</summary>
    [Serializable]
    public class NPCMemory
    {
        public const int MaxEntries = 20;
        public List<MemoryEntry> entries = new List<MemoryEntry>();

        public void Remember(string subjectId, MemoryType type, float emotion, float decay = -1f)
        {
            var e = new MemoryEntry { subjectId = subjectId, type = type, emotion = emotion, timestamp = Time.time };
            // Ký ức mạnh (chấn thương) gần như không phai
            e.decayPerSecond = decay >= 0f ? decay : (Mathf.Abs(emotion) >= 40f ? 0.0004f : 0.0015f);
            entries.Add(e);
            if (entries.Count > MaxEntries) DropWeakest();
        }

        void DropWeakest()
        {
            int idx = 0; float weakest = float.MaxValue;
            for (int i = 0; i < entries.Count; i++)
            {
                float w = Mathf.Abs(entries[i].emotion) * entries[i].clarity;
                if (w < weakest) { weakest = w; idx = i; }
            }
            entries.RemoveAt(idx);
        }

        public void Tick(float dt)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                entries[i].clarity -= entries[i].decayPerSecond * dt;
                if (entries[i].clarity <= 0.02f) entries.RemoveAt(i);
            }
        }

        public float GetAffinity(string subjectId)
        {
            float sum = 0f;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].subjectId == subjectId) sum += entries[i].emotion * entries[i].clarity;
            return Mathf.Clamp(sum, -100f, 100f);
        }

        public bool Knows(string subjectId)
        {
            for (int i = 0; i < entries.Count; i++) if (entries[i].subjectId == subjectId) return true;
            return false;
        }

        /// <summary>Chia sẻ tin đồn: sao chép ký ức mạnh sang người khác với độ rõ giảm.</summary>
        public void ShareWith(NPCMemory other, float strength = 0.5f)
        {
            foreach (var e in entries)
            {
                if (Mathf.Abs(e.emotion) < 25f || e.clarity < 0.3f) continue;
                if (other.HasSimilar(e)) continue;
                other.entries.Add(new MemoryEntry
                {
                    subjectId = e.subjectId, type = e.type, emotion = e.emotion * strength, clarity = e.clarity * 0.7f,
                    timestamp = Time.time, decayPerSecond = e.decayPerSecond * 1.5f
                });
                if (other.entries.Count > MaxEntries) other.DropWeakest();
                break; // mỗi lần trò chuyện chỉ truyền một tin
            }
        }

        bool HasSimilar(MemoryEntry e)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].subjectId == e.subjectId && entries[i].type == e.type && Mathf.Abs(entries[i].emotion - e.emotion * 0.5f) < 8f) return true;
            return false;
        }
    }
}
