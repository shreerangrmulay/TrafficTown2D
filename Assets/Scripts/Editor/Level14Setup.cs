#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrafficTown2D.Level14;

namespace TrafficTown2D.Editor
{
    /// <summary>
    /// Editor baker for Level 14 — Heavy Vehicle Blind-Spot ("No-Zone") & Right-Side Overtake.
    /// </summary>
    public static class Level14Setup
    {
        private const string ScenePath = "Assets/Scenes/Level14.unity";

        [MenuItem("TrafficTown/Setup Level 14")]
        public static void SetupLevel14()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play Mode first."); return; }
            LevelSetupHelpers.EnsureAssetFolders();

            Scene scene;
            try
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            catch
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            if (!scene.IsValid())
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null) Object.DestroyImmediate(roots[i]);
            }

            Level14Bootstrap.EnsureLevel14Scene();

            LevelSetupHelpers.AddSceneToBuild(ScenePath);
            BuildSettingsUtility.EnsureAllScenesInBuildSettings();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Level 14 (Heavy Vehicle Blind-Spot & Right Overtake) setup completed and saved to Assets/Scenes/Level14.unity.");
        }
    }
}
#endif
