using UnityEngine;

namespace TuTien
{
    public class PlayerController : MonoBehaviour, IMovementSource
    {
        CharacterAnimationController animCtrl;

        [Header("Jump & Gravity")]
        [SerializeField] private KeyCode jumpKey = KeyCode.V;
        [SerializeField] private float jumpForce = 6.5f;
        [SerializeField] private float gravity = 18f;

        private float verticalVelocity, airHeight, mountLift;
        private bool isGrounded = true;
        bool attackRequested;
        float nextScan;
        GameObject model;

        public float CurrentSpeed { get; private set; }
        public CharacterEntry Look { get; private set; }
        /// <summary>UI (tạo nhân vật, ô nhập chữ) bật cờ này để phím không điều khiển nhân vật.</summary>
        public static bool InputLocked;

        public static PlayerController Instance { get; private set; }
        public static Vector2 StickInput;          // do HUD ghi vào (joystick ảo)
        public static bool AttackHeld;              // do HUD ghi vào

        public CharacterCombat Combat { get; private set; }
        public CharacterProgression Progression { get; private set; }
        public Inventory Inventory { get; private set; }
        public LinhThuController Pet { get; private set; }
        public CharacterCombat CurrentTarget { get; private set; }
        public CongPhapSystem CongPhap { get; private set; }
        public SkillData[] Loadout { get; private set; }

        public float baseSpeed = 5.5f;
        public bool Mounted { get { return Pet != null && Pet.mounted; } }
        float zoneTimer, pickupTimer;
        string loadoutKey = "";

        void Awake()
        {
            Instance = this;
            Combat = GetComponent<CharacterCombat>();
            Progression = GetComponent<CharacterProgression>();
            Inventory = GetComponent<Inventory>();
            CongPhap = GetComponent<CongPhapSystem>();

            animCtrl = GetComponent<CharacterAnimationController>();
            if (animCtrl == null) animCtrl = gameObject.AddComponent<CharacterAnimationController>();
        }

        /// <summary>Đổi model người chơi ngay trong game, giữ nguyên chỉ số và túi đồ.</summary>
        public void SetAppearance(CharacterEntry look)
        {
            if (model != null) { model.SetActive(false); Destroy(model); model = null; }
            Look = look;
            if (look != null && look.prefab != null)
                model = CharacterVisual.Attach(gameObject, look.prefab, look.targetHeight, look.yawOffset);
            else
            {
                model = Fx.Prim(PrimitiveType.Capsule, Color.white, transform.position + Vector3.up, Vector3.one, transform);
                model.name = CharacterVisual.ModelName;
                Debug.LogWarning("[PlayerController] Danh mục nhân vật trống, dùng Capsule tạm.");
            }
            animCtrl.Bind(model, look != null ? look.gender : Gender.Nam, look != null ? look.animatorOverride : null);
        }

