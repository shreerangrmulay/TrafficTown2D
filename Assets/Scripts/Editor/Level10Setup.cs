#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TrafficTown2D.Level10;

namespace TrafficTown2D.Editor
{
    /// <summary>
    /// Editor setup script for Level 10 — Railway Level Crossing Master.
    /// Bakes the 6-crossing Town-to-Rural road network, trains, AI, signage,
    /// player car, and Sticker HUD into Assets/Scenes/Level10.unity.
    /// </summary>
    public static class Level10Setup
    {
        private const string ScenePath = "Assets/Scenes/Level10.unity";

        [MenuItem("TrafficTown/Setup Level 10")]
        public static void SetupLevel10()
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

            Level10Bootstrap.EnsureLevel10Scene();

            LevelSetupHelpers.AddSceneToBuild(ScenePath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Level 10 (Railway Level Crossing Master) setup completed and saved to Assets/Scenes/Level10.unity.");
        }
    }
}
#endif
