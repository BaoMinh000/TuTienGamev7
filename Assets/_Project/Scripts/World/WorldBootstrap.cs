using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    [Serializable]
    public struct PlayerPrefabRule
    {
        [Tooltip("ID nhân vật / model (để trống nếu áp dụng chung theo giới tính hoặc làm mặc định)")]
        public string characterId;
        [Tooltip("Giới tính áp dụng (để trống nếu áp dụng mọi giới tính)")]
        public string gender;
        public GameObject prefab;
    }

    [Serializable]
    public struct NpcPrefabRule
    {
        [Tooltip("ID môn phái (để trống nếu áp dụng cho NPC tự do / chung)")]
        public string factionId;
        [Tooltip("Chỉ áp dụng cho Hunter (isHunter == true)")]
        public bool hunterOnly;
        [Tooltip("Chỉ áp dụng cho Trưởng lão (tier >= 10)")]
        public bool elderOnly;
        public GameObject[] prefabs;
    }

    [Serializable]
    public struct MonsterPrefabRule
    {
        [Tooltip("ID vùng (vd: trung_chau), ưu tiên cao hơn monsterElement")]
        public string regionId;
        [Tooltip("Ngũ hành quái của vùng (dùng khi không khớp regionId)")]
        public NguHanh monsterElement;
        public bool matchElement;
        public GameObject[] prefabs;
    }

    /// <summary>
    /// Điểm khởi động duy nhất của scene: dựng singleton, thế giới, NPC, quái, người chơi, camera và HUD.
    /// Scene chỉ cần 1 object gắn script này (Tu Tien > Build Prototype Scene sẽ làm giúp).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class WorldBootstrap : MonoBehaviour
    {
        public static WorldBootstrap Instance;

        //[Header("Prefab")]
        [Tooltip("Quy tắc chọn prefab Player theo characterId / giới tính (tùy chọn)")]
        [SerializeField] private PlayerPrefabRule[] playerRules;

        [Tooltip("Danh sách nhiều prefab Player")]
        [SerializeField] private GameObject[] playerPrefabs;

        [Tooltip("Quy tắc chọn prefab NPC theo môn phái / Hunter / Trưởng lão")]
        [SerializeField] private NpcPrefabRule[] npcRules;

        [Tooltip("Danh sách prefab NPC dự phòng chung")]
        [SerializeField] private GameObject[] defaultNpcPrefabs;

        [Tooltip("Quy tắc chọn prefab Monster theo vùng hoặc ngũ hành")]
        [SerializeField] private MonsterPrefabRule[] monsterRules;

        [Tooltip("Danh sách prefab Monster dự phòng chung")]
        [SerializeField] private GameObject[] defaultMonsterPrefabs;

        [Tooltip("Danh sách prefab Linh Thú (nếu để trống sẽ dùng primitive)")]
        [SerializeField] private GameObject[] linhThuPrefabs;

        [Tooltip("Prefab Resource Node (nếu để trống sẽ dùng primitive)")]
        [SerializeField] private GameObject resourceNodePrefab;

        [Header("Thông số")]
        public int npcPerFaction = 6;
        public int tanTuCount = 6;
        public bool autoLoadSave = true;
        public int seed = 0;
        [Tooltip("Hiện màn hình tạo nhân vật khi chơi mới. Tắt = dùng nhân vật mặc định (model đầu tiên của catalog), vẫn đổi được ở Túi đồ.")]
        public bool showCharacterCreation = true;

        System.Random rng;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;
            EventBus.ClearAll();
            NPCController.All.Clear();
            EnemyAI.All.Clear();
            ResourceNode.All.Clear();
            GameDatabase.ResetCache();
            rng = seed != 0 ? new System.Random(seed) : new System.Random();

            var combinedPlayerPrefabs = BuildPlayerPrefabList();
            CharacterCatalog.LoadOrBuild(combinedPlayerPrefabs, defaultNpcPrefabs);
            PlayerController.InputLocked = false;
            Time.timeScale = 1f;
            CharacterFactory.ConfigurePrefabs(
                npcRules,
                defaultNpcPrefabs,
                monsterRules,
                defaultMonsterPrefabs,
                linhThuPrefabs,
                resourceNodePrefab,
                combinedPlayerPrefabs,
                playerRules
            );

            var gm = GameManager.Instance;
            var tm = TimeManager.Instance;
            FactionManager.Instance.Init();
            TerritoryManager.Instance.Init();
            RegionManager.Instance.Init();
            var qm = QuestManager.Instance;
            var tmm = TamMaSystem.Instance;
            var cm = CausalityManager.Instance;
            var sm = SectManager.Instance;
            var tk = ThienKiepSystem.Instance;

            BiCanhSystem.Instance.CreatePortal();
            EnsureGround();
            EnsureLight();
            BuildRegions();
            TerritoryManager.Instance.RefreshVisuals();
            SpawnNpcs();
            var player = SpawnPlayer();
            SetupCamera(player);
            new GameObject("HUD").AddComponent<HUD>();

            if (autoLoadSave && SaveSystem.HasSave) SaveSystem.Load();
            // HUD chỉ mở màn tạo nhân vật khi chưa tạo; đánh dấu đã tạo để bỏ qua (sau khi nạp save vì Load thay GameState)
            if (!showCharacterCreation) gm.state.characterCreated = true;
            EventBus.Log("Chào mừng đến Thiên Hải. Linh căn của ngươi: " + player.GetComponent<CharacterLinhCan>().data.tenLinhCan);
        }

        GameObject[] BuildPlayerPrefabList()
        {
            var list = new List<GameObject>();
            if (playerPrefabs != null)
                foreach (var p in playerPrefabs)
                    if (p != null && !list.Contains(p)) list.Add(p);

            if (playerRules != null)
                foreach (var r in playerRules)
                    if (r.prefab != null && !list.Contains(r.prefab)) list.Add(r.prefab);

            return list.ToArray();
        }

        void EnsureGround()
        {
            // Có sẵn đất (object Ground, Terrain...) thì không tạo thêm
            float h;
            if (GameObject.Find("Ground") != null || Ground.TryHeight(Vector3.zero, out h)) return;
            var g = Fx.Prim(PrimitiveType.Cube, new Color(0.35f, 0.5f, 0.3f), new Vector3(0, -0.5f, 0), new Vector3(400, 1, 400), null, true);
            g.name = "Ground";
        }

        void EnsureLight()
        {
            if (FindAnyObjectByType<Light>() != null) return;
            var go = new GameObject("Sun");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.1f;
            go.transform.rotation = Quaternion.Euler(50, -30, 0);
        }

        void BuildRegions()
        {
            var db = GameDatabase.Instance;
            foreach (var r in db.regions)
            {
                var disc = Fx.Prim(PrimitiveType.Cylinder, r.mau, new Vector3(r.center.x, 0.02f, r.center.z), new Vector3(r.radius * 2f, 0.02f, r.radius * 2f));
                disc.name = "Region_" + r.id;
                Fx.MakeLabel(r.tenVung, null, new Vector3(r.center.x, 8f, r.center.z), Color.white, 0.5f);
                var sp = new GameObject("Spawner_" + r.id).AddComponent<MonsterSpawner>();
                sp.Init(r);
                for (int i = 0; i < 8; i++)
                {
                    Vector2 p = UnityEngine.Random.insideUnitCircle * r.radius * 0.9f;
                    CharacterFactory.CreateResourceNode(r.center + new Vector3(p.x, 0, p.y), "linh_thao");
                }
            }
            // Linh thú hoang dã quanh Trung Châu
            foreach (var d in db.linhThu)
            {
                Vector2 p = UnityEngine.Random.insideUnitCircle * 25f;
                CharacterFactory.CreateLinhThu(d, new Vector3(p.x, 0, p.y));
            }
        }

        void SpawnNpcs()
        {
            var db = GameDatabase.Instance;
            foreach (var f in db.factions)
            {
                for (int i = 0; i < npcPerFaction; i++)
                {
                    int tier = i == 0 ? UnityEngine.Random.Range(10, 13) : UnityEngine.Random.Range(0, 9);
                    SpawnFactionNpc(f, tier);
                }
            }
            var trung = db.GetRegion("trung_chau");
            for (int i = 0; i < tanTuCount; i++)
            {
                Vector2 p = UnityEngine.Random.insideUnitCircle * 25f;
                CharacterFactory.CreateNpc(CharacterFactory.RandomName(rng), null, trung.center + new Vector3(p.x, 0, p.y), UnityEngine.Random.Range(0, 7), rng);
            }
        }

        public static GameObject SpawnFactionNpc(FactionData f, int tier)
        {
            var owned = TerritoryManager.HasInstance ? TerritoryManager.Instance.RegionsOwnedBy(f.id) : null;
            string rid = owned != null && owned.Count > 0 ? owned[UnityEngine.Random.Range(0, owned.Count)] : f.homeRegionId;
            var r = GameDatabase.Instance.GetRegion(rid);
            Vector3 c = r != null ? r.center : Vector3.zero;
            Vector2 p = UnityEngine.Random.insideUnitCircle * 12f;
            var npcRng = new System.Random();
            return CharacterFactory.CreateNpc(CharacterFactory.RandomName(npcRng), f, c + new Vector3(p.x, 0, p.y), tier, npcRng);
        }

        GameObject SpawnPlayer()
        {
            var db = GameDatabase.Instance;
            var lc = LinhCanRoller.Roll(db.linhCan, rng);
            var state = GameManager.Instance.state;
            var look = CharacterFactory.ResolvePlayerLook(state.characterId, state.gender);
            var go = CharacterFactory.CreatePlayer(new Vector3(0, 0, 5), state.playerName, lc, look);
            var inv = go.GetComponent<Inventory>();
            inv.Add(db.GetItem("kiem_sat"), 1);
            inv.Equip(0);
            inv.Add(db.GetItem("hoi_huyet_dan"), 3);
            inv.Add(db.GetItem("tu_khi_dan"), 1);
            inv.Add(db.GetItem("linh_thao"), 2);
            return go;
        }

        void SetupCamera(GameObject player)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var c = new GameObject("Main Camera");
                c.tag = "MainCamera";
                cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.9f);
            cam.farClipPlane = 400f;
            var tp = cam.GetComponent<ThirdPersonCamera>();
            if (tp == null) tp = cam.gameObject.AddComponent<ThirdPersonCamera>();
            tp.target = player.transform;
        }
    }
}