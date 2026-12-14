using UnityEngine;

namespace TuTien
{
    /// <summary>Tìm độ cao mặt đất bằng raycast, bỏ qua collider của nhân vật/linh thú. Dùng được với Terrain.</summary>
    public static class Ground
    {
        const float RayStart = 60f, RayLength = 200f, MaxStep = 1.2f;
        static readonly RaycastHit[] hits = new RaycastHit[24];

        public static bool TryHeight(Vector3 pos, out float height)
        {
            var origin = new Vector3(pos.x, Mathf.Max(pos.y, 0f) + RayStart, pos.z);
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, hits, RayLength, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float reachable = float.MinValue, any = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                if (IsActor(hits[i].collider)) continue;
                float y = hits[i].point.y;
                any = Mathf.Max(any, y);
                if (y <= pos.y + MaxStep) reachable = Mathf.Max(reachable, y);   // không tự leo lên mái/tán cây
            }
            height = reachable > float.MinValue ? reachable : any;
            return height > float.MinValue;
        }

        public static float HeightAt(Vector3 pos, float fallback = 0f)
        {
            float h;
            return TryHeight(pos, out h) ? h : fallback;
        }

        /// <summary>Đặt pos lên mặt đất, giữ khoảng cách offset từ pivot tới chân.</summary>
        public static Vector3 Snap(Vector3 pos, float offset = 0f)
        {
            pos.y = HeightAt(new Vector3(pos.x, pos.y - offset, pos.z)) + offset;
            return pos;
        }

        public static bool IsActor(Collider c)
        {
            return c.GetComponentInParent<CharacterCombat>() != null || c.GetComponentInParent<LinhThuController>() != null;
        }
    }
}