        /// <summary>Áp giới tính, model và tên đã lưu trong GameState.</summary>
        public void ApplySavedAppearance()
        {
            var st = GameManager.Instance.state;
            var catalog = CharacterCatalog.Active;
            if (catalog != null) SetAppearance(catalog.Resolve(st.characterId, st.gender));
            Combat.displayName = st.playerName;
            gameObject.name = st.playerName;
            var label = transform.Find("Label");
            if (label != null) label.GetComponent<TextMesh>().text = st.playerName;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void RefreshLoadout()
        {
            var cp = CongPhap != null ? CongPhap.Active : null;
            string extra = cp != null ? cp.skillId : null;
            Loadout = SkillSystem.LoadoutFor(Combat.Element, extra);
            loadoutKey = Combat.Element + "|" + extra;
        }

        void Update()
        {
            if (Combat == null || !Combat.IsAlive)
            {
                CurrentSpeed = 0f;
                return;
            }

            string key = Combat.Element + "|" + (CongPhap != null && CongPhap.Active != null ? CongPhap.Active.skillId : null);
            if (Loadout == null || loadoutKey != key) RefreshLoadout();

            CurrentSpeed = 0f;
            attackRequested = AttackHeld;
            if (!InputLocked)
            {
                HandleInputKeys();
                HandleMovement();
            }
            HandleVerticalMotion();

            zoneTimer -= Time.deltaTime;
            if (zoneTimer <= 0f)
            {
                zoneTimer = 1f;
                Progression.zoneMultiplier = RegionManager.Instance.LinhKhiAt(transform.position);
            }
            if (attackRequested && !InputLocked) AutoAttack();

            // Đi tới gần là tự nhặt linh thảo / rương (bán kính 2m)
            pickupTimer -= Time.deltaTime;
            if (pickupTimer <= 0f)
            {
                pickupTimer = 0.2f;
                var node = ResourceNode.Nearest(transform.position, 2f);
                if (node != null) node.Harvest(Combat);
            }
        }

        public void Jump()
        {
            if (!isGrounded || InputLocked || Mounted || !Combat.IsAlive) return;
            if (Progression != null && Progression.isCultivating)
                Progression.isCultivating = false;

            verticalVelocity = jumpForce;
            isGrounded = false;

            if (animCtrl != null)
            {
                animCtrl.SetGrounded(false);
                animCtrl.TriggerJump();
            }
        }

        void HandleVerticalMotion()
        {
            if (!isGrounded)
            {
                verticalVelocity -= gravity * Time.deltaTime;
                airHeight += verticalVelocity * Time.deltaTime;
                if (airHeight <= 0f)
                {
                    airHeight = 0f;
                    verticalVelocity = 0f;
                    isGrounded = true;
                    animCtrl.SetGrounded(true);
                }
            }
            float lift = Mounted ? Pet.RideHeight : 0f;
            var p = transform.position;
            // Trừ độ nâng của frame trước để raycast tính từ chân trên mặt đất
            float ground = Ground.HeightAt(new Vector3(p.x, p.y - airHeight - mountLift, p.z));
            mountLift = lift;
            transform.position = new Vector3(p.x, ground + airHeight + mountLift, p.z);
        }

        void HandleMovement()
        {
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) + StickInput;
            if (input.sqrMagnitude > 1f) input.Normalize();

            if (input.sqrMagnitude < 0.01f) return;

            if (Progression.isCultivating)
            {
                Progression.isCultivating = false;
            }

            Transform cam = Camera.main != null ? Camera.main.transform : transform;
            Vector3 fwd = cam.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.0001f) fwd.Normalize();

            Vector3 right = cam.right;
            right.y = 0f;
            if (right.sqrMagnitude > 0.0001f) right.Normalize();

            Vector3 dir = fwd * input.y + right * input.x;
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();

            float speed = baseSpeed + Combat.Stats.Value(StatType.Toc) * 0.1f;
            if (Mounted) speed = Pet.data.tocDoChay;

            Vector3 np = transform.position + dir * speed * Time.deltaTime;
            np.y = transform.position.y;

            if (!BiCanhSystem.HasInstance || BiCanhSystem.Instance.IsWalkable(np))
            {
                transform.position = np;
            }

            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 15f * Time.deltaTime);

