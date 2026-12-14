using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>Dựng Animator Controller nam/nữ từ pack Kevin Iglesias và danh mục nhân vật.</summary>
    [InitializeOnLoad]
    public static class TuTienCharacterSetup
    {
        const string Root = "Assets/_Project";
        const string AnimDir = Root + "/Resources/Animators";
        const string CatalogPath = Root + "/Resources/" + CharacterCatalog.ResourceName + ".asset";
        const string ClipRoot = "Assets/Kevin Iglesias/Human Animations/Animations";

        static string ControllerPath(string sex) { return AnimDir + "/TuTien_Human_" + sex + ".controller"; }

        // Tự chạy một lần sau khi mở project nếu còn thiếu asset (chỉ tạo phần thiếu, không hỏi, không ghi đè)
        static TuTienCharacterSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                BuildMissingAnimators();
                if (!File.Exists(CatalogPath)) UpdateCatalog();
            };
        }

        /// <summary>Chỉ dựng controller còn thiếu; controller đã có (kể cả bạn đã chỉnh tay) được giữ nguyên. Trả về tóm tắt.</summary>
        public static string BuildMissingAnimators()
        {
            var missing = new List<string>();
            foreach (var sex in new[] { "M", "F" }) if (!File.Exists(ControllerPath(sex))) missing.Add(sex);
            if (missing.Count == 0) return "đã có đủ, giữ nguyên";
            if (!AssetDatabase.IsValidFolder(ClipRoot)) return "bỏ qua (không thấy pack Kevin Iglesias tại " + ClipRoot + ")";

            Directory.CreateDirectory(AnimDir);
            AssetDatabase.Refresh();
            foreach (var sex in missing) Build(sex);
            AssetDatabase.SaveAssets();
            return "đã dựng " + string.Join(", ", missing.ToArray());
        }

        [MenuItem("Tu Tien/4. Dựng lại Animator nhân vật (GHI ĐÈ)")]
        public static void RebuildAnimators()
        {
            if (!AssetDatabase.IsValidFolder(ClipRoot))
            {
                EditorUtility.DisplayDialog("Dựng Animator", "Không thấy pack Kevin Iglesias tại:\n" + ClipRoot, "OK");
                return;
            }
            if ((File.Exists(ControllerPath("M")) || File.Exists(ControllerPath("F"))) &&
                !EditorUtility.DisplayDialog("Ghi đè Animator?",
                    "Dựng lại sẽ XÓA mọi chỉnh sửa tay của bạn trong TuTien_Human_M và TuTien_Human_F (clip, transition, tham số...).\n\nTiếp tục?",
                    "Ghi đè", "Hủy")) return;

            Directory.CreateDirectory(AnimDir);
            AssetDatabase.Refresh();
            Build("M");
            Build("F");
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Dựng Animator", "Đã dựng lại TuTien_Human_M và TuTien_Human_F.", "OK");
        }

        static AnimationClip LoadClip(string file)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ClipRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != file) continue;
                return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            }
            return null;
        }

        static AnimationClip Clip(string sex, string action)
        {
            var c = LoadClip("Human" + sex + "@" + action) ?? LoadClip("HumanM@" + action);
            if (c == null) Debug.LogWarning("[TuTien] Không tìm thấy clip " + action + " (" + sex + ")");
            return c;
        }

        /// <summary>Clip ngồi thiền do bạn tự thêm vào Assets/_Project/Animations (tên chứa "Meditat" hoặc "Sit").</summary>
        static AnimationClip FindMeditateClip()
        {
            var dir = Root + "/Animations";
            if (!AssetDatabase.IsValidFolder(dir)) return null;
            foreach (var guid in AssetDatabase.FindAssets("", new[] { dir }))
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>())
                    if (!c.name.StartsWith("__preview") && (c.name.ToLower().Contains("meditat") || c.name.ToLower().Contains("sit"))) return c;
            return null;
        }

        static void Build(string sex)
        {
            string path = AnimDir + "/TuTien_Human_" + sex + ".controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter(new AnimatorControllerParameter { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            foreach (var t in new[] { "Jump", "Attack", "Cast", "CastArea", "Hit" }) ac.AddParameter(t, AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            var meditateClip = FindMeditateClip();
            if (meditateClip != null) ac.AddParameter("Meditate", AnimatorControllerParameterType.Bool);

            BlendTree tree;
            var loco = ac.CreateBlendTreeInController("Locomotion", out tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip(sex, "Idle01"), 0f);
            tree.AddChild(Clip(sex, "Walk01_Forward"), 2.5f);
            tree.AddChild(Clip(sex, "Run01_Forward"), 5f);

            var sm = ac.layers[0].stateMachine;
            sm.defaultState = loco;

            var jump = State(sm, "Jump", Clip(sex, "Jump01"), 1f);
            var fallState = State(sm, "Fall", Clip(sex, "Fall01"), 1f);
            Link(loco.AddTransition(jump), false, 0f).AddCondition(AnimatorConditionMode.If, 0, "Jump");
            Link(jump.AddTransition(loco), true, 0.35f).AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            Link(jump.AddTransition(fallState), true, 0.8f).AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            Link(fallState.AddTransition(loco), false, 0f).AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

            var death = State(sm, "Death", Clip(sex, "Death01"), 1f);
            var toDeath = Link(sm.AddAnyStateTransition(death), false, 0f);
            toDeath.canTransitionToSelf = false;
            toDeath.AddCondition(AnimatorConditionMode.If, 0, "Dead");
            Link(death.AddTransition(loco), false, 0f).AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");

            Action(sm, loco, "Attack", Clip(sex, "Attack1H01_R"), 1.5f);
            Action(sm, loco, "Cast", Clip(sex, "MagicAttackDirect2H01"), 1.5f);
            Action(sm, loco, "CastArea", Clip(sex, "MagicAttackOmni01"), 1.3f);
            Action(sm, loco, "Hit", Clip(sex, "CombatDamage01"), 1.4f);

            if (meditateClip != null)
            {
                var med = State(sm, "Meditate", meditateClip, 1f);
                Link(loco.AddTransition(med), false, 0f).AddCondition(AnimatorConditionMode.If, 0, "Meditate");
                Link(med.AddTransition(loco), false, 0f).AddCondition(AnimatorConditionMode.IfNot, 0, "Meditate");
            }
            EditorUtility.SetDirty(ac);
            Debug.Log("[TuTien] Đã dựng " + path);
        }

        static AnimatorState State(AnimatorStateMachine sm, string name, Motion motion, float speed)
        {
            var s = sm.AddState(name);
            s.motion = motion;
            s.speed = speed;
            return s;
        }

        static AnimatorStateTransition Link(AnimatorStateTransition t, bool hasExit, float exitTime)
        {
            t.hasExitTime = hasExit;
            t.exitTime = exitTime;
            t.hasFixedDuration = true;
            t.duration = 0.12f;
            return t;
        }

        /// <summary>Động tác một lần: vào từ Any State, hết clip (hoặc đang chạy) thì về Locomotion.</summary>
        static void Action(AnimatorStateMachine sm, AnimatorState loco, string trigger, AnimationClip clip, float speed)
        {
            var s = State(sm, trigger, clip, speed);
            var enter = Link(sm.AddAnyStateTransition(s), false, 0f);
            enter.canTransitionToSelf = true;
            enter.AddCondition(AnimatorConditionMode.If, 0, trigger);
            enter.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Link(s.AddTransition(loco), true, 0.9f);
            Link(s.AddTransition(loco), true, 0.45f).AddCondition(AnimatorConditionMode.Greater, 1f, "Speed");
        }

        // ---------- Danh mục nhân vật ----------
        [MenuItem("Tu Tien/5. Cập nhật danh mục nhân vật (quét model)")]
        public static void BuildCatalog()
        {
            string msg = UpdateCatalog();
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CatalogPath);
            if (catalog != null) { Selection.activeObject = catalog; EditorGUIUtility.PingObject(catalog); }
            EditorUtility.DisplayDialog("Danh mục nhân vật",
                msg + "\n\nMở asset để kiểm tra Giới tính, Chiều cao, Animator riêng của từng model. " +
                "Muốn thêm model: bỏ vào " + Root + "/Prefabs/Player rồi chạy lại mục này, hoặc bấm + trong danh sách Entries.", "OK");
        }

        /// <summary>Quét thư mục Prefabs, chỉ THÊM model chưa có (không xóa, không sửa mục đã có). Trả về tóm tắt.</summary>
        public static string UpdateCatalog()
        {
            Directory.CreateDirectory(Root + "/Resources");
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CharacterCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            int before = catalog.entries.Count;
            Scan(catalog, Root + "/Prefabs/Player", "t:Prefab", true, false);
            Scan(catalog, Root + "/Prefabs/NPC", "t:Prefab", false, true);

            // Thiếu giới nào thì cho người chơi dùng tạm prefab NPC, sau đó mới tới FBX
            foreach (Gender g in new[] { Gender.Nam, Gender.Nu })
            {
                if (catalog.HasGender(g)) continue;
                var npc = catalog.entries.Find(e => e != null && e.prefab != null && e.gender == g);
                if (npc != null) npc.playable = true;
                else Scan(catalog, Root + "/Prefabs/Player", "t:Model", true, false, g);
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            int playable = catalog.entries.Count(e => e != null && e.prefab != null && e.playable);
            string msg = "đã quét, thêm " + (catalog.entries.Count - before) + " mục mới (tổng " + catalog.entries.Count + " mục, " + playable + " chọn được cho người chơi)";
            Debug.Log("[TuTien] Danh mục nhân vật: " + msg + " tại " + CatalogPath);
            return msg;
        }

        static void Scan(CharacterCatalog catalog, string folder, string filter, bool playable, bool npc, Gender? only = null)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            foreach (var guid in AssetDatabase.FindAssets(filter, new[] { folder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab == null || catalog.entries.Exists(e => e != null && e.prefab == prefab)) continue;
                if (only.HasValue && CharacterCatalog.GuessGender(prefab.name) != only.Value) continue;
                catalog.entries.Add(CharacterCatalog.EntryFor(prefab, playable, npc));
            }
        }
    }
}
