#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrafficTown2D.Level13;

namespace TrafficTown2D.Editor
{
    /// <summary>
    /// Editor baker for Level 13 — Two-Wheeler Advance Stop-Box & Free-Left Slip Lane.
    /// </summary>
    public static class Level13Setup
    {
        private const string ScenePath = "Assets/Scenes/Level13.unity";

        [MenuItem("TrafficTown/Setup Level 13")]
        public static void SetupLevel13()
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

            Level13Bootstrap.EnsureLevel13Scene();

            LevelSetupHelpers.AddSceneToBuild(ScenePath);
            BuildSettingsUtility.EnsureAllScenesInBuildSettings();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Level 13 (Advance Stop-Box & Free-Left Slip Lane) setup completed and saved to Assets/Scenes/Level13.unity.");
        }
    }
}
#endif