            if (!Mounted) CurrentSpeed = speed * input.magnitude;
        }

        void HandleInputKeys()
        {
            if (Input.GetKeyDown(jumpKey)) Jump();
            if (Input.GetKeyDown(KeyCode.Alpha1)) UseSkill(1);
            if (Input.GetKeyDown(KeyCode.Alpha2)) UseSkill(2);
            if (Input.GetKey(KeyCode.Space)) attackRequested = true;
            if (Input.GetKeyDown(KeyCode.C)) ToggleCultivate();
            if (Input.GetKeyDown(KeyCode.B)) Breakthrough();
            if (Input.GetKeyDown(KeyCode.T)) TryTameNearest();
            if (Input.GetKeyDown(KeyCode.M)) ToggleMount();
            if (Input.GetKeyDown(KeyCode.H)) Inventory.UseById("hoi_huyet_dan");
        }

        public void InvalidateLoadout() { Loadout = null; }

        public void Ascend()
        {
            if (!Progression.IsAtPeak) { EventBus.Log("Chưa đủ tu vi để Phi Thăng."); return; }
            Progression.tribulationActive = true;
            Progression.isCultivating = false;
            EventBus.Log("<color=#ffe680>Phi Thăng kiếp bắt đầu — kiếp nạn lớn nhất!</color>");
            ThienKiepSystem.Instance.Begin(Progression, ok =>
            {
                Progression.tribulationActive = false;
                if (ok) GameManager.Instance.Ascend(); else Progression.HandleFail(true);
            });
        }

        public void ToggleCultivate()
        {
            Progression.isCultivating = !Progression.isCultivating;
            EventBus.Log(Progression.isCultivating ? "Bắt đầu tọa thiền tu luyện..." : "Dừng tu luyện.");
        }

        public void Breakthrough()
        {
            if (Progression.Next == null) { EventBus.Log("Đã đạt cảnh giới cao nhất hiện có."); return; }
            if (!Progression.IsFull) { EventBus.Log("Tu vi chưa đủ để đột phá."); return; }
            var r = Progression.AttemptBreakthrough();
            if (r == BreakthroughOutcome.Failed) EventBus.Log("<color=#ff8866>Đột phá thất bại!</color>");
            if (r == BreakthroughOutcome.TribulationStarted) Progression.isCultivating = false;
        }

        public CharacterCombat FindTarget(float range = 14f)
        {
            if (CurrentTarget != null && CurrentTarget.IsAlive && Combat.CanHit(CurrentTarget) &&
                Vector3.Distance(CurrentTarget.transform.position, transform.position) < range + 4f) return CurrentTarget;
            CharacterCombat best = null; float bd = range * range;
            foreach (var c in CharacterCombat.All)
            {
                if (!Combat.CanHit(c)) continue;
                float d = (c.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            CurrentTarget = best;
            return best;
        }

        public void AutoAttack()
        {
            // Chưa có mục tiêu thì quét thưa, không quét mỗi frame
            bool hasTarget = CurrentTarget != null && CurrentTarget.IsAlive;
            if (!hasTarget && Time.time < nextScan) return;
            nextScan = Time.time + 0.2f;
            var t = FindTarget();
            if (t == null) return;
            float range = Loadout != null && Loadout.Length > 0 ? Loadout[0].tamXa : 2.6f;
            float d = Vector3.Distance(new Vector3(t.transform.position.x, 0, t.transform.position.z), new Vector3(transform.position.x, 0, transform.position.z));
            if (d > range * 0.9f && !Mounted)
            {
                Vector3 dir = (t.transform.position - transform.position); dir.y = 0; dir.Normalize();
                Vector3 np = transform.position + dir * baseSpeed * Time.deltaTime;
                np.y = transform.position.y;
                if (!BiCanhSystem.HasInstance || BiCanhSystem.Instance.IsWalkable(np)) transform.position = np;
                transform.rotation = Quaternion.LookRotation(dir);
                CurrentSpeed = baseSpeed;
                Progression.isCultivating = false;
            }
            Combat.TryBasicAttack(t, Loadout != null && Loadout.Length > 0 ? Loadout[0] : null);
        }

        public void UseSkill(int index)
        {
            if (Loadout == null || index >= Loadout.Length) { EventBus.Log("Chưa có kỹ năng ở ô này."); return; }
            var s = Loadout[index];
            var t = FindTarget(s.tamXa + 2f);
            if (!s.aoe && t == null) { EventBus.Log("Không có mục tiêu trong tầm."); return; }
            if (!Combat.TryUseSkill(s, t))
            {
                if (Combat.SkillCooldownRemaining(s) > 0) return;
                EventBus.Log("Không đủ linh lực hoặc mục tiêu ngoài tầm.");
            }
        }

        public void SetPet(LinhThuController pet)
        {
            if (Pet != null) Pet.Unbind();
            Pet = pet;
            pet.Bind(this);
        }

        public void TryTameNearest()
        {
            var w = LinhThuController.FindWildNear(transform.position, 5f);
            if (w == null) { EventBus.Log("Không có linh thú hoang dã gần đây."); return; }
            w.TryTame(this);
        }

        public void ToggleMount()
        {
            if (Pet == null) { EventBus.Log("Chưa có linh thú."); return; }
            if (Pet.data.vaiTro != LinhThuRole.ThuCuoi) { EventBus.Log(Pet.data.tenLinhThu + " không thể cưỡi."); return; }
            Pet.mounted = !Pet.mounted;
        }
    }
}