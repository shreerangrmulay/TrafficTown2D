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
    }
}
#endif
