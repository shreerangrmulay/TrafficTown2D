#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TrafficTown2D.Editor
{
    public static class BatchSceneBake
    {
        public static void BakeLevels789()
        {
            Debug.Log("[BatchSceneBake] Starting bake for Level 7...");
            Level7Setup.SetupLevel7();
            Debug.Log("[BatchSceneBake] Level 7 baked successfully.");

            Debug.Log("[BatchSceneBake] Starting bake for Level 8...");
            Level8Setup.SetupLevel8();
            Debug.Log("[BatchSceneBake] Level 8 baked successfully.");

            Debug.Log("[BatchSceneBake] Starting bake for Level 9...");
            Level9Setup.SetupLevel9();
            Debug.Log("[BatchSceneBake] Level 9 baked successfully.");

            Debug.Log("[BatchSceneBake] ALL LEVELS 7, 8, 9 BAKED SUCCESSFULLY!");
        }

        public static void BakeLevels11To14()
        {
            Debug.Log("[BatchSceneBake] Starting bake for Level 11...");
            Level11Setup.SetupLevel11();
            Debug.Log("[BatchSceneBake] Starting bake for Level 12...");
            Level12Setup.SetupLevel12();
            Debug.Log("[BatchSceneBake] Starting bake for Level 13...");
            Level13Setup.SetupLevel13();
            Debug.Log("[BatchSceneBake] Starting bake for Level 14...");
            Level14Setup.SetupLevel14();
            Debug.Log("[BatchSceneBake] ALL LEVELS 11, 12, 13, 14 BAKED SUCCESSFULLY!");
        }

        public static void VerifyAllLevels()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== Build Settings Audit ===");
            var buildScenes = EditorBuildSettings.scenes;
            for (int i = 0; i < buildScenes.Length; i++)
            {
                bool exists = System.IO.File.Exists(buildScenes[i].path);
                sb.AppendLine($"[{i}] enabled={buildScenes[i].enabled} exists={exists} path={buildScenes[i].path}");
            }

            sb.AppendLine("\n=== Scene Health Audit (Level1..Level14) ===");
            for (int lvl = 1; lvl <= 14; lvl++)
            {
                string path = $"Assets/Scenes/Level{lvl}.unity";
                if (!System.IO.File.Exists(path))
                {
                    sb.AppendLine($"Level{lvl}: MISSING SCENE FILE");
                    continue;
                }

                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
                int missingScripts = 0;
                int camCount = 0;
                int urpCamCount = 0;
                int audioListenerCount = 0;
                int esCount = 0;
                int canvasCount = 0;
                var roots = scene.GetRootGameObjects();
                foreach (var root in roots)
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        if (t.GetComponent<Camera>() != null)
                        {
                            camCount++;
                            if (t.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() != null) urpCamCount++;
                        }
                        if (t.GetComponent<AudioListener>() != null) audioListenerCount++;
                        if (t.GetComponent<UnityEngine.EventSystems.EventSystem>() != null) esCount++;
                        if (t.GetComponent<Canvas>() != null) canvasCount++;
                    }
                }
                sb.AppendLine($"Level{lvl}: missingScripts={missingScripts}, cams={camCount}, urpCams={urpCamCount}, audioListeners={audioListenerCount}, eventSystems={esCount}, canvases={canvasCount}");
            }

            string outPath = "C:/Users/Shree/.gemini/antigravity/brain/7aa8c523-cd2c-4b6b-9699-1f7066407ee5/scratch/scene_audit.txt";
            System.IO.File.WriteAllText(outPath, sb.ToString());
            Debug.Log(sb.ToString());
        }
    }
}
#endif
