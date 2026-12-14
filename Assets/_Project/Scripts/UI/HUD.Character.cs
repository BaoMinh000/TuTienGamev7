using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Màn hình tạo / đổi nhân vật: tên, giới tính (Nam / Nữ / Khác), ngoại hình, linh căn. Game tạm dừng trong lúc chọn.
    /// Khi tạo nhân vật mới có thể tung lại linh căn (tối đa <see cref="FreeRerolls"/> lần); đổi nhân vật về sau thì không.
    /// </summary>
    public partial class HUD
    {
        public const int FreeRerolls = 3;
        const float AutoRotateSpeed = 35f;   // độ / giây

        string draftName = "", draftId = "";
        Gender draftGender;
        bool creating;
        Vector2 modelScroll;
        Quaternion rotationBeforeCreator;

        // Xoay model: kéo thanh trượt hoặc để tự xoay
        float creatorYaw;
        bool autoRotate = true;

        // Tung lại linh căn
        int rerollsLeft;
        bool canReroll;
        static readonly System.Random rollRng = new System.Random();

        public void OpenCreator()
        {
            var pl = PlayerController.Instance;
            if (pl == null || CharacterCatalog.Active == null || creating) return;
            var st = GameManager.Instance.state;
            draftName = st.playerName == "Vô Danh" ? "" : st.playerName;
            draftGender = st.gender;
            if (draftGender == Gender.Khac && !CharacterCatalog.Active.HasGender(Gender.Khac)) draftGender = Gender.Nam;
            draftId = pl.Look != null ? pl.Look.id : "";
            creating = true;
            panel = Panel.Creator;
            PlayerController.InputLocked = true;
            PlayerController.StickInput = Vector2.zero;
            PlayerController.AttackHeld = false;
            Time.timeScale = 0f;
            rotationBeforeCreator = pl.transform.rotation;

            // Chỉ nhân vật còn "nguyên sơ" (mới tạo, chưa tu luyện, chưa luân hồi) mới được tung lại linh căn
            canReroll = !st.characterCreated && st.luanHoiCount == 0
                && pl.Progression.tierIndex == 0 && pl.Progression.lifetimeExp < 1.0;
            rerollsLeft = canReroll ? FreeRerolls : 0;
            autoRotate = true;

            var cam = ThirdPersonCamera.Instance;
            if (cam != null)
            {
                // Quay mặt về phía camera hiện tại rồi khóa khung nhìn
                Vector3 toCam = cam.transform.position - pl.transform.position; toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.01f) pl.transform.rotation = Quaternion.LookRotation(toCam);
                cam.SetPreview(true);
            }
            creatorYaw = pl.transform.eulerAngles.y;
            pl.GetComponent<CharacterAnimationController>().SetPreviewMode(true);
        }

        void CloseCreator(bool apply)
        {
            var pl = PlayerController.Instance;
            var st = GameManager.Instance.state;
            bool first = !st.characterCreated;
            if (apply)
            {
                st.playerName = string.IsNullOrEmpty(draftName.Trim()) ? "Vô Danh" : draftName.Trim();
                st.gender = draftGender;
                st.characterId = draftId;
                st.characterCreated = true;
            }
            pl.ApplySavedAppearance();
            pl.transform.rotation = rotationBeforeCreator;
            pl.GetComponent<CharacterAnimationController>().SetPreviewMode(false);
            if (ThirdPersonCamera.Instance != null) ThirdPersonCamera.Instance.SetPreview(false);
            Time.timeScale = 1f;
            PlayerController.InputLocked = false;
            creating = false;
            panel = Panel.None;
            if (apply && first)
            {
                helpTimer = 20f;
                var lc = pl.Combat.LinhCan.data;
                if (canReroll && rerollsLeft < FreeRerolls && lc != null)
                    EventBus.Log("Linh căn của ngươi: <color=#9ad>" + lc.tenLinhCan + "</color>");
                SaveSystem.Save();
            }
            canReroll = false;
        }

        void Preview(CharacterEntry entry)
        {
            draftId = entry.id;
            var pl = PlayerController.Instance;
            pl.SetAppearance(entry);
            pl.GetComponent<CharacterAnimationController>().SetPreviewMode(true);
        }

        /// <summary>Tung linh căn mới: cập nhật chỉ số, hồi đầy máu, đổi màu vòng hào quang và bộ kỹ năng.</summary>
        void RerollLinhCan(PlayerController pl)
        {
            if (!canReroll || rerollsLeft <= 0) return;
            var lc = LinhCanRoller.Roll(GameDatabase.Instance.linhCan, rollRng);
            if (lc == null) return;
            rerollsLeft--;
            pl.Combat.LinhCan.Assign(lc);
            pl.Combat.Health.FillAll();            // chỉ số đổi theo linh căn nên máu tối đa cũng đổi
            pl.InvalidateLoadout();                // kỹ năng cơ bản phụ thuộc hệ linh căn
            var aura = pl.transform.Find("AuraRing");
            if (aura != null)
            {
                var r = aura.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = Fx.MakeMaterial(lc.mau);
            }
        }

        void DrawCreator(PlayerController pl)
        {
            var catalog = CharacterCatalog.Active;
            var st = GameManager.Instance.state;
            bool existing = st.characterCreated;

            // Xoay model: tự xoay hoặc theo thanh trượt (dùng thời gian thật vì game đang tạm dừng)
            if (Event.current.type == EventType.Repaint)
            {
                if (autoRotate) creatorYaw = Mathf.Repeat(creatorYaw + AutoRotateSpeed * Time.unscaledDeltaTime, 360f);
                pl.transform.rotation = Quaternion.Euler(0f, creatorYaw, 0f);
            }

            Rect w = new Rect(30, 24, 390, 672);
            GUI.Box(w, "", box);
            GUI.Label(new Rect(w.x + 16, w.y + 10, 360, 30), existing ? "ĐỔI NHÂN VẬT" : "TẠO NHÂN VẬT", title);

            // ----- Đạo hiệu -----
            GUI.Label(new Rect(w.x + 16, w.y + 50, 200, 24), "Đạo hiệu", label);
            draftName = GUI.TextField(new Rect(w.x + 16, w.y + 76, 358, 34), draftName, 16);

            // ----- Giới tính: "Khác" chỉ hiện khi catalog có model riêng cho giới tính đó -----
            GUI.Label(new Rect(w.x + 16, w.y + 118, 200, 24), "Giới tính", label);
            int genderCount = catalog.HasGender(Gender.Khac) ? 3 : 2;
            float gw = genderCount == 3 ? 112f : 176f, gStep = genderCount == 3 ? 123f : 182f;
            for (int i = 0; i < genderCount; i++)
            {
                var g = (Gender)i;
                if (GUI.Toggle(new Rect(w.x + 16 + i * gStep, w.y + 144, gw, 38), draftGender == g, g.Label(), btn) && draftGender != g)
                {
                    draftGender = g;
                    var first = catalog.Resolve(null, g);
                    if (first != null) Preview(first);
                }
            }

            // ----- Ngoại hình -----
            GUI.Label(new Rect(w.x + 16, w.y + 190, 200, 24), "Ngoại hình", label);
            var list = catalog.Playable(draftGender);
            if (list.Count == 0) GUI.Label(new Rect(w.x + 16, w.y + 216, 358, 60), "Chưa có model cho giới tính này. Thêm vào Resources/CharacterCatalog.", small);
            modelScroll = GUI.BeginScrollView(new Rect(w.x + 16, w.y + 216, 362, 148), modelScroll, new Rect(0, 0, 340, list.Count * 46));
            for (int i = 0; i < list.Count; i++)
                if (GUI.Toggle(new Rect(0, i * 46, 340, 40), draftId == list[i].id, list[i].displayName, btn) && draftId != list[i].id)
                    Preview(list[i]);
            GUI.EndScrollView();

            var chosen = list.Find(x => x.id == draftId);
            if (chosen != null && !string.IsNullOrEmpty(chosen.description))
                GUI.Label(new Rect(w.x + 16, w.y + 368, 358, 44), chosen.description, small);

            // ----- Linh căn -----
            var lc = pl.Combat.LinhCan.data;
            if (lc != null)
            {
                string col = ColorUtility.ToHtmlStringRGB(lc.mau);
                GUI.Label(new Rect(w.x + 16, w.y + 416, 358, 72),
                    "Linh căn: <b><color=#" + col + ">" + lc.tenLinhCan + "</color></b> (" + lc.rarity + ")\n" + lc.moTa
                    + "\n<color=#9ad>Tu luyện x" + lc.tocDoTuLuyenMultiplier.ToString("0.0#") + "</color>", small);
            }
            if (canReroll)
            {
                GUI.enabled = rerollsLeft > 0;
                if (GUI.Button(new Rect(w.x + 16, w.y + 492, 358, 34), "Tung lại linh căn (còn " + rerollsLeft + ")", btn)) RerollLinhCan(pl);
                GUI.enabled = true;
            }
            else if (existing)
            {
                GUI.Label(new Rect(w.x + 16, w.y + 494, 358, 30), "Linh căn đã định từ lúc tạo nhân vật, không đổi được.", small);
            }

            // ----- Xoay model -----
            GUI.Label(new Rect(w.x + 16, w.y + 538, 60, 24), "Xoay", small);
            float newYaw = GUI.HorizontalSlider(new Rect(w.x + 66, w.y + 545, 200, 20), creatorYaw, 0f, 360f);
            if (!Mathf.Approximately(newYaw, creatorYaw)) { creatorYaw = newYaw; autoRotate = false; }
            autoRotate = GUI.Toggle(new Rect(w.x + 284, w.y + 536, 90, 30), autoRotate, "Tự xoay", btn);

            // ----- Xác nhận -----
            float by = w.y + w.height - 62;
            if (GUI.Button(new Rect(w.x + 16, by, existing ? 176 : 358, 46), existing ? "Lưu thay đổi" : "BẮT ĐẦU TU TIÊN", btn)) CloseCreator(true);
            else if (existing && GUI.Button(new Rect(w.x + 198, by, 176, 46), "Hủy", btn)) CloseCreator(false);
        }
    }
}
