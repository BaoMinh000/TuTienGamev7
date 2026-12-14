using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TuTien.EditorTools
{
    /// <summary>
    /// Menu "Tu Tien": công cụ dựng material, dữ liệu, scene, animator và danh mục nhân vật.
    /// Mục 0 (Setup All) CHỈ tạo phần còn thiếu. Mọi lệnh có thể GHI ĐÈ (mục 2, 3, 4) đều ghi rõ trong tên menu và hỏi xác nhận.
    /// </summary>
    public static class TuTienEditorTools
    {
        const string Root = "Assets/_Project";
        const string SoRoot = Root + "/ScriptableObjects";
        const string ScenePath = Root + "/Scenes/Prototype_Scene.unity";
        const string DbPath = Root + "/Resources/GameDatabase.asset";

        // ------------------------------------------------------------------ 0. Setup All (an toàn)
        [MenuItem("Tu Tien/0. Setup All (an toàn - chỉ tạo phần còn thiếu)")]
        public static void SetupAll()
        {
            if (!EditorUtility.DisplayDialog("Tu Tien - Setup All",
                "Lệnh này CHỈ tạo những gì còn thiếu: material nền, dữ liệu, animator nhân vật, danh mục nhân vật, scene.\n" +
                "Dữ liệu, animator và scene đã có sẽ được GIỮ NGUYÊN.", "Tiếp tục", "Hủy")) return;

            var log = new StringBuilder();
            CreateBaseMaterial();
            log.AppendLine("• Material nền: OK");

            if (!File.Exists(DbPath)) { GenerateDataInternal(); log.AppendLine("• Đã tạo dữ liệu ScriptableObject"); }
            else log.AppendLine("• Dữ liệu ScriptableObject đã có: giữ nguyên");

            log.AppendLine("• Animator nhân vật: " + TuTienCharacterSetup.BuildMissingAnimators());
            log.AppendLine("• Danh mục nhân vật: " + TuTienCharacterSetup.UpdateCatalog());

            if (!File.Exists(ScenePath)) { BuildPrototypeSceneInternal(); log.AppendLine("• Đã tạo Prototype_Scene"); }
            else { EnsureSceneInBuildSettings(); log.AppendLine("• Prototype_Scene đã có: giữ nguyên"); }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Tu Tien - Setup All", log.ToString() + "\nMở Prototype_Scene và nhấn Play.", "OK");
        }

        // ------------------------------------------------------------------ 1. Material
        [MenuItem("Tu Tien/1. Tạo Material nền")]
        public static void CreateBaseMaterial()
        {
            Folder(Root + "/Resources/Materials");
            string path = Root + "/Resources/Materials/TuTien_Base.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Shader sh = GraphicsSettings.currentRenderPipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : null;
            if (sh == null) sh = Shader.Find("Standard");
            AssetDatabase.CreateAsset(new Material(sh), path);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ 2. Dữ liệu
        [MenuItem("Tu Tien/2. Tạo lại dữ liệu ScriptableObject (GHI ĐÈ)")]
        public static void GenerateData()
        {
            if (File.Exists(DbPath) &&
                !EditorUtility.DisplayDialog("Ghi đè dữ liệu?",
                    "Dữ liệu đã tồn tại. Tạo lại sẽ XÓA mọi chỉnh sửa của bạn trong ScriptableObjects (cảnh giới, linh căn, skill, vật phẩm...) " +
                    "và trả về giá trị mặc định trong code.\n\nTiếp tục?", "Ghi đè", "Hủy")) return;
            GenerateDataInternal();
        }

        static void GenerateDataInternal()
        {
            GameDatabase.ResetCache();
            var db = DefaultGameData.CreateDatabase();
            Folder(SoRoot + "/Cultivation/CanhGioi"); Folder(SoRoot + "/Cultivation/LinhCan");
            Folder(SoRoot + "/Combat/Skills"); Folder(SoRoot + "/Items"); Folder(SoRoot + "/LinhThu");
            Folder(SoRoot + "/Factions"); Folder(SoRoot + "/Regions"); Folder(SoRoot + "/CongPhap"); Folder(Root + "/Resources");

            for (int i = 0; i < db.canhGioi.Length; i++) Save(db.canhGioi[i], SoRoot + "/Cultivation/CanhGioi/" + db.canhGioi[i].name + ".asset");
            for (int i = 0; i < db.linhCan.Length; i++) Save(db.linhCan[i], SoRoot + "/Cultivation/LinhCan/" + db.linhCan[i].name + ".asset");
            for (int i = 0; i < db.skills.Length; i++) Save(db.skills[i], SoRoot + "/Combat/Skills/" + db.skills[i].name + ".asset");
            for (int i = 0; i < db.items.Length; i++) Save(db.items[i], SoRoot + "/Items/" + db.items[i].name + ".asset");
            for (int i = 0; i < db.linhThu.Length; i++) Save(db.linhThu[i], SoRoot + "/LinhThu/" + db.linhThu[i].name + ".asset");
            for (int i = 0; i < db.factions.Length; i++) Save(db.factions[i], SoRoot + "/Factions/" + db.factions[i].name + ".asset");
            for (int i = 0; i < db.regions.Length; i++) Save(db.regions[i], SoRoot + "/Regions/" + db.regions[i].name + ".asset");
            for (int i = 0; i < db.congPhap.Length; i++) Save(db.congPhap[i], SoRoot + "/CongPhap/" + db.congPhap[i].name + ".asset");
            if (File.Exists(DbPath)) AssetDatabase.DeleteAsset(DbPath);
            AssetDatabase.CreateAsset(db, DbPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            GameDatabase.ResetCache();
            Debug.Log("[TuTien] Đã tạo dữ liệu tại " + SoRoot);
        }

        // ------------------------------------------------------------------ 3. Scene
        [MenuItem("Tu Tien/3. Dựng lại Prototype Scene (GHI ĐÈ)")]
        public static void BuildPrototypeScene()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Ghi đè scene?",
                    "Prototype_Scene đã tồn tại. Dựng lại sẽ XÓA mọi thiết lập trong scene (prefab đã kéo vào WorldBootstrap, ánh sáng, v.v.).\n\nTiếp tục?",
                    "Ghi đè", "Hủy")) return;
            BuildPrototypeSceneInternal();
        }

        static void BuildPrototypeSceneInternal()
        {
            Folder(Root + "/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0, 9, -9); camGo.transform.rotation = Quaternion.Euler(35, 0, 0);

            var light = new GameObject("Directional Light");
            var l = light.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.1f; l.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground"; ground.transform.position = new Vector3(0, -0.5f, 0); ground.transform.localScale = new Vector3(400, 1, 400);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Resources/Materials/TuTien_Base.mat");
            if (mat != null)
            {
                var gm = new Material(mat); gm.color = new Color(0.35f, 0.5f, 0.3f);
                AssetDatabase.CreateAsset(gm, Root + "/Resources/Materials/Ground.mat");
                ground.GetComponent<Renderer>().sharedMaterial = gm;
            }

            var boot = new GameObject("WorldBootstrap"); boot.AddComponent<WorldBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[TuTien] Đã tạo scene " + ScenePath);
        }

        /// <summary>Scene đã có nhưng chưa nằm trong Build Settings thì thêm vào (không đụng nội dung scene).</summary>
        static void EnsureSceneInBuildSettings()
        {
            foreach (var s in EditorBuildSettings.scenes) if (s.path == ScenePath) return;
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes) { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = list.ToArray();
        }

        // Mục 4 (Animator) và 5 (Danh mục nhân vật) nằm trong TuTienCharacterSetup.

        // ------------------------------------------------------------------ Khác
        [MenuItem("Tu Tien/Mở thư mục save")]
        public static void OpenSaveFolder() { EditorUtility.RevealInFinder(Application.persistentDataPath); }

        [MenuItem("Tu Tien/Cấu hình Android (Player Settings)")]
        public static void ConfigureAndroid()
        {
            var target = NamedBuildTarget.Android;
            PlayerSettings.companyName = "TuTienStudio";
            PlayerSettings.productName = "Thien Hai Tu Tien";
            PlayerSettings.SetApplicationIdentifier(target, "com.tutienstudio.thienhai");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Debug.Log("[TuTien] Đã cấu hình Android: Landscape, IL2CPP, ARM64, minSdk 26.");
        }

        static void Save(Object o, string path)
        {
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(o, path);
        }

        static void Folder(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
