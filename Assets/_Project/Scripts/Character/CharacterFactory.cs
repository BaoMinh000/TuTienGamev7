using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>Dựng nhân vật, quái, linh thú và tài nguyên từ prefab hoặc primitive và gắn đúng thứ tự component.</summary>
    public static class CharacterFactory
    {
        static readonly string[] Ho = { "Lâm", "Trần", "Lý", "Vương", "Triệu", "Tiêu", "Diệp", "Mộ Dung", "Âu Dương", "Hoàng" };
        static readonly string[] Ten = { "Phong", "Vân", "Hạo", "Nguyệt", "Thanh", "Tuyết", "Minh", "Kiếm", "Lăng", "Khải", "Dao", "Ngọc" };

        static NpcPrefabRule[] s_npcRules;
        static GameObject[] s_defaultNpcPrefabs;
        static MonsterPrefabRule[] s_monsterRules;
        static GameObject[] s_defaultMonsterPrefabs;
        static GameObject[] s_linhThuPrefabs;
        static GameObject s_resourceNodePrefab;
        static GameObject[] s_playerPrefabs;
        static PlayerPrefabRule[] s_playerRules;

        public static void ConfigurePrefabs(
            NpcPrefabRule[] npcRules,
            GameObject[] defaultNpcPrefabs,
            MonsterPrefabRule[] monsterRules,
            GameObject[] defaultMonsterPrefabs,
            GameObject[] linhThuPrefabs,
            GameObject resourceNodePrefab,
            GameObject[] playerPrefabs = null,
            PlayerPrefabRule[] playerRules = null)
        {
            s_npcRules = npcRules;
            s_defaultNpcPrefabs = defaultNpcPrefabs;
            s_monsterRules = monsterRules;
            s_defaultMonsterPrefabs = defaultMonsterPrefabs;
            s_linhThuPrefabs = linhThuPrefabs;
            s_resourceNodePrefab = resourceNodePrefab;
            s_playerPrefabs = playerPrefabs;
            s_playerRules = playerRules;
        }

        public static CharacterEntry ResolvePlayerLook(string characterId, Gender gender)
        {
            string genderStr = gender.ToString();

            // 1. Khớp theo playerRules nếu có characterId + gender khớp
            if (s_playerRules != null && s_playerRules.Length > 0 && !string.IsNullOrEmpty(characterId))
            {
                foreach (var rule in s_playerRules)
                {
                    if (rule.prefab == null) continue;
                    bool idMatch = string.Equals(rule.characterId, characterId, StringComparison.OrdinalIgnoreCase);
                    bool genderMatch = string.IsNullOrEmpty(rule.gender) ||
                                       string.Equals(rule.gender, genderStr, StringComparison.OrdinalIgnoreCase);
                    if (idMatch && genderMatch)
                    {
                        var entry = CharacterCatalog.EntryFor(rule.prefab, true, false);
                        entry.id = rule.characterId;
                        entry.gender = gender;
                        return entry;
                    }
                }
            }

            // 2. Nếu characterId khớp tên hoặc id tự sinh của một prefab trong s_playerPrefabs
            if (s_playerPrefabs != null && !string.IsNullOrEmpty(characterId))
            {
                foreach (var p in s_playerPrefabs)
                {
                    if (p == null) continue;
                    bool nameMatch = string.Equals(p.name, characterId, StringComparison.OrdinalIgnoreCase);
                    bool autoIdMatch = string.Equals(p.name + "_player", characterId, StringComparison.OrdinalIgnoreCase) ||
                                       string.Equals(p.name + "_npc", characterId, StringComparison.OrdinalIgnoreCase);
                    if (nameMatch || autoIdMatch)
                    {
                        var entry = CharacterCatalog.EntryFor(p, true, false);
                        entry.id = characterId;
                        return entry;
                    }
                }
            }

            // 3. Tìm trong CharacterCatalog nhưng ưu tiên entry không phải NPC (!e.npc)
            if (CharacterCatalog.Active != null)
            {
                var nonNpc = CharacterCatalog.Active.entries.Find(e =>
                    e != null && e.prefab != null && e.playable && !e.npc && e.id == characterId);
                if (nonNpc != null) return nonNpc;

                var resolved = CharacterCatalog.Active.Resolve(characterId, gender);
                if (resolved != null && !resolved.npc) return resolved;
            }

            // 4. Khớp theo gender trong s_playerRules nếu chưa có characterId cụ thể
            if (s_playerRules != null && s_playerRules.Length > 0)
            {
                foreach (var rule in s_playerRules)
                {
                    if (rule.prefab == null) continue;
                    bool genderMatch = string.IsNullOrEmpty(rule.gender) ||
                                       string.Equals(rule.gender, genderStr, StringComparison.OrdinalIgnoreCase);
                    if (genderMatch)
                    {
                        var entry = CharacterCatalog.EntryFor(rule.prefab, true, false);
                        if (!string.IsNullOrEmpty(rule.characterId)) entry.id = rule.characterId;
                        entry.gender = gender;
                        return entry;
                    }
                }
            }

            // 5. Dự phòng lấy prefab đầu tiên khớp giới tính trong s_playerPrefabs, rồi mới tới prefab đầu tiên
            if (s_playerPrefabs != null)
            {
                foreach (var p in s_playerPrefabs)
                {
                    if (p == null) continue;
                    if (CharacterCatalog.GuessGender(p.name) == gender)
                        return CharacterCatalog.EntryFor(p, true, false);
                }
            }

            var fallback = PickRandom(s_playerPrefabs);
            return fallback != null ? CharacterCatalog.EntryFor(fallback, true, false) : null;
        }

        public static string RandomName(System.Random rng) { return Ho[rng.Next(Ho.Length)] + " " + Ten[rng.Next(Ten.Length)]; }

        static GameObject Body(string name, Color color, Vector3 pos, Vector3 scale, PrimitiveType shape = PrimitiveType.Capsule)
        {
            var go = Fx.Prim(shape, color, pos, scale);
            go.name = name;
            return go;
        }

        static GameObject PickRandom(GameObject[] pool, System.Random rng = null)
        {
            if (pool == null || pool.Length == 0) return null;
            int count = 0;
            for (int i = 0; i < pool.Length; i++)
                if (pool[i] != null) count++;
            if (count == 0) return null;

            int target = rng != null ? rng.Next(count) : UnityEngine.Random.Range(0, count);
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] == null) continue;
                if (target == 0) return pool[i];
                target--;
            }
            return null;
        }

        static GameObject ResolveNpcPrefab(FactionData faction, int tier, bool hunter, System.Random rng)
        {
            string factionId = faction != null ? faction.id : "";
            bool elder = tier >= 10;

            if (s_npcRules != null)
            {
                // Ưu tiên 1: khớp chính xác factionId + điều kiện hunter/elder
                for (int i = 0; i < s_npcRules.Length; i++)
                {
                    var rule = s_npcRules[i];
                    if (rule.factionId == factionId && rule.hunterOnly == hunter && rule.elderOnly == elder)
                    {
                        var chosen = PickRandom(rule.prefabs, rng);
                        if (chosen != null) return chosen;
                    }
                }

                // Ưu tiên 2: khớp factionId (không phân biệt hunter/elder)
                for (int i = 0; i < s_npcRules.Length; i++)
                {
                    var rule = s_npcRules[i];
                    if (rule.factionId == factionId && !rule.hunterOnly && !rule.elderOnly)
                    {
                        var chosen = PickRandom(rule.prefabs, rng);
                        if (chosen != null) return chosen;
                    }
                }
            }

            return null;
        }

        static GameObject ResolveMonsterPrefab(RegionData region)
        {
            if (s_monsterRules != null && region != null)
            {
                // Ưu tiên 1: khớp regionId
                for (int i = 0; i < s_monsterRules.Length; i++)
                {
                    var rule = s_monsterRules[i];
                    if (!string.IsNullOrEmpty(rule.regionId) && rule.regionId == region.id)
                    {
                        var chosen = PickRandom(rule.prefabs);
                        if (chosen != null) return chosen;
                    }
                }

                // Ưu tiên 2: khớp monsterElement
                for (int i = 0; i < s_monsterRules.Length; i++)
                {
                    var rule = s_monsterRules[i];
                    if (string.IsNullOrEmpty(rule.regionId) && rule.matchElement && rule.monsterElement == region.monsterElement)
                    {
                        var chosen = PickRandom(rule.prefabs);
                        if (chosen != null) return chosen;
                    }
                }
            }

            return PickRandom(s_defaultMonsterPrefabs);
        }

        public static GameObject CreatePlayer(Vector3 position, string playerName, LinhCanData linhCan, CharacterEntry look)
        {
            // Object logic pivot ở chân; model là object con nên đổi nhân vật không mất dữ liệu
            var go = new GameObject(string.IsNullOrEmpty(playerName) ? "Player" : playerName);
            go.transform.position = Ground.Snap(position);
            position = go.transform.position;

            if (!go.TryGetComponent<CharacterStats>(out _)) go.AddComponent<CharacterStats>();
            if (!go.TryGetComponent<HealthSystem>(out var hp)) hp = go.AddComponent<HealthSystem>();

            var lc = go.TryGetComponent<CharacterLinhCan>(out var existingLc)
                ? existingLc
                : go.AddComponent<CharacterLinhCan>();

            var prog = go.TryGetComponent<CharacterProgression>(out var existingProg)
                ? existingProg
                : go.AddComponent<CharacterProgression>();

            var congPhap = go.TryGetComponent<CongPhapSystem>(out var existingCp)
                ? existingCp
                : go.AddComponent<CongPhapSystem>();

            var combat = go.TryGetComponent<CharacterCombat>(out var existingCombat)
                ? existingCombat
                : go.AddComponent<CharacterCombat>();
            combat.team = Team.Player;
            combat.displayName = playerName;

            if (!go.TryGetComponent<Inventory>(out _)) go.AddComponent<Inventory>();
            go.AddComponent<CharacterAnimationController>();
            var controller = go.AddComponent<PlayerController>();

            lc.Assign(linhCan);
            prog.Init(GameDatabase.Instance.canhGioi, 0);
            congPhap.ResetLearned();
            hp.FillAll();

            // Vòng hào quang theo linh căn (đặt sát chân, không va chạm vật lý)
            var aura = Fx.Prim(
                PrimitiveType.Cylinder,
                linhCan != null ? linhCan.mau : Color.white,
                position,
                new Vector3(1.8f, 0.02f, 1.8f),
                go.transform
            );
            if (aura != null)
            {
                aura.name = "AuraRing";
                foreach (var col in aura.GetComponentsInChildren<Collider>())
                {
                    UnityEngine.Object.Destroy(col);
                }
                aura.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                aura.transform.localRotation = Quaternion.identity;
            }

            Fx.MakeLabel(playerName, go.transform, new Vector3(0, 2.15f, 0), Color.white);
            controller.SetAppearance(look);

            return go;
        }

        /// <summary>Chọn ngoại hình NPC: quy tắc trong scene, rồi danh mục, cuối cùng là capsule. Cùng tên thì cùng ngoại hình.</summary>
        static void DressNpc(GameObject go, CharacterAnimationController anim, string name, FactionData faction, int tier, bool hunter, System.Random rng)
        {
            Color col = faction != null ? faction.mau : new Color(0.75f, 0.75f, 0.75f);
            if (hunter) col = Color.Lerp(col, Color.black, 0.55f);

            var lookRng = new System.Random(StableHash(name));
            var prefab = ResolveNpcPrefab(faction, tier, hunter, lookRng);
            var entry = prefab == null && CharacterCatalog.Active != null ? CharacterCatalog.Active.PickNpc(StableHash(name)) : null;
            if (entry != null) prefab = entry.prefab;
            if (prefab == null) prefab = PickRandom(s_defaultNpcPrefabs, lookRng);

            if (prefab == null)
            {
                var body = Body("Model", col, go.transform.position + Vector3.up, Vector3.one);
                body.transform.SetParent(go.transform, true);
                anim.Bind(null, Gender.Nam);
                return;
            }
            var gender = entry != null ? entry.gender : CharacterCatalog.GuessGender(prefab.name);
            var model = CharacterVisual.Attach(go, prefab, entry != null ? entry.targetHeight : 1.8f, entry != null ? entry.yawOffset : 0f);
            anim.Bind(model, gender, entry != null ? entry.animatorOverride : null);

            // Áo màu môn phái; trưởng lão ngả vàng để dễ nhận ra
            if (faction != null || hunter) CharacterVisual.Tint(model, col, hunter ? 0.85f : 0.55f);
            if (tier >= 10 && !hunter) CharacterVisual.Tint(model, Color.Lerp(col, new Color(1f, 0.8f, 0.3f), 0.6f), 0.8f);
        }

        static int StableHash(string s)
        {
            unchecked { int h = 23; foreach (var ch in s) h = h * 31 + ch; return h; }
        }

        public static GameObject CreateNpc(string name, FactionData faction, Vector3 home, int tier, System.Random rng, bool hunter = false)
        {
            bool elder = tier >= 10;

            var go = new GameObject(name);
            go.transform.position = Ground.Snap(new Vector3(home.x, 0f, home.z));
            var anim = go.AddComponent<CharacterAnimationController>();
            DressNpc(go, anim, name, faction, tier, hunter, rng);
            if (elder) go.transform.localScale *= 1.15f;

            if (!go.TryGetComponent<CharacterStats>(out _)) go.AddComponent<CharacterStats>();
            if (!go.TryGetComponent<HealthSystem>(out var hp)) hp = go.AddComponent<HealthSystem>();

            var lc = go.TryGetComponent<CharacterLinhCan>(out var existingLc)
                ? existingLc
                : go.AddComponent<CharacterLinhCan>();

            var prog = go.TryGetComponent<CharacterProgression>(out var existingProg)
                ? existingProg
                : go.AddComponent<CharacterProgression>();

            var combat = go.TryGetComponent<CharacterCombat>(out var existingCombat)
                ? existingCombat
                : go.AddComponent<CharacterCombat>();
            combat.team = Team.Npc;
            combat.displayName = name;
            combat.factionId = faction != null ? faction.id : "";

            var npc = go.TryGetComponent<NPCController>(out var existingNpc)
                ? existingNpc
                : go.AddComponent<NPCController>();
            npc.npcId = System.Guid.NewGuid().ToString("N").Substring(0, 8);
            npc.npcName = name;
            npc.factionId = faction != null ? faction.id : "";
            npc.home = new Vector3(home.x, 0, home.z);
            npc.isHunter = hunter;
            npc.disciple = Disciple.Random(rng);

            var roll = LinhCanRoller.Roll(GameDatabase.Instance.linhCan, rng);
            lc.Assign(roll);
            prog.Init(GameDatabase.Instance.canhGioi, tier);
            prog.exp = rng.NextDouble() * prog.Current.expYeuCau * 0.6;
            prog.expBonusPercent = npc.disciple.TalentExpBonus;
            prog.baseExpPerSecond = 3f;
            hp.FillAll();

            npc.needs.tuLuyen = (float)rng.NextDouble();
            npc.needs.taiNguyen = (float)rng.NextDouble() * 0.5f;

            Fx.MakeLabel(name + "\n" + prog.Current.TenDayDu, go.transform, new Vector3(0, 2.15f, 0), hunter ? Color.red : (elder ? new Color(1f, 0.85f, 0.3f) : Color.white), 0.09f);

            // gươm trên lưng
            var sword = Fx.Prim(PrimitiveType.Cube, new Color(0.8f, 0.85f, 0.9f), go.transform.position + new Vector3(0.2f, 1.15f, -0.25f), new Vector3(0.08f, 1.1f, 0.05f), go.transform);
            sword.transform.localRotation = Quaternion.Euler(0, 0, 20f);

            if (faction != null) FactionManager.Instance.Register(npc);
            return go;
        }

        public static GameObject CreateMonster(RegionData region, int tier, Vector3 pos)
        {
            var chain = GameDatabase.Instance.canhGioi;
            var c = chain[Mathf.Clamp(tier, 0, chain.Length - 1)];
            float s = 0.9f + tier * 0.05f;
            Color col = Color.Lerp(region.mau, Color.black, 0.35f);

            var monsterPrefab = ResolveMonsterPrefab(region);
            GameObject go, model = null;
            string monsterName = region.monsterName + " " + (tier + 1);
            if (monsterPrefab != null)
            {
                go = new GameObject(monsterName);
                go.transform.position = Ground.Snap(new Vector3(pos.x, 0f, pos.z));
                model = CharacterVisual.Attach(go, monsterPrefab);
                go.transform.localScale *= s;
            }
            else
            {
                var ground = Ground.Snap(new Vector3(pos.x, 0f, pos.z));
                go = Body(monsterName, col, ground + Vector3.up * s * 0.5f, new Vector3(s, s, s), PrimitiveType.Sphere);
            }
            var anim = go.AddComponent<CharacterAnimationController>();
            anim.Bind(model, Gender.Nam);

            var stats = go.TryGetComponent<CharacterStats>(out var existingStats)
                ? existingStats
                : go.AddComponent<CharacterStats>();
            var hp = go.TryGetComponent<HealthSystem>(out var existingHp)
                ? existingHp
                : go.AddComponent<HealthSystem>();
            var combat = go.TryGetComponent<CharacterCombat>(out var existingCombat)
                ? existingCombat
                : go.AddComponent<CharacterCombat>();

            combat.team = Team.Monster;
            combat.displayName = region.monsterName + " " + CanhGioiNames.Dai(c.daiCanhGioi) + " " + c.danhHieu;
            combat.monsterElement = region.monsterElement;
            combat.basicInterval = 1.4f;

            stats.SetBase(StatType.MaxHP, 40f + c.bonusHP * 0.5f);
            stats.SetBase(StatType.Cong, 3f + c.bonusCong * 0.6f);
            stats.SetBase(StatType.Thu, c.bonusCong * 0.15f);
            stats.SetBase(StatType.NeTranh, 0.03f);
            hp.FillAll();

            var ai = go.TryGetComponent<EnemyAI>(out var existingAi)
                ? existingAi
                : go.AddComponent<EnemyAI>();
            ai.tier = tier;
            ai.expReward = c.expYeuCau * 0.03f + 5f;
            ai.linhThachReward = 3 + tier * 3;
            ai.moveSpeed = 3f + Mathf.Min(tier, 10) * 0.1f;

            if (monsterPrefab == null)
            {
                // mắt để nhìn ra hướng cho primitive
                Fx.Prim(PrimitiveType.Sphere, Color.white, go.transform.position + go.transform.forward * s * 0.4f + Vector3.up * s * 0.15f, Vector3.one * 0.25f * s, go.transform);
            }
            Fx.MakeLabel(combat.displayName, go.transform, new Vector3(0, 1.3f, 0), new Color(1f, 0.6f, 0.6f), 0.09f);
            return go;
        }

        public static GameObject CreateLinhThu(LinhThuData d, Vector3 pos)
        {
            var prefab = PickRandom(s_linhThuPrefabs);
            GameObject go;
            if (prefab != null)
            {
                go = UnityEngine.Object.Instantiate(prefab, Ground.Snap(new Vector3(pos.x, 0f, pos.z)), Quaternion.identity);
                go.name = d.tenLinhThu;
            }
            else
            {
                go = Body(d.tenLinhThu, d.mau, Ground.Snap(new Vector3(pos.x, 0f, pos.z)) + Vector3.up * d.kichThuoc.y * (d.hinhDang == PrimitiveType.Capsule ? 1f : 0.5f), d.kichThuoc, d.hinhDang);
            }

            var c = go.TryGetComponent<LinhThuController>(out var existingC)
                ? existingC
                : go.AddComponent<LinhThuController>();
            c.Setup(d, go.transform.position);
            Fx.MakeLabel(d.tenLinhThu, go.transform, new Vector3(0, 1.4f, 0), new Color(0.6f, 1f, 0.9f), 0.08f);
            return go;
        }

        public static GameObject CreateResourceNode(Vector3 pos, string itemId)
        {
            GameObject go;
            if (s_resourceNodePrefab != null)
            {
                go = UnityEngine.Object.Instantiate(s_resourceNodePrefab, Ground.Snap(new Vector3(pos.x, 0f, pos.z)), Quaternion.identity);
                go.name = "LinhThao";
            }
            else
            {
                go = Body("LinhThao", new Color(0.3f, 0.95f, 0.45f), Ground.Snap(new Vector3(pos.x, 0f, pos.z)) + Vector3.up * 0.4f, new Vector3(0.6f, 0.8f, 0.6f), PrimitiveType.Cylinder);
            }

            var n = go.TryGetComponent<ResourceNode>(out var existingN)
                ? existingN
                : go.AddComponent<ResourceNode>();
            n.itemId = itemId;
            return go;
        }
    }
}