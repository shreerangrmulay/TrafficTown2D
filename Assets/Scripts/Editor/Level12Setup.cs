#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrafficTown2D.Level12;

namespace TrafficTown2D.Editor
{
    /// <summary>
    /// Editor baker for Level 12 — No Lane-Splitting & Zig-Zag Discipline.
    /// </summary>
    public static class Level12Setup
    {
        private const string ScenePath = "Assets/Scenes/Level12.unity";

        [MenuItem("TrafficTown/Setup Level 12")]
        public static void SetupLevel12()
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

            Level12Bootstrap.EnsureLevel12Scene();

            LevelSetupHelpers.AddSceneToBuild(ScenePath);
            BuildSettingsUtility.EnsureAllScenesInBuildSettings();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Level 12 (No Lane-Splitting & Zig-Zag Discipline) setup completed and saved to Assets/Scenes/Level12.unity.");
        }
    }
}
#endif
