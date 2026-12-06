#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrafficTown2D.Level11;

namespace TrafficTown2D.Editor
{
    /// <summary>
    /// Editor baker for Level 11 — Helmet, Pillion & Urban Speed Checkpoint.
    /// </summary>
    public static class Level11Setup
    {
        private const string ScenePath = "Assets/Scenes/Level11.unity";

        [MenuItem("TrafficTown/Setup Level 11")]
        public static void SetupLevel11()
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

            Level11Bootstrap.EnsureLevel11Scene();

            LevelSetupHelpers.AddSceneToBuild(ScenePath);
            BuildSettingsUtility.EnsureAllScenesInBuildSettings();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Level 11 (Helmet, Pillion & Urban Speed Checkpoint) setup completed and saved to Assets/Scenes/Level11.unity.");
        }
    }
}
#endif
