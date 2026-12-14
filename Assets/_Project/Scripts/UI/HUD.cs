using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// HUD + Hành trang + Môn phái + Xếp hạng + Đối thoại, vẽ bằng IMGUI để không cần dựng prefab.
    /// Có joystick ảo và nút hành động đa điểm chạm cho mobile. (Giai đoạn 6 sẽ thay bằng uGUI/UI Toolkit cổ phong.)
    /// </summary>
    public partial class HUD : MonoBehaviour
    {
        enum Panel { None, Inventory, Sect, Ranking, Talk, Debug, CongPhap, Quest, Territory, Shop, Creator, Stats }

        class ActionButton { public Rect rect; public string label; public Action action; public Func<string> dynamicLabel; }

        float s = 1f, vw = 1280f; const float vh = 720f;
        Panel panel = Panel.None;
        GUIStyle label, small, btn, title, box, center;
        bool stylesReady;
        readonly List<ActionButton> actions = new List<ActionButton>();
        readonly List<Vector2> held = new List<Vector2>();
        readonly List<Vector2> began = new List<Vector2>();
        Vector2 stickCenter = new Vector2(130, vh - 130); float stickRadius = 80f; Vector2 stickKnob;
        Rect attackRect;
        int selectedSlot = -1; int tab;
        string sectInput = "Thanh Vân Môn";
        NPCController nearNpc, talkNpc, shopNpc; string talkMsg = "", shopMsg = "";
        float helpTimer = 20f;
        bool typing;
        Vector2 scroll;

        void Start()
        {
            // Chạy sau khi đã tải save: save cũ chưa chọn nhân vật cũng được hỏi một lần
            if (!GameManager.Instance.state.characterCreated) OpenCreator();
        }

        /// <summary>Bảng che màn hình thì không cho bấm xuyên xuống nút đánh/kỹ năng.</summary>
        bool Modal { get { return panel != Panel.None && panel != Panel.Talk; } }

        // ---------- Update: input đa điểm chạm ----------
        void Update()
        {
            s = Screen.height / vh; vw = Screen.width / s;
            held.Clear(); began.Clear();
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i); var v = ToV(t.position);
                    if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) held.Add(v);
                    if (t.phase == TouchPhase.Began) began.Add(v);
                }
            }
            else
            {
                if (Input.GetMouseButton(0)) held.Add(ToV(Input.mousePosition));
                if (Input.GetMouseButtonDown(0)) began.Add(ToV(Input.mousePosition));
            }
            if (creating) { actions.Clear(); return; }
            PlayerController.InputLocked = typing;
            BuildActions();

            // joystick
            PlayerController.StickInput = Vector2.zero; stickKnob = Vector2.zero;
            if (panel == Panel.None || panel == Panel.Talk)
            {
                foreach (var h in held)
                {
                    if ((h - stickCenter).magnitude < stickRadius * 1.8f && h.x < vw * 0.4f)
                    {
                        Vector2 d = h - stickCenter;
                        Vector2 n = Vector2.ClampMagnitude(d, stickRadius);
                        stickKnob = n;
                        if (n.magnitude > 12f) PlayerController.StickInput = new Vector2(n.x, -n.y) / stickRadius;
                        break;
                    }
                }
            }
            // nút
            PlayerController.AttackHeld = false;
            foreach (var h in held) if (attackRect.Contains(h)) PlayerController.AttackHeld = true;
            foreach (var b in began) foreach (var a in actions) if (a.rect.Contains(b)) a.action();

            // phím tắt (bỏ qua khi đang gõ chữ)
            if (Input.GetKeyDown(KeyCode.Escape)) { panel = Panel.None; typing = false; }
            if (typing) return;
            if (Input.GetKeyDown(KeyCode.I)) Toggle(Panel.Inventory);
            if (Input.GetKeyDown(KeyCode.P)) Toggle(Panel.Sect);
            if (Input.GetKeyDown(KeyCode.F)) Toggle(Panel.Ranking);
            if (Input.GetKeyDown(KeyCode.F1)) Toggle(Panel.Debug);
            if (Input.GetKeyDown(KeyCode.K)) Toggle(Panel.CongPhap);
            if (Input.GetKeyDown(KeyCode.J)) Toggle(Panel.Quest);
            if (Input.GetKeyDown(KeyCode.L)) Toggle(Panel.Territory);
            if (Input.GetKeyDown(KeyCode.G)) OpenTalk();
            helpTimer -= Time.deltaTime;

            // NPC ở gần
            var pl = PlayerController.Instance; nearNpc = null;
            if (pl != null)
            {
                float bd = 16f;
                foreach (var n in NPCController.All)
                {
                    if (n == null || !n.Combat.IsAlive || n.isHunter) continue;
                    float d = (n.transform.position - pl.transform.position).sqrMagnitude;
                    if (d < bd) { bd = d; nearNpc = n; }
                }
            }
        }

        Vector2 ToV(Vector2 p) { return new Vector2(p.x / s, (Screen.height - p.y) / s); }
        void Toggle(Panel p) { panel = panel == p ? Panel.None : p; }

        void OpenTalk()
        {
            if (nearNpc == null) return;
            talkNpc = nearNpc; panel = Panel.Talk;
            talkMsg = talkNpc.AffinityToPlayer > 30f ? "Đạo hữu, lại gặp nhau rồi!" : talkNpc.AffinityToPlayer < -30f ? "Ngươi còn dám đến gặp ta?" : "Đạo hữu có việc gì?";
            talkNpc.memory.Remember(NPCController.PlayerId, MemoryType.Talked, 1f);
        }

        void BuildActions()
        {
            actions.Clear();
            attackRect = new Rect(0, 0, 0, 0);
            var pl = PlayerController.Instance; if (pl == null || Modal) return;
            attackRect = new Rect(vw - 190, vh - 190, 120, 120);
            Add(new Rect(vw - 200, vh - 290, 80, 80), () => "Nhảy", pl.Jump);
            Add(new Rect(vw - 330, vh - 130, 90, 90), () => SkillLabel(pl, 1), () => pl.UseSkill(1));
            Add(new Rect(vw - 300, vh - 235, 90, 90), () => SkillLabel(pl, 2), () => pl.UseSkill(2));
            float x = vw - 105; float y = 70;
            Add(new Rect(x, y, 95, 40), () => pl.Progression.isCultivating ? "Dừng tu" : "Tu luyện", pl.ToggleCultivate); y += 45;
            Add(new Rect(x, y, 95, 40), () => "Đột phá", pl.Breakthrough); y += 45;
            Add(new Rect(x, y, 95, 40), () => "Cưỡi (M)", pl.ToggleMount); y += 45;
            Add(new Rect(x, y, 95, 40), () => "Khế ước", pl.TryTameNearest); y += 45;
            Add(new Rect(x, y, 95, 40), () => "Đan (H)", () => pl.Inventory.UseById("hoi_huyet_dan")); y += 45;
            if (nearNpc != null) { Add(new Rect(x, y, 95, 40), () => "Nói chuyện", OpenTalk); y += 45; }
            if (pl.Progression.IsAtPeak) { Add(new Rect(x, y, 95, 40), () => "PHI THĂNG", pl.Ascend); y += 45; }
            if (pl.Pet != null)
            {
                var pet = pl.Pet;
                Add(new Rect(8, 252, 90, 32), () => "Cho ăn", () => pet.Feed(pl.Inventory));
                Add(new Rect(102, 252, 90, 32), () => pet.CanEvolve ? "Tiến hóa!" : "Tiến hóa", () => pet.Evolve(pl.Inventory));
            }
            var bc = BiCanhSystem.Instance;
            if (bc.Active) Add(new Rect(x, y, 95, 40), () => "Rời Bí Cảnh", () => bc.Leave(false));
            else if (bc.NearPortal(pl.transform.position)) Add(new Rect(x, y, 95, 40), () => "Vào Bí Cảnh", () => bc.Enter());
        }

        void Add(Rect r, Func<string> lbl, Action a) { actions.Add(new ActionButton { rect = r, dynamicLabel = lbl, action = a }); }

        string SkillLabel(PlayerController pl, int i)
        {
            if (pl.Loadout == null || i >= pl.Loadout.Length) return "-";
            var sk = pl.Loadout[i]; float cd = pl.Combat.SkillCooldownRemaining(sk);
            return sk.tenSkill + (cd > 0 ? "\n" + cd.ToString("0.0") + "s" : "\n(" + sk.linhLucTieuHao + ")");
        }

        // ---------- Style ----------
        void InitStyles()
        {
            if (stylesReady) return;
            stylesReady = true;
            var f = Fx.DefaultFont;
            GUI.skin.font = f;
            label = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, wordWrap = true, normal = { textColor = Color.white } };
            small = new GUIStyle(label) { fontSize = 13 };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            title = new GUIStyle(label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.4f) } };
            btn = new GUIStyle(GUI.skin.button) { fontSize = 14, richText = true, wordWrap = true };
            box = new GUIStyle(GUI.skin.box);
            var tex = new Texture2D(1, 1); tex.SetPixel(0, 0, new Color(0.08f, 0.07f, 0.06f, 0.92f)); tex.Apply();
            box.normal.background = tex;
        }

        // ---------- OnGUI ----------
        void OnGUI()
        {
            var pl = PlayerController.Instance; if (pl == null) return;
            InitStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            if (creating) { DrawCreator(pl); return; }

            DrawStatus(pl);
            DrawTopBar();
            DrawLog();
            DrawControls(pl);
            DrawTribulation();
            if (helpTimer > 0) GUI.Label(new Rect(vw / 2 - 360, vh - 60, 720, 50), "WASD di chuyển · Space đánh · V nhảy · 1/2 kỹ năng · C tu luyện · B đột phá · T khế ước · M cưỡi · H đan · G nói chuyện · I túi đồ · P môn phái · F xếp hạng · Tab camera · Q/E xoay · F1 debug", small);

            switch (panel)
            {
                case Panel.Inventory: DrawInventory(pl); break;
                case Panel.Sect: DrawSect(pl); break;
                case Panel.Ranking: DrawRanking(); break;
                case Panel.Talk: DrawTalk(pl); break;
                case Panel.Debug: DrawDebug(pl); break;
                case Panel.CongPhap: DrawCongPhap(pl); break;
                case Panel.Quest: DrawQuest(pl); break;
                case Panel.Territory: DrawTerritory(pl); break;
                case Panel.Shop: DrawShop(pl); break;
                case Panel.Stats: DrawStats(pl); break;
            }
            if (Event.current.type == EventType.Repaint) typing = GUIUtility.keyboardControl != 0 && panel != Panel.None;
            if (panel == Panel.None) GUIUtility.keyboardControl = 0;
            if (GameManager.Instance.playerDead) DrawDeath();
            if (GameManager.Instance.showEnding) DrawEnding();
        }

        static void Bar(Rect r, float frac, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawStatus(PlayerController pl)
        {
            var prog = pl.Progression; var h = pl.Combat.Health;
            var region = RegionManager.Instance.RegionAt(pl.transform.position);
            GUI.Box(new Rect(8, 8, 330, 196), "", box);
            string lc = pl.Combat.LinhCan.data != null ? pl.Combat.LinhCan.data.tenLinhCan : "?";
            GUI.Label(new Rect(16, 10, 320, 24), "<b>" + pl.Combat.displayName + "</b> · " + prog.Current.TenDayDu, label);
            GUI.Label(new Rect(16, 32, 320, 22), "<color=#9ad>" + lc + "</color> · " + (region != null ? region.tenVung : "Hoang dã") + " (linh khí x" + RegionManager.Instance.LinhKhiAt(pl.transform.position).ToString("0.0") + ")", small);
            Bar(new Rect(16, 58, 314, 16), h.CurrentHP / h.MaxHP, new Color(0.85f, 0.2f, 0.2f));
            GUI.Label(new Rect(16, 56, 314, 20), Mathf.CeilToInt(h.CurrentHP) + " / " + Mathf.CeilToInt(h.MaxHP), center);
            Bar(new Rect(16, 80, 314, 14), h.CurrentLinhLuc / h.MaxLinhLuc, new Color(0.25f, 0.5f, 0.95f));
            GUI.Label(new Rect(16, 76, 314, 20), Mathf.FloorToInt(h.CurrentLinhLuc) + " / " + Mathf.FloorToInt(h.MaxLinhLuc), center);
            double req = prog.ExpRequired;
            Bar(new Rect(16, 100, 314, 14), req > 0 ? (float)(prog.exp / req) : 1f, new Color(0.9f, 0.75f, 0.2f));
            GUI.Label(new Rect(16, 96, 314, 20), prog.Next == null ? "Đỉnh cảnh giới" : Mathf.FloorToInt((float)prog.exp) + " / " + (long)req + " tu vi", center);
            string st = prog.isCultivating ? "<color=#8f8>Đang tu luyện +" + prog.ExpPerSecond.ToString("0.0") + "/s</color>" : "Nhấn Tu luyện (C)";
            if (prog.tamMaTimer > 0) st += " <color=#f88>Tâm ma " + Mathf.CeilToInt(prog.tamMaTimer) + "s</color>";
            GUI.Label(new Rect(16, 118, 320, 22), st, small);
            if (prog.CanBreakthrough) GUI.Label(new Rect(16, 138, 320, 22), "<color=#ffd24a>Có thể đột phá! Tỷ lệ " + Mathf.RoundToInt(prog.SuccessChance * 100f) + "%" + (prog.IsMajorBreakthrough ? " + Thiên kiếp" : "") + "</color>", small);
            var gs = GameManager.Instance.state;
            GUI.Label(new Rect(16, 158, 320, 22), "Công đức " + gs.congDuc.ToString("0") + " · Nghiệp lực " + gs.nghiepLuc.ToString("0") + " · Luân hồi " + gs.luanHoiCount, small);

            GUI.Label(new Rect(16, 178, 320, 22), "Đan độc: <color=" + (prog.danDoc > 70 ? "#f88" : "#ddd") + ">" + Mathf.RoundToInt(prog.danDoc) + "</color>/100 · Công pháp: " + (pl.CongPhap.Active != null ? pl.CongPhap.Active.tenCongPhap : "-"), small);
            if (pl.Pet != null)
                GUI.Label(new Rect(8, 224, 330, 24), "Linh thú: <b>" + pl.Pet.DisplayName + "</b> Lv" + pl.Pet.level + " · vui " + Mathf.RoundToInt(pl.Pet.happiness) + (pl.Pet.EffMult < 1f ? " <color=#f88>(đói)</color>" : ""), small);
            var t = pl.CurrentTarget;
            if (t != null && t.IsAlive)
            {
                GUI.Box(new Rect(vw / 2 - 150, 8, 300, 46), "", box);
                GUI.Label(new Rect(vw / 2 - 144, 8, 290, 22), t.displayName + " [" + t.Element + "]", center);
                Bar(new Rect(vw / 2 - 140, 32, 280, 14), t.Health.CurrentHP / t.Health.MaxHP, new Color(0.9f, 0.3f, 0.3f));
            }
            if (BiCanhSystem.Instance.Active)
                GUI.Label(new Rect(vw / 2 - 200, 60, 400, 26), "<color=#c8a0ff>Bí Cảnh · còn " + Mathf.CeilToInt(BiCanhSystem.Instance.TimeLeft) + "s · " + (BiCanhSystem.Instance.BossDead ? "Boss đã hạ — tìm cổng xanh" : "Hạ Boss ở phòng cuối") + "</color>", center);
            GUI.Label(new Rect(16, 204, 330, 22), "Ngày " + TimeManager.Instance.Day + " · " + TimeManager.Instance.Hour.ToString("0") + "h · Linh thạch " + pl.Inventory.linhThach, small);
        }

        void DrawTopBar()
        {
            float x = vw / 2 + 170; float y = 8; float w = 74, h = 34;
            if (GUI.Button(new Rect(x, y, w, h), "Túi đồ", btn)) Toggle(Panel.Inventory);
            if (GUI.Button(new Rect(x + w + 4, y, w, h), "Môn phái", btn)) Toggle(Panel.Sect);
            if (GUI.Button(new Rect(x + (w + 4) * 2, y, w, h), "Xếp hạng", btn)) Toggle(Panel.Ranking);
            if (GUI.Button(new Rect(x, y + 38, w, h), "Công pháp", btn)) Toggle(Panel.CongPhap);
            if (GUI.Button(new Rect(x + w + 4, y + 38, w, h), "Nhiệm vụ", btn)) Toggle(Panel.Quest);
            if (GUI.Button(new Rect(x + (w + 4) * 2, y + 38, w, h), "Lãnh thổ", btn)) Toggle(Panel.Territory);
            if (GUI.Button(new Rect(x - (w + 4), y, w, h), "Camera", btn)) ThirdPersonCamera.Instance.ToggleMode();
            if (GUI.Button(new Rect(8, vh - 40, 56, 32), "Lưu", btn)) SaveSystem.Save();
            if (GUI.Button(new Rect(68, vh - 40, 56, 32), "Tải", btn)) SaveSystem.Load();
        }

        void DrawLog()
        {
            var lines = EventBus.LogLines; int n = Mathf.Min(6, lines.Count);
            var sb = new StringBuilder();
            for (int i = lines.Count - n; i < lines.Count; i++) sb.AppendLine(lines[i]);
            GUI.Label(new Rect(8, vh - 245, 420, 130), sb.ToString(), small);
        }

        void DrawControls(PlayerController pl)
        {
            // joystick
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, 0.25f);
            GUI.DrawTexture(new Rect(stickCenter.x - stickRadius, stickCenter.y - stickRadius, stickRadius * 2, stickRadius * 2), Texture2D.whiteTexture);
            GUI.color = new Color(1, 1, 1, 0.6f);
            GUI.DrawTexture(new Rect(stickCenter.x + stickKnob.x - 25, stickCenter.y + stickKnob.y - 25, 50, 50), Texture2D.whiteTexture);
            GUI.color = old;
            if (attackRect.width > 0) GUI.Box(attackRect, "Đánh", btn);
            foreach (var a in actions) GUI.Box(a.rect, a.dynamicLabel(), btn);
        }

        void DrawTribulation()
        {
            if (TamMaSystem.HasInstance && TamMaSystem.Instance.Active)
                GUI.Label(new Rect(vw / 2 - 250, 120, 500, 40), "<size=24><color=#b070ff>TÂM MA — còn " + Mathf.CeilToInt(TamMaSystem.Instance.TimeLeft) + "s</color></size>", center);
            if (TerritoryManager.HasInstance && TerritoryManager.Instance.SiegeActive)
                GUI.Label(new Rect(vw / 2 - 250, 150, 500, 30), "<color=#ff9966>Công thành: " + TerritoryManager.Instance.SiegeKills + "/" + TerritoryManager.Instance.SiegeNeeded + " · còn " + Mathf.CeilToInt(TerritoryManager.Instance.SiegeTimeLeft) + "s</color>", center);
            if (!ThienKiepSystem.HasInstance || !ThienKiepSystem.Instance.Active) return;
            GUI.Label(new Rect(vw / 2 - 250, 90, 500, 40), "<size=26><color=#ffd24a>THIÊN KIẾP  " + ThienKiepSystem.Instance.CurrentWave + "/" + ThienKiepSystem.Instance.TotalWaves + " — tránh vòng đỏ!</color></size>", center);
        }

        // ---------- Hành trang ----------
        static readonly EquipSlot[] LeftSlots = { EquipSlot.Dau, EquipSlot.Ao, EquipSlot.Quan, EquipSlot.VuKhi };
        static readonly EquipSlot[] RightSlots = { EquipSlot.Nhan1, EquipSlot.Nhan2, EquipSlot.Ngoc, EquipSlot.Giay };
        static string SlotName(EquipSlot e)
        {
            switch (e)
            {
                case EquipSlot.Dau: return "Đầu"; case EquipSlot.Ao: return "Áo"; case EquipSlot.Quan: return "Quần"; case EquipSlot.VuKhi: return "Vũ khí";
                case EquipSlot.Nhan1: return "Nhẫn 1"; case EquipSlot.Nhan2: return "Nhẫn 2"; case EquipSlot.Ngoc: return "Ngọc"; default: return "Giày";
            }
        }

        static string RarityColor(DoHiem r)
        {
            switch (r) { case DoHiem.Uncommon: return "#6f6"; case DoHiem.Rare: return "#6af"; case DoHiem.Epic: return "#c8f"; case DoHiem.Legendary: return "#fc4"; default: return "#ccc"; }
        }

        void DrawInventory(PlayerController pl)
        {
            var inv = pl.Inventory; var db = GameDatabase.Instance;
            Rect w = new Rect(vw / 2 - 400, 50, 800, 620);
            GUI.Box(w, "", box);
            GUI.Label(new Rect(w.x + 12, w.y + 6, 300, 30), "HÀNH TRANG", title);
            if (GUI.Button(new Rect(w.xMax - 90, w.y + 6, 80, 30), "[X] Đóng", btn)) panel = Panel.None;

            // Trái: trang bị
            float lx = w.x + 14, ly = w.y + 50;
            GUI.Label(new Rect(lx, ly, 330, 24), "TRANG BỊ & THÔNG SỐ", title);
            for (int i = 0; i < 4; i++) EquipButton(inv, db, LeftSlots[i], new Rect(lx, ly + 34 + i * 70, 72, 64));
            for (int i = 0; i < 4; i++) EquipButton(inv, db, RightSlots[i], new Rect(lx + 250, ly + 34 + i * 70, 72, 64));
            GUI.Label(new Rect(lx + 80, ly + 90, 160, 80), "<b>" + pl.Combat.displayName + "</b>\nCảnh giới\n<color=#ffd24a>" + pl.Progression.Current.TenDayDu + "</color>", center);
            var st = pl.Combat.Stats;
            string stats = string.Format("Công: {0:0}   Thủ: {1:0}\nTốc: {2:0}   Bạo: {3:0}%\nMay mắn: {4:0}   Né tránh: {5:0}%\nHP tối đa: {6:0}   Linh lực: {7:0}\nBạo thương: {8:0}%  Kháng kiếp: {9:0}%",
                st.Value(StatType.Cong), st.Value(StatType.Thu), st.Value(StatType.Toc), st.Value(StatType.CritRate) * 100f,
                st.Value(StatType.MayMan), st.Value(StatType.NeTranh) * 100f, st.Value(StatType.MaxHP), st.Value(StatType.MaxLinhLuc),
                st.Value(StatType.CritDamage) * 100f, st.Value(StatType.KhangThienKiep) * 100f);
            GUI.Box(new Rect(lx, ly + 325, 330, 130), "", box);
            GUI.Label(new Rect(lx + 8, ly + 328, 316, 125), "<b>THÔNG SỐ CHI TIẾT</b>\n" + stats, small);

            if (GUI.Button(new Rect(lx, ly + 462, 330, 36), "Xem chi tiết chỉ số »", btn)) { panel = Panel.Stats; statScroll = Vector2.zero; }
            if (GUI.Button(new Rect(lx, ly + 504, 330, 36), "Đổi nhân vật / giới tính", btn)) OpenCreator();

            // Phải: túi đồ
            float rx = w.x + 370, ry = w.y + 50;
            GUI.Label(new Rect(rx, ry, 300, 24), "TÚI ĐỒ", title);
            string[] tabs = { "Tất cả", "Đan Dược", "Pháp Bảo" };
            for (int i = 0; i < 3; i++) if (GUI.Toggle(new Rect(rx + i * 100, ry + 28, 96, 28), tab == i, tabs[i], btn)) tab = i;
            int col = 0, row = 0;
            for (int i = 0; i < inv.slots.Count; i++)
            {
                var sl = inv.slots[i]; var it = sl.Item;
                bool pass = tab == 0 || (it != null && (tab == 1 ? it.type == ItemType.Pill : it.type != ItemType.Pill && it.type != ItemType.Material));
                if (!pass && !(tab == 0)) continue;
                var r = new Rect(rx + col * 52, ry + 64 + row * 52, 48, 48);
                string txt = it == null ? "" : "<color=" + RarityColor(it.doHiem) + ">" + (it.tenItem.Length > 7 ? it.tenItem.Substring(0, 7) : it.tenItem) + "</color>" + (sl.count > 1 ? "\nx" + sl.count : "");
                bool sel = selectedSlot == i;
                if (GUI.Toggle(r, sel, txt, btn)) selectedSlot = i; else if (sel) selectedSlot = -1;
                col++; if (col >= 8) { col = 0; row++; if (row >= 5) break; }
            }
            GUI.Label(new Rect(rx, ry + 330, 200, 24), "Linh thạch: <color=#ffd24a>" + inv.linhThach + "</color>", label);
            if (GUI.Button(new Rect(rx + 340, ry + 326, 70, 28), "Sắp xếp", btn)) { inv.SortSlots(); selectedSlot = -1; }

            // Mô tả
            GUI.Box(new Rect(rx, ry + 360, 420, 190), "", box);
            if (selectedSlot >= 0 && selectedSlot < inv.slots.Count && !inv.slots[selectedSlot].IsEmpty)
            {
                int idx = selectedSlot;
                var inst = inv.slots[idx]; var it = inst.Item;
                var sb = new StringBuilder();
                sb.AppendLine("<b><color=" + RarityColor(it.doHiem) + ">" + it.tenItem + "</color></b> (" + it.doHiem + ")");
                sb.AppendLine(it.moTa);
                foreach (var b2 in it.bonuses) sb.AppendLine(ItemRoller.StatText(b2));
                foreach (var b2 in inst.affixes) sb.AppendLine("<color=#8cf>" + ItemRoller.StatText(b2) + "</color>");
                if (inst.socketCap > 0) sb.AppendLine("Ổ khảm: " + inst.sockets.Count + "/" + inst.socketCap);
                if (it.hoiHP > 0) sb.AppendLine("Hồi " + it.hoiHP + " sinh lực");
                if (it.expThuong > 0) sb.AppendLine("+" + it.expThuong + " tu vi");
                if (it.bonusDotPha > 0) sb.AppendLine("+" + (it.bonusDotPha * 100) + "% đột phá lần tới");
                if (it.danDoc > 0) sb.AppendLine("<color=#fa8>+" + it.danDoc + " đan độc</color>");
                if (it.giaiDoc > 0) sb.AppendLine("<color=#8f8>-" + it.giaiDoc + " đan độc</color>");
                long unit = ItemRoller.PriceOf(inst);
                sb.AppendLine("Giá bán: " + unit);
                GUI.Label(new Rect(rx + 8, ry + 364, 404, 118), sb.ToString(), small);
                if (it.IsSocketGem)
                {
                    GUI.Label(new Rect(rx + 8, ry + 482, 70, 22), "Khảm vào:", small);
                    float gx = rx + 78;
                    foreach (var es in LeftSlots) gx = SocketButton(inv, es, idx, gx, ry + 482);
                    foreach (var es in RightSlots) gx = SocketButton(inv, es, idx, gx, ry + 482);
                }
                bool usable = it.IsEquipment || it.IsConsumable || it.IsBook;
                bool changed = false;
                if (usable && GUI.Button(new Rect(rx + 10, ry + 514, 100, 30), it.IsEquipment ? "TRANG BỊ" : (it.IsBook ? "LĨNH NGỘ" : "DÙNG"), btn)) { inv.Use(idx); changed = true; }
                if (GUI.Button(new Rect(rx + 118, ry + 514, 90, 30), "BÁN", btn)) { inv.AddLinhThach(unit * inst.count); inv.RemoveAt(idx, inst.count); changed = true; }
                if (GUI.Button(new Rect(rx + 216, ry + 514, 90, 30), "VỨT", btn)) { inv.RemoveAt(idx, inst.count); changed = true; }
                if (changed) selectedSlot = -1;
            }
            else GUI.Label(new Rect(rx + 8, ry + 364, 404, 40), "Chọn một vật phẩm để xem mô tả.", small);
        }

        float SocketButton(Inventory inv, EquipSlot es, int gemIdx, float x, float y)
        {
            InventorySlot inst;
            if (!inv.equipped.TryGetValue(es, out inst) || inst.FreeSockets <= 0) return x;
            if (GUI.Button(new Rect(x, y, 42, 24), SlotName(es), btn)) { inv.Socket(es, gemIdx); selectedSlot = -1; }
            return x + 44;
        }

        void EquipButton(Inventory inv, GameDatabase db, EquipSlot slot, Rect r)
        {
            InventorySlot inst; inv.equipped.TryGetValue(slot, out inst);
            var it = inst != null ? inst.Item : null;
            string txt = it != null
                ? "<color=" + RarityColor(it.doHiem) + ">" + it.tenItem + "</color>" + (inst.socketCap > 0 ? "\n<size=11>◇ " + inst.sockets.Count + "/" + inst.socketCap + "</size>" : "") + (inst.affixes.Count > 0 ? " +" + inst.affixes.Count : "")
                : "<color=#777>" + SlotName(slot) + "</color>";
            if (GUI.Button(r, txt, btn) && it != null) inv.Unequip(slot);
        }

        // ---------- Môn phái ----------
        void DrawSect(PlayerController pl)
        {
            var sm = SectManager.Instance;
            Rect w = new Rect(vw / 2 - 330, 60, 660, 560);
            GUI.Box(w, "", box);
            GUI.Label(new Rect(w.x + 12, w.y + 6, 400, 30), "QUẢN LÝ MÔN PHÁI", title);
            if (GUI.Button(new Rect(w.xMax - 90, w.y + 6, 80, 30), "[X] Đóng", btn)) panel = Panel.None;
            float y = w.y + 46;
            if (!sm.hasSect)
            {
                string reason; bool can = sm.CanFound(out reason);
                GUI.Label(new Rect(w.x + 16, y, 620, 60), "Ngươi chưa có môn phái. Lập phái cần đạt Luyện Khí tầng " + (SectManager.FoundTierRequired + 1) + " và " + SectManager.FoundCost + " linh thạch.\n" + (can ? "<color=#8f8>Đủ điều kiện!</color>" : "<color=#f88>" + reason + "</color>"), label);
                sectInput = GUI.TextField(new Rect(w.x + 16, y + 80, 300, 32), sectInput, 24);
                if (GUI.Button(new Rect(w.x + 330, y + 80, 140, 32), "Lập môn phái", btn)) sm.Found(sectInput);
                return;
            }
            GUI.Label(new Rect(w.x + 16, y, 620, 26), "<b>" + sm.sectName + "</b> · Đệ tử: " + sm.members.Count + " · Bonus tu vi đệ tử: +" + Mathf.RoundToInt(sm.MemberExpBonus * 100f) + "%", label);
            y += 34;
            GUI.Label(new Rect(w.x + 16, y, 300, 24), "CÔNG TRÌNH", title); y += 30;
            foreach (BuildingType t in Enum.GetValues(typeof(BuildingType)))
            {
                GUI.Label(new Rect(w.x + 16, y, 400, 28), SectManager.BuildingName(t) + " — cấp " + sm.LevelOf(t), label);
                if (GUI.Button(new Rect(w.x + 440, y - 2, 200, 28), "Nâng cấp (" + sm.BuildCost(t) + ")", btn)) sm.Build(t);
                y += 32;
            }
            y += 6;
            GUI.Label(new Rect(w.x + 16, y, 300, 24), "ĐỆ TỬ", title); y += 30;
            scroll = GUI.BeginScrollView(new Rect(w.x + 10, y, 640, w.yMax - y - 10), scroll, new Rect(0, 0, 620, Mathf.Max(100, sm.members.Count * 30)));
            for (int i = 0; i < sm.members.Count; i++)
            {
                var m = sm.members[i]; if (m == null) continue;
                GUI.Label(new Rect(6, i * 30, 620, 28), m.npcName + " · " + m.Progression.Current.TenDayDu + " · Tư chất " + m.disciple.talent + " · May mắn " + m.disciple.luck + " · Trung thành " + m.disciple.loyalty + " · " + string.Join(", ", m.disciple.traits.ToArray()), small);
            }
            GUI.EndScrollView();
        }

        // ---------- Xếp hạng ----------
        void DrawRanking()
        {
            Rect w = new Rect(vw / 2 - 330, 60, 660, 560);
            GUI.Box(w, "", box);
            GUI.Label(new Rect(w.x + 12, w.y + 6, 400, 30), "BẢNG XẾP HẠNG MÔN PHÁI", title);
            if (GUI.Button(new Rect(w.xMax - 90, w.y + 6, 80, 30), "[X] Đóng", btn)) panel = Panel.None;
            var rank = FactionManager.Instance.Ranking(); float y = w.y + 46; int i = 1;
            foreach (var f in rank)
            {
                float st = FactionManager.Instance.GetStanding(f.Id);
                string col = st > 20 ? "#8f8" : st < -20 ? "#f88" : "#ddd";
                GUI.Label(new Rect(w.x + 16, y, 640, 26), string.Format("#{0} <b>{1}</b> · Sức mạnh {2:0} · Đệ tử {3} · Quỹ {4} · Thiện cảm với ngươi: <color={5}>{6:0}</color>", i++, f.Name, f.power, f.members.Count, f.funds, col, st), label);
                y += 28;
                if (f.data.congPhapTranPhai != null && f.data.congPhapTranPhai != "") { GUI.Label(new Rect(w.x + 36, y - 4, 600, 22), "Công pháp trấn phái: " + f.data.congPhapTranPhai, small); y += 20; }
            }
            y += 10; GUI.Label(new Rect(w.x + 16, y, 400, 24), "TIN TỨC", title); y += 28;
            var news = FactionManager.Instance.newsFeed;
            var sb = new StringBuilder();
            for (int k = Mathf.Max(0, news.Count - 8); k < news.Count; k++) sb.AppendLine(news[k]);
            GUI.Label(new Rect(w.x + 16, y, 630, w.yMax - y - 8), sb.Length > 0 ? sb.ToString() : "Chưa có biến cố nào.", small);
        }

        // ---------- Đối thoại ----------
        void DrawTalk(PlayerController pl)
        {
            if (talkNpc == null || !talkNpc.Combat.IsAlive) { panel = Panel.None; return; }
            var n = talkNpc; var inv = pl.Inventory;
            Rect w = new Rect(vw / 2 - 260, 90, 520, 480);
            GUI.Box(w, "", box);
            GUI.Label(new Rect(w.x + 12, w.y + 6, 400, 30), n.npcName, title);
            if (GUI.Button(new Rect(w.xMax - 90, w.y + 6, 80, 30), "[X] Đóng", btn)) panel = Panel.None;
            var f = FactionManager.Instance.Get(n.factionId);
            float aff = n.AffinityToPlayer;
            GUI.Label(new Rect(w.x + 16, w.y + 44, 490, 80), n.Progression.Current.TenDayDu + " · " + (f != null ? f.Name : "Tán tu") + "\nThiện cảm: <color=" + (aff > 20 ? "#8f8" : aff < -20 ? "#f88" : "#ddd") + ">" + aff.ToString("0") + "</color> · Tính cách: " + string.Join(", ", n.disciple.traits.ToArray()), label);
            GUI.Label(new Rect(w.x + 16, w.y + 120, 490, 60), "\"" + talkMsg + "\"", label);
            float y = w.y + 190;
            if (GUI.Button(new Rect(w.x + 16, y, 240, 34), "Tặng 50 linh thạch", btn))
            {
                if (inv.SpendLinhThach(50)) { n.memory.Remember(NPCController.PlayerId, MemoryType.Gift, 12f); talkMsg = "Đa tạ đạo hữu!"; GameManager.Instance.AddKarma(0.5f, 0); }
                else talkMsg = "(Ngươi không đủ linh thạch.)";
            }
            if (GUI.Button(new Rect(w.x + 264, y, 240, 34), "Tặng Linh Thảo", btn))
            {
                if (inv.Remove("linh_thao", 1)) { n.memory.Remember(NPCController.PlayerId, MemoryType.Gift, 8f); talkMsg = "Linh thảo tốt, cảm ơn ngươi."; }
                else talkMsg = "(Ngươi không có Linh Thảo.)";
            }
            y += 42;
            long price = (long)(40 * Mathf.Clamp(1f - aff / 200f, 0.6f, 1.6f));
            if (GUI.Button(new Rect(w.x + 16, y, 240, 34), "Mua Hồi Huyết Đan (" + price + ")", btn))
            {
                if (aff <= -40f) talkMsg = "Ta không bán cho ngươi!";
                else if (inv.SpendLinhThach(price)) { inv.Add(GameDatabase.Instance.GetItem("hoi_huyet_dan"), 1); n.memory.Remember(NPCController.PlayerId, MemoryType.Trade, 2f); talkMsg = "Giao dịch vui vẻ."; }
                else talkMsg = "Không đủ linh thạch.";
            }
            if (GUI.Button(new Rect(w.x + 264, y, 240, 34), "Mời vào môn phái", btn))
            {
                string reason; if (SectManager.Instance.Recruit(n, out reason)) talkMsg = "Ta nguyện theo đạo hữu!"; else talkMsg = reason;
            }
            y += 42;
            if (GUI.Button(new Rect(w.x + 16, y, 240, 34), "Giao đấu (khiêu chiến)", btn))
            {
                n.hostileToPlayer = true; n.target = pl.Combat; panel = Panel.None;
                EventBus.Log(n.npcName + " chấp nhận giao đấu!");
            }
            if (GUI.Button(new Rect(w.x + 264, y, 240, 34), "Tán gẫu (nghe tin đồn)", btn))
            {
                var news = FactionManager.Instance.newsFeed;
                talkMsg = news.Count > 0 ? news[news.Count - 1] : "Dạo này thiên hạ khá yên ổn.";
                n.memory.Remember(NPCController.PlayerId, MemoryType.Talked, 1f);
            }
            y += 42;
            if (GUI.Button(new Rect(w.x + 16, y, 240, 34), "Nhận nhiệm vụ", btn)) { string qmsg; QuestManager.Instance.Offer(n, out qmsg); talkMsg = qmsg; }
            if (GUI.Button(new Rect(w.x + 264, y, 240, 34), "Cửa hàng", btn)) { shopNpc = n; n.EnsureShop(TimeManager.Instance.Day); shopMsg = ""; panel = Panel.Shop; }
            y += 42;
            var teach = TeachableBy(n, pl);
            if (teach != null && GUI.Button(new Rect(w.x + 16, y, 488, 34), "Học " + teach.tenCongPhap + " (" + teach.giaHoc + " linh thạch)", btn))
            {
                if (FactionManager.Instance.GetStanding(n.factionId) < 30f && aff < 30f) talkMsg = "Ngươi chưa đủ thân tín để ta truyền công pháp (cần thiện cảm 30).";
                else if (pl.Progression.tierIndex < teach.minTier) talkMsg = "Cảnh giới của ngươi còn quá thấp (cần tầng " + (teach.minTier + 1) + ").";
                else if (!inv.SpendLinhThach(teach.giaHoc)) talkMsg = "Không đủ linh thạch.";
                else { pl.CongPhap.Learn(teach.id); talkMsg = "Hãy tu luyện cho tốt, đừng làm nhục môn phái."; }
            }
            y += 42;
            GUI.Label(new Rect(w.x + 16, y, 490, 60), "<color=#999>NPC ghi nhớ hành động của ngươi và chia sẻ tin đồn với nhau. Cứu người, tặng quà sẽ được nhớ ơn; giết người sẽ bị truy sát.</color>", small);
        }

        // ---------- Debug ----------
        void DrawDebug(PlayerController pl)
        {
            Rect w = new Rect(vw / 2 - 160, 120, 320, 330);
            GUI.Box(w, "", box);
            GUI.Label(new Rect(w.x + 12, w.y + 6, 300, 30), "DEBUG (F1)", title);
            float y = w.y + 44;
            if (GUI.Button(new Rect(w.x + 16, y, 288, 32), "+1000 tu vi", btn)) pl.Progression.AddExp(1000); y += 38;
            if (GUI.Button(new Rect(w.x + 16, y, 288, 32), "Đầy tu vi (sẵn sàng đột phá)", btn)) pl.Progression.AddExp(pl.Progression.ExpRequired); y += 38;
            if (GUI.Button(new Rect(w.x + 16, y, 288, 32), "Tốc độ tu luyện x10 (bật/tắt)", btn)) pl.Progression.speedCheat = pl.Progression.speedCheat > 1f ? 1f : 10f; y += 38;
            if (GUI.Button(new Rect(w.x + 16, y, 288, 32), "Thời gian game x10 (bật/tắt)", btn)) TimeManager.Instance.speedMultiplier = TimeManager.Instance.speedMultiplier > 1f ? 1f : 10f; y += 38;
            if (GUI.Button(new Rect(w.x + 16, y, 288, 32), "+5000 linh thạch", btn)) pl.Inventory.AddLinhThach(5000); y += 38;
            if (GUI.Button(new Rect(w.x + 16, y, 288, 32), "Hồi đầy HP/Linh lực", btn)) pl.Combat.Health.FillAll(); y += 38;
            if (GUI.Button(new Rect(w.x + 16, y, 288, 32), "Xóa file save", btn)) SaveSystem.DeleteSave();
        }

        CongPhapData TeachableBy(NPCController n, PlayerController pl)
        {
            if (string.IsNullOrEmpty(n.factionId)) return null;
            foreach (var cp in GameDatabase.Instance.congPhap)
                if (cp.factionId == n.factionId && !pl.CongPhap.Has(cp.id)) return cp;
            return null;
        }

        void PanelFrame(string titleText, out Rect w)
        {
            w = new Rect(vw / 2 - 330, 60, 660, 580);
            GUI.Box(w, "", box);
            GUI.Label(new Rect(w.x + 12, w.y + 6, 450, 30), titleText, title);
            if (GUI.Button(new Rect(w.xMax - 90, w.y + 6, 80, 30), "[X] Đóng", btn)) panel = Panel.None;
        }

        void DrawCongPhap(PlayerController pl)
        {
            Rect w; PanelFrame("CÔNG PHÁP", out w);
            var cps = pl.CongPhap; float y = w.y + 46;
            GUI.Label(new Rect(w.x + 16, y - 6, 630, 24), "Công pháp vận hành tăng tốc tu luyện, chỉ số và cho thêm một kỹ năng. Học từ trưởng lão môn phái, bí tịch hoặc Bí Cảnh.", small);
            y += 30;
            foreach (var cp in GameDatabase.Instance.congPhap)
            {
                bool has = cps.Has(cp.id), active = cps.activeId == cp.id;
                GUI.Box(new Rect(w.x + 10, y, 640, 62), "", box);
                var sb = new StringBuilder();
                sb.Append("<b><color=" + RarityColor(cp.phamCap) + ">" + cp.tenCongPhap + "</color></b> · " + cp.element + " · tu luyện +" + Mathf.RoundToInt(cp.expBonus * 100f) + "%");
                if (!string.IsNullOrEmpty(cp.skillId)) { var sk = GameDatabase.Instance.GetSkill(cp.skillId); if (sk != null) sb.Append(" · kỹ năng: " + sk.tenSkill); }
                sb.Append("\n");
                foreach (var b2 in cp.bonuses) sb.Append(ItemRoller.StatText(b2) + "  ");
                sb.Append(has ? "" : "<color=#aaa>Yêu cầu tầng " + (cp.minTier + 1) + (cp.giaHoc > 0 ? " · học: " + cp.giaHoc + " linh thạch" : "") + "</color>");
                GUI.Label(new Rect(w.x + 16, y + 2, 500, 58), sb.ToString(), small);
                if (has && !active && GUI.Button(new Rect(w.x + 540, y + 14, 100, 32), "Vận hành", btn)) cps.Activate(cp.id);
                if (active) GUI.Label(new Rect(w.x + 540, y + 18, 100, 28), "<color=#8f8>Đang dùng</color>", small);
                if (!has) GUI.Label(new Rect(w.x + 540, y + 18, 100, 28), "<color=#888>Chưa học</color>", small);
                y += 66;
            }
        }

        void DrawQuest(PlayerController pl)
        {
            Rect w; PanelFrame("NHIỆM VỤ (J)", out w);
            var qm = QuestManager.Instance; float y = w.y + 46;
            if (qm.active.Count == 0) GUI.Label(new Rect(w.x + 16, y, 620, 60), "Chưa có nhiệm vụ. Hãy nói chuyện (G) với tu sĩ gần đó và chọn «Nhận nhiệm vụ».", label);
            foreach (var q in new List<QuestData>(qm.active))
            {
                int prog = qm.ProgressOf(q); bool done = qm.IsComplete(q);
                GUI.Box(new Rect(w.x + 10, y, 640, 90), "", box);
                string rw = "+" + q.rewardLinhThach + " linh thạch, +" + Mathf.RoundToInt(q.rewardExp) + " tu vi" + (string.IsNullOrEmpty(q.rewardItemId) ? "" : ", vật phẩm") + (string.IsNullOrEmpty(q.rewardCongPhapId) ? "" : ", <color=#ffd24a>công pháp</color>");
                GUI.Label(new Rect(w.x + 16, y + 2, 500, 86), "<b>" + q.title + "</b> (từ " + q.giverName + ")\n" + q.desc + "\nTiến độ: <color=" + (done ? "#8f8" : "#ddd") + ">" + prog + "/" + q.amount + "</color>\nThưởng: " + rw, small);
                if (GUI.Button(new Rect(w.x + 530, y + 10, 110, 32), done ? "Nhận thưởng" : "Chưa xong", btn) && done) qm.Claim(q);
                if (GUI.Button(new Rect(w.x + 530, y + 48, 110, 28), "Bỏ", btn)) qm.Abandon(q);
                y += 96;
            }
        }

        void DrawTerritory(PlayerController pl)
        {
            Rect w; PanelFrame("LÃNH THỔ (L)", out w);
            var tm = TerritoryManager.Instance; float y = w.y + 46;
            GUI.Label(new Rect(w.x + 16, y - 6, 630, 48), "Các môn phái tranh giành địa bàn. Có môn phái và ≥3 đệ tử, đứng trong vùng đối phương rồi bấm Công thành (" + TerritoryManager.SiegeCost + " linh thạch). Địa bàn của ngươi cho thu nhập mỗi ngày.", small);
            y += 50;
            foreach (var r in GameDatabase.Instance.regions)
            {
                string oid = tm.OwnerOf(r.id);
                bool mine = oid == "player_sect";
                GUI.Box(new Rect(w.x + 10, y, 640, 54), "", box);
                GUI.Label(new Rect(w.x + 16, y + 2, 500, 50), "<b>" + r.tenVung + "</b> · " + r.canhGioiDeNghi + " · linh khí x" + r.linhKhiMultiplier.ToString("0.0") + "\nChủ: <color=" + (mine ? "#ffd24a" : "#ddd") + ">" + tm.OwnerName(r.id) + "</color>", small);
                string reason; bool can = tm.CanSiege(r.id, out reason);
                if (!mine && !string.IsNullOrEmpty(oid))
                {
                    if (GUI.Button(new Rect(w.x + 520, y + 10, 120, 32), "Công thành", btn)) tm.StartSiege(r.id);
                    if (!can) GUI.Label(new Rect(w.x + 340, y + 30, 180, 22), "<color=#f99>" + reason + "</color>", small);
                }
                y += 58;
            }
        }

        void DrawShop(PlayerController pl)
        {
            if (shopNpc == null || !shopNpc.Combat.IsAlive) { panel = Panel.None; return; }
            Rect w; PanelFrame("CỬA HÀNG — " + shopNpc.npcName, out w);
            float y = w.y + 46;
            GUI.Label(new Rect(w.x + 16, y - 6, 630, 24), "Linh thạch của ngươi: <color=#ffd24a>" + pl.Inventory.linhThach + "</color>   " + shopMsg, small);
            y += 26;
            foreach (var e in shopNpc.shop)
            {
                var it = e.slot.Item; if (it == null) continue;
                GUI.Box(new Rect(w.x + 10, y, 640, 78), "", box);
                var sb = new StringBuilder();
                sb.AppendLine("<b><color=" + RarityColor(it.doHiem) + ">" + it.tenItem + "</color></b>" + (e.slot.count > 1 ? " x" + e.slot.count : "") + " — " + it.moTa);
                foreach (var b2 in it.bonuses) sb.Append(ItemRoller.StatText(b2) + "  ");
                foreach (var b2 in e.slot.affixes) sb.Append("<color=#8cf>" + ItemRoller.StatText(b2) + "</color>  ");
                if (e.slot.socketCap > 0) sb.Append("◇ x" + e.slot.socketCap);
                GUI.Label(new Rect(w.x + 16, y + 2, 520, 74), sb.ToString(), small);
                if (e.sold) GUI.Label(new Rect(w.x + 540, y + 24, 100, 28), "<color=#888>Đã bán</color>", small);
                else if (GUI.Button(new Rect(w.x + 540, y + 20, 100, 36), "Mua " + e.price, btn)) { string m; shopNpc.Buy(e, pl.Inventory, out m); shopMsg = m; }
                y += 82;
            }
            if (GUI.Button(new Rect(w.x + 16, w.yMax - 44, 160, 32), "« Quay lại", btn)) { talkNpc = shopNpc; panel = Panel.Talk; }
        }

        void DrawEnding()
        {
            var old = GUI.color; GUI.color = new Color(0.05f, 0.04f, 0.1f, 0.88f); GUI.DrawTexture(new Rect(0, 0, vw, vh), Texture2D.whiteTexture); GUI.color = old;
            var gs = GameManager.Instance.state;
            GUI.Label(new Rect(vw / 2 - 300, vh / 2 - 150, 600, 220), "<size=36><color=#ffe680>PHI THĂNG THÀNH CÔNG</color></size>\n\nThiên kiếp cuối cùng đã qua, ngươi bước vào tiên giới.\nSố lần phi thăng: " + gs.phiThang + " · Đạo Vận: " + gs.daoVan + "\n\nTái sinh vào kiếp mới (New Game+) với Đạo Vận tăng thêm 50.", center);
            if (GUI.Button(new Rect(vw / 2 - 120, vh / 2 + 90, 240, 44), "TÁI SINH (NEW GAME+)", btn)) GameManager.Instance.RestartAfterAscend();
        }

        void DrawDeath()
        {
            var old = GUI.color; GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(0, 0, vw, vh), Texture2D.whiteTexture); GUI.color = old;
            var gs = GameManager.Instance.state;
            GUI.Label(new Rect(vw / 2 - 250, vh / 2 - 110, 500, 150), "<size=34><color=#ff6666>THÂN TỬ ĐẠO TIÊU</color></size>\n\nLuân hồi giữ lại 15% tu vi và cộng Đạo Vận.\nĐạo Vận hiện có: " + gs.daoVan + " · Luân hồi: " + gs.luanHoiCount, center);
            if (GUI.Button(new Rect(vw / 2 - 100, vh / 2 + 50, 200, 44), "LUÂN HỒI", btn)) GameManager.Instance.Reincarnate();
        }
    }
}
