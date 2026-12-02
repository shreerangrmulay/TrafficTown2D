using System;
using UnityEngine;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Configuration and coordinate definitions for Level 10's 6 sequential railway crossings.
    /// Ensures visual builders, minimap markers, and mission logic share a single source of truth.
    /// </summary>
    public static class Level10Layout
    {
        public const float RoadWidth = 7.4f;
        public const float LaneHalfOffset = 1.85f;
        public const float CurbOffset = 3.7f;
        public const float TownRoadX = 0f;
        public const float RuralRoadX = 28f;

        public const float CurveStartY = 230f;
        public const float CurveEndY = 278f;

        public const float Crossing1Y = 30f;
        public const float Crossing2Y = 92f;
        public const float Crossing3Y = 154f;
        public const float Crossing4Y = 216f;
        public const float Crossing5Y = 318f;
        public const float Crossing6Y = 382f;

        public const float TrackSpacingDouble = 3.6f;

        /// <summary>Returns the horizontal road centerline X for a given world Y coordinate.</summary>
        public static float GetRoadCenterXAtY(float y)
        {
            if (y <= CurveStartY) return TownRoadX;
            if (y >= CurveEndY) return RuralRoadX;
            float t = (y - CurveStartY) / (CurveEndY - CurveStartY);
            float smooth = t * t * (3f - 2f * t);
            return Mathf.Lerp(TownRoadX, RuralRoadX, smooth);
        }

        /// <summary>Returns road forward tangent angle (Z degrees) for heading guidance on the curve.</summary>
        public static float GetRoadHeadingAngleAtY(float y)
        {
            if (y <= CurveStartY || y >= CurveEndY) return 0f;
            float dy = 0.5f;
            float dx = GetRoadCenterXAtY(y + dy) - GetRoadCenterXAtY(y - dy);
            return -Mathf.Atan2(dx, dy * 2f) * Mathf.Rad2Deg;
        }
    }

    [Serializable]
    public class Level10MissionConfig
    {
        public int missionNumber;
        public string title;
        public string ruleTip;
        public string[] objectives;
        public float crossingY;
        public float roadCenterX;
        public float stopLineY;
        public float passCompleteY;
        public int rewardPoints;
    }

    public static class Level10MissionDatabase
    {
        public static Level10MissionConfig[] CreateDefaultMissions()
        {
            return new[]
            {
                new Level10MissionConfig
                {
                    missionNumber = 1,
                    title = "MANNED GATE & NO OVERTAKING",
                    ruleTip = "RULE: Never overtake on double-yellow lines near a railway crossing.",
                    objectives = new[]
                    {
                        "Stay in your lane & stop behind the white line",
                        "Wait for train, lights OFF & gates fully upright",
                        "Cross Crossing 10-A cleanly"
                    },
                    crossingY = Level10Layout.Crossing1Y,
                    roadCenterX = Level10Layout.TownRoadX,
                    stopLineY = Level10Layout.Crossing1Y - 4.5f,
                    passCompleteY = Level10Layout.Crossing1Y + 6.5f,
                    rewardPoints = 30
                },
                new Level10MissionConfig
                {
                    missionNumber = 2,
                    title = "DON'T BLOCK THE BOX",
                    ruleTip = "RULE: Never enter a yellow railway box unless your exit is clear.",
                    objectives = new[]
                    {
                        "Stop behind white line while far side is backed up",
                        "Wait for full car-length exit space beyond tracks",
                        "Cross without stopping inside the KEEP CLEAR box"
                    },
                    crossingY = Level10Layout.Crossing2Y,
                    roadCenterX = Level10Layout.TownRoadX,
                    stopLineY = Level10Layout.Crossing2Y - 4.5f,
                    passCompleteY = Level10Layout.Crossing2Y + 8.5f,
                    rewardPoints = 30
                },
                new Level10MissionConfig
                {
                    missionNumber = 3,
                    title = "THE DOUBLE-TRACK TRAP",
                    ruleTip = "RULE: Another train may approach! Wait until lights stop & gates rise.",
                    objectives = new[]
                    {
                        "Stop at the double-track white line",
                        "Wait through Train #1 AND hidden Train #2 (3s later)",
                        "Cross only when lights are OFF & BOTH gates upright"
                    },
                    crossingY = Level10Layout.Crossing3Y,
                    roadCenterX = Level10Layout.TownRoadX,
                    stopLineY = Level10Layout.Crossing3Y - 6.0f,
                    passCompleteY = Level10Layout.Crossing3Y + 7.5f,
                    rewardPoints = 35
                },
                new Level10MissionConfig
                {
                    missionNumber = 4,
                    title = "VULNERABLE USERS AT CROSSING",
                    ruleTip = "RULE: Keep crosswalk clear & never duck under lowering gates.",
                    objectives = new[]
                    {
                        "Stop behind white line (leave crosswalk buffer clear)",
                        "Observe reckless crossing risk & let train pass",
                        "Cross once lights stop & gate rises upright"
                    },
                    crossingY = Level10Layout.Crossing4Y,
                    roadCenterX = Level10Layout.TownRoadX,
                    stopLineY = Level10Layout.Crossing4Y - 6.2f,
                    passCompleteY = Level10Layout.Crossing4Y + 6.5f,
                    rewardPoints = 25
                },
                new Level10MissionConfig
                {
                    missionNumber = 5,
                    title = "UNMANNED RURAL CROSSING",
                    ruleTip = "RULE: STOP (0 KM/H), Look Left [Q] & Right [E], Listen for train.",
                    objectives = new[]
                    {
                        "Come to a 0 KM/H full stop behind the stop line",
                        "Press [Q] (Look Left) AND [E] (Look Right) to scan",
                        "Let freight train clear before crossing"
                    },
                    crossingY = Level10Layout.Crossing5Y,
                    roadCenterX = Level10Layout.RuralRoadX,
                    stopLineY = Level10Layout.Crossing5Y - 4.8f,
                    passCompleteY = Level10Layout.Crossing5Y + 6.5f,
                    rewardPoints = 40
                },
                new Level10MissionConfig
                {
                    missionNumber = 6,
                    title = "EMERGENCY ENGINE STALL",
                    ruleTip = "RULE: Restart rapidly [R] OR press [F] to abandon car & run!",
                    objectives = new[]
                    {
                        "Drive onto the final double-track junction",
                        "Tap [R] to restart & clear OR [F] to evacuate behind gate"
                    },
                    crossingY = Level10Layout.Crossing6Y,
                    roadCenterX = Level10Layout.RuralRoadX,
                    stopLineY = Level10Layout.Crossing6Y,
                    passCompleteY = Level10Layout.Crossing6Y + 7.5f,
                    rewardPoints = 50
                }
            };
        }
    }
}
