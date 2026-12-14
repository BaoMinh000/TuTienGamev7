using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Linh thú: hoang dã (khế ước được) hoặc đồng hành theo vai trò. Có cấp độ, độ vui (đói), tiến hóa Phàm → Linh → Tiên.
    /// </summary>
    public class LinhThuController : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<LinhThuController> All = new System.Collections.Generic.List<LinhThuController>();
        /// <summary>Độ cao người cưỡi được nâng lên.</summary>
        public float RideHeight { get; private set; }
        public LinhThuData data;
        public PlayerController owner;
        public bool mounted;
        public int level = 1;
        public float exp;
        public int stage;            // 0 Phàm, 1 Linh, 2 Tiên (tiến hóa)
        public float happiness = 70f; // 0..100

        public bool Tamed { get { return owner != null; } }
        float footOffset, wanderTimer, actionTimer, lastEff = -1f, baseScale = 1f;
        Vector3 wanderTarget, home;
        readonly object statSource = new object();
        float appliedExpBonus;
        TextMesh label;

        static readonly string[] StageNames = { "Phàm", "Linh", "Tiên" };
        public string StageName { get { return StageNames[Mathf.Clamp(stage, 0, 2)]; } }
        public string DisplayName { get { return data.tenLinhThu + (stage > 0 ? " [" + StageName + "]" : ""); } }
        public float EffMult { get { return happiness > 30f ? 1f : 0.5f; } }
        public int NextEvolveLevel { get { return 10 * (stage + 1); } }
        public int EvolveCost { get { return 3 * (stage + 1); } }
        public bool CanEvolve { get { return stage < 2 && level >= NextEvolveLevel; } }

        void OnEnable() { All.Add(this); EventBus.OnKilled += OnKilled; }
        void OnDisable() { All.Remove(this); EventBus.OnKilled -= OnKilled; }
        public bool Owns(object source) { return source == statSource; }

        public void Setup(LinhThuData d, Vector3 pos)
        {
            data = d; home = pos;
            footOffset = pos.y - Ground.HeightAt(pos);
            Bounds b;
            RideHeight = CharacterVisual.TryBounds(gameObject, out b) ? Mathf.Clamp((b.max.y - pos.y + footOffset) * 0.6f, 0.3f, 1.5f) : 0.6f;
            baseScale = transform.localScale.x > 0 ? 1f : 1f;
            label = GetComponentInChildren<TextMesh>();
        }

        void OnKilled(CharacterCombat victim, CharacterCombat killer)
        {
            if (owner == null || killer == null || killer.team != Team.Player || victim.team != Team.Monster) return;
            AddExp(8f + data.ngoTinh * 2f);
        }

        public void AddExp(float v)
        {
            exp += v * (1f + data.ngoTinh * 0.1f);
            bool leveled = false;
            while (exp >= level * 40f) { exp -= level * 40f; level++; leveled = true; }
            if (leveled)
            {
                EventBus.Log(DisplayName + " lên cấp " + level + (CanEvolve ? " — có thể tiến hóa!" : "."));
                ApplyStats();
            }
        }

        public bool Feed(Inventory inv)
        {
            if (owner == null) return false;
            if (inv.Remove("yeu_dan", 1)) { happiness = Mathf.Min(100f, happiness + 50f); AddExp(20f); EventBus.Log(DisplayName + " ăn Yêu Đan, rất vui!"); }
            else if (inv.Remove("linh_thao", 1)) { happiness = Mathf.Min(100f, happiness + 30f); EventBus.Log(DisplayName + " ăn Linh Thảo."); }
            else { EventBus.Log("Không có Yêu Đan hay Linh Thảo để cho ăn."); return false; }
            ApplyStats();
            return true;
        }

        public bool Evolve(Inventory inv)
        {
            if (owner == null) return false;
            if (!CanEvolve) { EventBus.Log("Chưa đủ điều kiện tiến hóa (cần cấp " + NextEvolveLevel + ")."); return false; }
            if (inv.CountOf("yeu_dan") < EvolveCost) { EventBus.Log("Cần " + EvolveCost + " Yêu Đan để tiến hóa."); return false; }
            inv.Remove("yeu_dan", EvolveCost);
            stage++;
            transform.localScale *= 1.15f;
            happiness = 100f;
            ApplyStats();
            if (label != null) label.text = DisplayName;
            EventBus.Log("<color=#ffd24a>" + data.tenLinhThu + " tiến hóa thành cảnh giới " + StageName + " Thú!</color>");
            return true;
        }

        public static LinhThuController FindWildNear(Vector3 pos, float r)
        {
            LinhThuController best = null; float bd = r * r;
            foreach (var l in All)
            {
                if (l.Tamed) continue;
                float d = (l.transform.position - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = l; }
            }
            return best;
        }

        public bool TryTame(PlayerController p)
        {
            if (Tamed) return false;
            if (!p.Combat.Health.UseLinhLuc(30f)) { EventBus.Log("Không đủ linh lực để khế ước."); return false; }
            float chance = Mathf.Clamp(0.8f - data.ngoTinh * 0.08f + p.Combat.Stats.Value(StatType.MayMan) * 0.002f, 0.15f, 0.9f);
            if (Random.value > chance) { EventBus.Log(data.tenLinhThu + " từ chối khế ước."); return false; }
            p.SetPet(this);
            EventBus.Log("Khế ước thành công: <b>" + DisplayName + "</b>!");
            return true;
        }

        public void Bind(PlayerController p)
        {
            owner = p;
            ApplyStats();
        }

        /// <summary>Tính lại chỉ số cộng cho chủ nhân theo vai trò, cấp, giai đoạn tiến hóa và độ vui.</summary>
        void ApplyStats()
        {
            if (owner == null) return;
            var stats = owner.Combat.Stats;
            stats.RemoveAllFromSource(statSource);
            owner.Progression.expBonusPercent -= appliedExpBonus; appliedExpBonus = 0f;
            float f = (1f + 0.5f * stage) * (1f + (level - 1) * 0.05f) * EffMult;
            lastEff = EffMult;
            switch (data.vaiTro)
            {
                case LinhThuRole.ChienDau:
                    stats.AddModifier(StatType.Cong, new StatModifier(data.ngoTinh * 5f * f, ModifierType.Flat, statSource)); break;
                case LinhThuRole.PhongThu:
                    stats.AddModifier(StatType.Thu, new StatModifier(data.ngoTinh * 3f * f, ModifierType.Flat, statSource));
                    stats.AddModifier(StatType.MaxHP, new StatModifier(data.hp * 0.3f * f, ModifierType.Flat, statSource)); break;
                case LinhThuRole.HoTro:
                    appliedExpBonus = 0.02f * data.ngoTinh * f; owner.Progression.expBonusPercent += appliedExpBonus; break;
            }
            owner.Combat.Health.RefreshMax();
        }

        public void Unbind()
        {
            if (owner == null) return;
            owner.Combat.Stats.RemoveAllFromSource(statSource);
            owner.Progression.expBonusPercent -= appliedExpBonus; appliedExpBonus = 0f;
            mounted = false; owner = null; home = transform.position;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (owner == null) { Wander(dt); return; }
            happiness = Mathf.Max(0f, happiness - dt * 0.05f);
            if (!Mathf.Approximately(lastEff, EffMult)) ApplyStats();
            if (mounted)
            {
                transform.position = Ground.Snap(owner.transform.position, footOffset);
                transform.rotation = owner.transform.rotation;
                return;
            }
            Vector3 target = owner.transform.position - owner.transform.forward * 2f + owner.transform.right * 1.2f;
            target = Ground.Snap(target, footOffset);
            float dist = Vector3.Distance(transform.position, target);
            if (dist > 40f) transform.position = target;
            else if (dist > 0.8f)
            {
                Vector3 dir = (target - transform.position); dir.y = 0;
                float spd = dist > 5f ? data.tocDoChay : data.tocDoDi;
                transform.position += dir.normalized * spd * dt;
                transform.rotation = Quaternion.LookRotation(dir.normalized);
            }
            transform.position = Ground.Snap(transform.position, footOffset);
            RoleBehaviour(dt);
        }

        void RoleBehaviour(float dt)
        {
            actionTimer -= dt;
            if (actionTimer > 0f) return;
            if (data.vaiTro == LinhThuRole.ChienDau)
            {
                actionTimer = 1.4f;
                EnemyAI best = null; float bd = 36f;
                foreach (var e in EnemyAI.All)
                {
                    if (e.Combat == null || !e.Combat.IsAlive) continue;
                    float d = (e.transform.position - transform.position).sqrMagnitude;
                    if (d < bd) { bd = d; best = e; }
                }
                if (best != null)
                {
                    float mult = (0.4f + data.ngoTinh * 0.1f) * (1f + 0.5f * stage) * EffMult;
                    var b = best;
                    Projectile.Launch(transform.position, b.transform, data.mau, () => { if (b != null && b.Combat.IsAlive) b.Combat.ReceiveHit(owner.Combat, mult, data.element); }, 20f, 0.25f);
                }
            }
            else if (data.vaiTro == LinhThuRole.HoTro)
            {
                actionTimer = 5f;
                var n = ResourceNode.Nearest(owner.transform.position, 8f);
                if (n != null) n.Harvest(owner.Combat);
            }
        }

        void Wander(float dt)
        {
            wanderTimer -= dt;
            if (wanderTimer <= 0f)
            {
                wanderTimer = Random.Range(3f, 6f);
                Vector2 r = Random.insideUnitCircle * 5f;
                wanderTarget = home + new Vector3(r.x, 0, r.y);
            }
            Vector3 d = wanderTarget - transform.position; d.y = 0;
            if (d.magnitude > 0.4f)
            {
                transform.position += d.normalized * data.tocDoDi * dt;
                transform.rotation = Quaternion.LookRotation(d.normalized);
            }
            transform.position = Ground.Snap(transform.position, footOffset);
        }
    }
}
