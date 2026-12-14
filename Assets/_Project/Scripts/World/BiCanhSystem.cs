using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Bí Cảnh: phụ bản sinh ngẫu nhiên theo seed. Chuỗi phòng (chiến đấu, kho báu, bẫy, nghỉ ngơi) kết thúc ở phòng Boss.
    /// Có giới hạn thời gian; hoàn thành nhận thưởng.
    /// </summary>
    public class BiCanhSystem : Singleton<BiCanhSystem>
    {
        public static readonly Vector3 Origin = new Vector3(1000f, 0f, 1000f);
        const float Cell = 34f, RoomSize = 22f, CorridorWidth = 6f;

        public Vector3 portalPos = new Vector3(14f, 0f, -14f);
        public float timeLimit = 600f;
        public bool Active { get; private set; }
        public float TimeLeft { get; private set; }
        public int Seed { get; private set; }
        public int RoomCount { get; private set; }
        public bool BossDead { get; private set; }

        Vector3 returnPos;
        GameObject root, exitPortal;
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly List<Rect> walkable = new List<Rect>();

        public bool NearPortal(Vector3 p)
        {
            if (Active) return false;
            Vector3 a = p; a.y = 0;
            return Vector3.Distance(a, portalPos) < 4f;
        }

        public void CreatePortal()
        {
            var g = Fx.Prim(PrimitiveType.Cylinder, new Color(0.6f, 0.3f, 0.9f), new Vector3(portalPos.x, 1.2f, portalPos.z), new Vector3(2.5f, 1.2f, 2.5f));
            g.name = "BiCanhPortal";
            Fx.MakeLabel("Bí Cảnh", null, new Vector3(portalPos.x, 4f, portalPos.z), new Color(0.8f, 0.6f, 1f), 0.25f);
        }

        public bool IsWalkable(Vector3 pos)
        {
            if (!Active) return true;
            for (int i = 0; i < walkable.Count; i++) if (walkable[i].Contains(new Vector2(pos.x, pos.z))) return true;
            return false;
        }

        public void Enter(int seed = 0)
        {
            var player = PlayerController.Instance;
            if (Active || player == null || !player.Combat.IsAlive) return;
            Seed = seed != 0 ? seed : Random.Range(1, int.MaxValue);
            var rng = new System.Random(Seed);
            returnPos = player.transform.position;
            Generate(rng, player.Progression.tierIndex);
            Active = true; BossDead = false; TimeLeft = timeLimit;
            EventBus.Log(string.Format("<color=#c8a0ff>Tiến vào Bí Cảnh (seed {0}, {1} phòng). Hạ Boss trong {2} phút!</color>", Seed, RoomCount, Mathf.RoundToInt(timeLimit / 60f)));
        }

        void Generate(System.Random rng, int playerTier)
        {
            root = new GameObject("BiCanhRoot");
            walkable.Clear(); spawned.Clear();
            var player = PlayerController.Instance;

            // Random walk trên lưới, không lặp ô
            RoomCount = rng.Next(6, 9);
            var cells = new List<Vector2Int> { Vector2Int.zero };
            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            int guard = 0;
            while (cells.Count < RoomCount && guard++ < 500)
            {
                var last = cells[cells.Count - 1];
                var next = last + dirs[rng.Next(dirs.Length)];
                if (!cells.Contains(next)) cells.Add(next);
            }
            RoomCount = cells.Count;

            Color floorA = new Color(0.25f, 0.22f, 0.32f), floorB = new Color(0.32f, 0.27f, 0.2f);
            for (int i = 0; i < cells.Count; i++)
            {
                Vector3 c = Origin + new Vector3(cells[i].x * Cell, 0, cells[i].y * Cell);
                Floor(c, RoomSize, RoomSize, i % 2 == 0 ? floorA : floorB);
                walkable.Add(new Rect(c.x - RoomSize / 2f, c.z - RoomSize / 2f, RoomSize, RoomSize));
                if (i > 0)
                {
                    Vector3 pc = Origin + new Vector3(cells[i - 1].x * Cell, 0, cells[i - 1].y * Cell);
                    Vector3 mid = (c + pc) * 0.5f;
                    bool horizontal = cells[i].y == cells[i - 1].y;
                    float lx = horizontal ? Cell : CorridorWidth, lz = horizontal ? CorridorWidth : Cell;
                    Floor(mid, lx, lz, new Color(0.2f, 0.2f, 0.25f));
                    walkable.Add(new Rect(mid.x - lx / 2f, mid.z - lz / 2f, lx, lz));
                }
            }

            for (int i = 0; i < cells.Count; i++)
            {
                Vector3 c = Origin + new Vector3(cells[i].x * Cell, 0, cells[i].y * Cell);
                if (i == 0) { SpawnRest(c, rng); continue; }
                if (i == cells.Count - 1) { SpawnBoss(c, playerTier); continue; }
                switch (rng.Next(5))
                {
                    case 0: case 1: SpawnCombat(c, rng, playerTier, 3 + rng.Next(3)); break;
                    case 2: SpawnTreasure(c, rng); break;
                    case 3: SpawnTraps(c, rng); SpawnCombat(c, rng, playerTier, 2); break;
                    default: SpawnRest(c, rng); break;
                }
            }
            player.transform.position = new Vector3(Origin.x, 0f, Origin.z);
        }

        void Floor(Vector3 center, float sx, float sz, Color col)
        {
            var f = Fx.Prim(PrimitiveType.Cube, col, new Vector3(center.x, -0.5f, center.z), new Vector3(sx, 1f, sz), root.transform, true);
            f.name = "Floor";
        }

        Vector3 Rand(Vector3 c, System.Random rng, float r = 8f)
        {
            return c + new Vector3((float)(rng.NextDouble() * 2 - 1) * r, 0, (float)(rng.NextDouble() * 2 - 1) * r);
        }

        RegionData TempRegion()
        {
            var r = ScriptableObject.CreateInstance<RegionData>();
            r.monsterName = "Quỷ Ảnh"; r.mau = new Color(0.45f, 0.25f, 0.6f); r.monsterElement = NguHanh.Loi;
            return r;
        }

        void SpawnCombat(Vector3 c, System.Random rng, int playerTier, int count)
        {
            var region = TempRegion();
            for (int i = 0; i < count; i++)
            {
                int tier = Mathf.Clamp(playerTier + rng.Next(0, 2), 0, GameDatabase.Instance.canhGioi.Length - 1);
                var m = CharacterFactory.CreateMonster(region, tier, Rand(c, rng));
                m.GetComponent<EnemyAI>().expReward *= 1.5f;
                spawned.Add(m);
            }
        }

        void SpawnTreasure(Vector3 c, System.Random rng)
        {
            string[] loot = { "linh_thao", "yeu_dan", "tu_khi_dan", "hoi_huyet_dan", "linh_thao" };
            for (int i = 0; i < 2; i++)
            {
                var n = CharacterFactory.CreateResourceNode(Rand(c, rng, 6f), loot[rng.Next(loot.Length)]);
                var rn = n.GetComponent<ResourceNode>();
                rn.amount = 1 + rng.Next(3); rn.linhThachDrop = 40; rn.respawnTime = 99999f;
                CharacterVisual.Tint(n, new Color(1f, 0.85f, 0.2f), 1f);
                n.transform.SetParent(root.transform, true);
            }
        }

        void SpawnTraps(Vector3 c, System.Random rng)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Rand(c, rng, 8f); p.y = 0.03f;
                var t = Fx.Prim(PrimitiveType.Cylinder, new Color(0.9f, 0.2f, 0.2f), p, new Vector3(4f, 0.02f, 4f), root.transform);
                var z = t.AddComponent<ZoneEffect>(); z.heal = false; z.radius = 2f;
            }
        }

        void SpawnRest(Vector3 c, System.Random rng)
        {
            Vector3 p = c; p.y = 0.03f;
            var t = Fx.Prim(PrimitiveType.Cylinder, new Color(0.3f, 0.9f, 0.6f), p, new Vector3(5f, 0.02f, 5f), root.transform);
            var z = t.AddComponent<ZoneEffect>(); z.heal = true; z.radius = 2.5f;
            var n = CharacterFactory.CreateResourceNode(Rand(c, rng, 6f), "linh_thao");
            n.GetComponent<ResourceNode>().respawnTime = 99999f;
            n.transform.SetParent(root.transform, true);
        }

        void SpawnBoss(Vector3 c, int playerTier)
        {
            var region = TempRegion(); region.monsterName = "Quỷ Vương";
            int tier = Mathf.Clamp(playerTier + 2, 0, GameDatabase.Instance.canhGioi.Length - 1);
            var m = CharacterFactory.CreateMonster(region, tier, c);
            m.transform.localScale *= 1.8f;
            var stats = m.GetComponent<CharacterStats>();
            stats.SetBase(StatType.MaxHP, stats.Value(StatType.MaxHP) * 4f);
            stats.SetBase(StatType.Cong, stats.Value(StatType.Cong) * 1.3f);
            m.GetComponent<HealthSystem>().FillAll();
            var ai = m.GetComponent<EnemyAI>();
            ai.expReward *= 6f; ai.aggroRadius = 14f;
            m.GetComponent<CharacterCombat>().OnDied += (self, killer) => OnBossDied(c);
            spawned.Add(m);
        }

        void OnBossDied(Vector3 where)
        {
            BossDead = true;
            exitPortal = Fx.Prim(PrimitiveType.Cylinder, new Color(0.4f, 1f, 0.9f), new Vector3(where.x + 4f, 1.2f, where.z), new Vector3(2.2f, 1.2f, 2.2f), root.transform);
            Fx.MakeLabel("Lối ra", exitPortal.transform, new Vector3(0, 2.5f, 0), Color.white, 0.2f);
            EventBus.Log("<color=#8fffd0>Boss đã bị hạ! Bước vào cổng xanh để rời Bí Cảnh và nhận thưởng.</color>");
        }

        void Update()
        {
            if (!Active) return;
            TimeLeft -= Time.deltaTime;
            var p = PlayerController.Instance;
            if (p == null) return;
            if (TimeLeft <= 0f) { EventBus.Log("Bí Cảnh sụp đổ do hết thời gian!"); Leave(false); return; }
            if (BossDead && exitPortal != null)
            {
                Vector3 a = p.transform.position; a.y = 0; Vector3 b = exitPortal.transform.position; b.y = 0;
                if (Vector3.Distance(a, b) < 2.5f) Leave(true);
            }
        }

        public void Leave(bool completed, bool teleportBack = true)
        {
            if (!Active) return;
            Active = false;
            var p = PlayerController.Instance;
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
            if (root != null) Destroy(root);
            walkable.Clear();
            if (p != null && teleportBack) p.transform.position = returnPos;
            if (completed && p != null)
            {
                var prog = p.Progression;
                long stone = 300L * (1 + prog.tierIndex / 3);
                p.Inventory.AddLinhThach(stone);
                prog.AddExp(prog.ExpRequired * 0.15);
                if (Random.value < 0.3f) p.Inventory.Add(GameDatabase.Instance.GetItem("truc_co_dan"), 1);
                if (Random.value < 0.5f) p.Inventory.Add(GameDatabase.Instance.GetItem("kiem_linh"), 1);
                GameManager.Instance.AddKarma(3f, 0f);
                if (Random.value < 0.25f) p.Inventory.Add(GameDatabase.Instance.GetItem(Random.value < 0.5f ? "bi_tich_loi_de" : "bi_tich_thien_dia"), 1);
                if (Random.value < 0.6f) p.Inventory.Add(GameDatabase.Instance.GetItem("ngoc_kim"), 1);
                EventBus.RaiseBiCanhCleared();
                EventBus.Log(string.Format("<color=#ffd24a>Hoàn thành Bí Cảnh! +{0} linh thạch, +15% tu vi.</color>", stone));
            }
        }
    }
}
