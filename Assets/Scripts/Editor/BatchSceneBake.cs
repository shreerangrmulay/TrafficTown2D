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
    }
}
#endif
