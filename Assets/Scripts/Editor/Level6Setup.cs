#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrafficTown2D.Level6;

namespace TrafficTown2D.Editor
{
    /// <summary>
    /// Editor menu/auto-run setup for Level 6 that delegates scene construction
    /// to <see cref="Level6Bootstrap"/> so Editor-baked and runtime scenes stay identical.
    /// </summary>
    public static class Level6Setup
    {
        private const string Level6ScenePath = "Assets/Scenes/Level6.unity";
        private const string AutoRunPrefKey = "TrafficTown_Level6_AutoSetup_v5";

        [InitializeOnLoadMethod]
        private static void AutoSetupOnce()
        {
            if (!EditorPrefs.GetBool(AutoRunPrefKey, false))
            {
                EditorPrefs.SetBool(AutoRunPrefKey, true);
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlaying)
                    {
                        Debug.Log("[Level6Setup] Auto-generating Level 6 scene on compile...");
                        SetupLevel6();
                    }
                };
            }
        }

        [MenuItem("TrafficTown/Setup Level 6")]
        public static void SetupLevel6()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play Mode before running TrafficTown -> Setup Level 6.");
                return;
            }

            EnsureAssetFolders();

            Scene level6Scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(level6Scene, Level6ScenePath);

            GameObject bootObj = GameObject.Find("Level6Bootstrap");
            if (bootObj == null) bootObj = new GameObject("Level6Bootstrap");
            if (bootObj.GetComponent<Level6Bootstrap>() == null) bootObj.AddComponent<Level6Bootstrap>();

            Level6Bootstrap.EnsureLevel6Scene();

            BuildSettingsUtility.EnsureAllScenesInBuildSettings();

            EditorSceneManager.MarkSceneDirty(level6Scene);
            EditorSceneManager.SaveScene(level6Scene);
            Debug.Log("[Level6Setup] Successfully built Level 6 -- Extreme Road Conditions (v4)");
        }

        private static void EnsureAssetFolders()
        {
            string[] folders = { "Assets/Scenes", "Assets/JSON", "Assets/Materials" };
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            }
        }
    }
}
#endif
