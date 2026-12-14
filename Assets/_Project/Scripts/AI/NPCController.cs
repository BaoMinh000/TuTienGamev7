using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Thân xác của NPC: di chuyển, nhận thức, trí nhớ. Quyết định hành động nằm ở NPCStateMachine.</summary>
    [RequireComponent(typeof(CharacterCombat))]
    public class NPCController : MonoBehaviour, IMovementSource
    {
        public const string PlayerId = "player";
        public static readonly List<NPCController> All = new List<NPCController>();

        public string npcId;
        public string npcName = "Tu sĩ";
        public string factionId = "";
        public Disciple disciple = new Disciple();
        public NPCMemory memory = new NPCMemory();
        public NPCNeeds needs = new NPCNeeds();
        public Vector3 home;
        public float moveSpeed = 3.4f;
        public bool isHunter;
        public bool hostileToPlayer;
        public long linhThach;
        public bool isSectMember;

        // Cửa hàng: sinh theo (npcId, chu kỳ 3 ngày) nên không cần lưu
        public class ShopEntry { public InventorySlot slot; public long price; public bool sold; }
        public readonly List<ShopEntry> shop = new List<ShopEntry>();
        int shopSeed = int.MinValue;

        public void EnsureShop(int day)
        {
            int seed = npcId.GetHashCode() ^ (day / 3);
            if (seed == shopSeed) return;
            shopSeed = seed; shop.Clear();
            var rng = new System.Random(seed);
            var db = GameDatabase.Instance;
            int tier = Progression != null ? Progression.tierIndex : 0;
            var equips = new List<ItemData>(); var pills = new List<ItemData>(); var gems = new List<ItemData>();
            foreach (var it in db.items)
            {
                if (it.IsEquipment) equips.Add(it);
                else if (it.IsConsumable) pills.Add(it);
                else if (it.IsSocketGem) gems.Add(it);
            }
            shop.Add(MakeEntry(equips[rng.Next(equips.Count)], tier, rng));
            shop.Add(MakeEntry(equips[rng.Next(equips.Count)], tier, rng));
            shop.Add(MakeEntry(pills[rng.Next(pills.Count)], tier, rng));
            shop.Add(MakeEntry(gems[rng.Next(gems.Count)], tier, rng));
            if (rng.NextDouble() < 0.2) foreach (var it in db.items) if (it.IsBook) { shop.Add(MakeEntry(it, tier, rng)); break; }
        }

        ShopEntry MakeEntry(ItemData it, int tier, System.Random rng)
        {
            var slot = ItemRoller.Roll(it, tier, rng);
            if (!it.IsEquipment) slot.count = it.IsConsumable ? 1 + rng.Next(3) : 1;
            long unit = ItemRoller.PriceOf(slot);
            float mood = Mathf.Clamp(1f - AffinityToPlayer / 200f, 0.6f, 1.6f);
            return new ShopEntry { slot = slot, price = (long)(unit * slot.count * 2.2f * mood) };
        }

        public bool Buy(ShopEntry e, Inventory inv, out string msg)
        {
            msg = "";
            if (e.sold) { msg = "Đã bán hết."; return false; }
            if (AffinityToPlayer <= -40f) { msg = "Ta không bán cho ngươi!"; return false; }
            if (inv.linhThach < e.price) { msg = "Không đủ linh thạch."; return false; }
            var item = e.slot.Item;
            if (item.IsEquipment || item.IsBook)
            {
                if (!inv.AddInstance(e.slot)) { msg = "Túi đồ đã đầy."; return false; }
            }
            else if (inv.Add(item, e.slot.count) < e.slot.count) { msg = "Túi đồ đã đầy."; return false; }
            inv.SpendLinhThach(e.price);
            e.sold = true;
            linhThach += e.price;
            memory.Remember(PlayerId, MemoryType.Trade, 2f);
            msg = "Giao dịch vui vẻ.";
            return true;
        }

        public CharacterCombat Combat { get; private set; }
        public CharacterProgression Progression { get; private set; }
        public HealthSystem Health { get; private set; }
        public NPCStateMachine Machine { get; private set; }
        public CharacterCombat target;

        float footOffset;
        float tickAccum;
        bool shown = true;
        public float CurrentSpeed { get; private set; }
        Renderer[] renderers;
        Vector3 moveTarget; bool hasMoveTarget; float stopDist;
        TextMesh label;

        void Awake()
        {
            Combat = GetComponent<CharacterCombat>();
            Progression = GetComponent<CharacterProgression>();
            Health = GetComponent<HealthSystem>();
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            Combat = GetComponent<CharacterCombat>();
            Progression = GetComponent<CharacterProgression>();
            Health = GetComponent<HealthSystem>();
            footOffset = transform.position.y - Ground.HeightAt(transform.position);
            Machine = new NPCStateMachine(this);
            renderers = GetComponentsInChildren<Renderer>();
            Combat.OnReceivedHit += OnHitBy;
            Combat.OnDied += OnDied;
            label = GetComponentInChildren<TextMesh>();
        }

        public float AffinityToPlayer
        {
            get
            {
                float a = memory.GetAffinity(PlayerId);
                if (FactionManager.HasInstance && !string.IsNullOrEmpty(factionId))
                    a += FactionManager.Instance.GetStanding(factionId) * 0.4f;
                return Mathf.Clamp(a, -100f, 100f);
            }
        }

        public bool IsHostileToPlayer
        {
            get { return hostileToPlayer || isHunter || AffinityToPlayer <= -60f; }
        }

        void Update()
        {
            if (Combat == null || !Combat.IsAlive) return;
            float dt = Time.deltaTime;
            var player = PlayerController.Instance;
            float dist = player != null ? Vector3.Distance(Flat(player.transform.position), Flat(transform.position)) : 0f;

            // LOD AI: càng xa người chơi càng cập nhật thưa
            float interval = dist < 30f ? 0f : (dist < 100f ? 0.5f : 2f);
            tickAccum += dt;
            bool visible = dist < 70f;
            if (tickAccum >= interval)
            {
                float step = tickAccum; tickAccum = 0f;
                memory.Tick(step);
                needs.Tick(step, disciple);
                Machine.Tick(step);
                if (!visible) MoveStep(step);
            }
            // NPC nhìn thấy được thì di chuyển mỗi frame để không giật; chỉ phần "suy nghĩ" là thưa
            if (visible) MoveStep(dt);
            if (visible != shown && renderers != null)
            {
                shown = visible;
                for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = visible;
            }
        }

        public void MoveTo(Vector3 p, float stop = 0.5f) { moveTarget = p; hasMoveTarget = true; stopDist = stop; }
        public void StopMoving() { hasMoveTarget = false; }
        public bool IsMoving { get { return hasMoveTarget; } }

        void MoveStep(float dt)
        {
            CurrentSpeed = 0f;
            if (!hasMoveTarget) return;
            Vector3 d = Flat(moveTarget) - Flat(transform.position);
            if (d.magnitude <= stopDist) { hasMoveTarget = false; return; }
            Vector3 dir = d.normalized;
            float speed = moveSpeed * (1f + Combat.Stats.Value(StatType.Toc) * 0.02f);
            transform.position += dir * Mathf.Min(speed * dt, d.magnitude);
            transform.position = Ground.Snap(transform.position, footOffset);
            CurrentSpeed = speed;
            transform.rotation = Quaternion.LookRotation(dir);
        }

        void OnHitBy(CharacterCombat attacker, DamageResult res)
        {
            if (attacker == null || res.dodged) return;
            if (attacker.team == Team.Player)
            {
                memory.Remember(PlayerId, MemoryType.Attacked, -25f);
                hostileToPlayer = true;
                target = attacker;
                if (!string.IsNullOrEmpty(factionId)) FactionManager.Instance.AdjustStanding(factionId, -2f);
            }
            else if (target == null) target = attacker;
        }

        void OnDied(CharacterCombat self, CharacterCombat killer)
        {
            if (label != null) label.text = "(đã chết)";
            if (isSectMember && SectManager.HasInstance) SectManager.Instance.OnMemberDied(this);
            if (!string.IsNullOrEmpty(factionId) && FactionManager.HasInstance) FactionManager.Instance.OnMemberDied(this);
            CurrentSpeed = 0f;
            Destroy(gameObject, 2.5f);
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
