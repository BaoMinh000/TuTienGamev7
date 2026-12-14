using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>Các nhu cầu 0..1 tăng dần theo thời gian, thúc đẩy NPC chọn hành động.</summary>
    [Serializable]
    public class NPCNeeds
    {
        public float tuLuyen = 0.5f;
        public float taiNguyen = 0.2f;
        public float anToan = 0f;
        public float xaHoi = 0.2f;
        public float danhVong = 0.1f;

        public void Tick(float dt, Disciple d)
        {
            float mul = d != null && d.Has("Hiếu học") ? 1.4f : 1f;
            tuLuyen = Mathf.Clamp01(tuLuyen + 0.012f * dt * mul);
            taiNguyen = Mathf.Clamp01(taiNguyen + (d != null && d.Has("Tham lam") ? 0.012f : 0.006f) * dt);
            xaHoi = Mathf.Clamp01(xaHoi + 0.005f * dt);
            danhVong = Mathf.Clamp01(danhVong + (d != null && d.Has("Kiêu ngạo") ? 0.006f : 0.002f) * dt);
        }
    }
}
