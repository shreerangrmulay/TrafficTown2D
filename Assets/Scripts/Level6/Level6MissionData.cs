using System;
using UnityEngine;

namespace TrafficTown2D.Level6
{
    [Serializable]
    public class Level6MissionConfig
    {
        public int index;
        public string title;
        public string subtitle;
        public string objective;
        public WeatherType weather;
        public Vector2 playerSpawnPosition;
        public float playerSpawnHeading; // Unity Z rotation degrees: 0 = North/Up, -90 = East/Right, 180 = South/Down, 90 = West/Left
        public Vector2 destinationPosition;
        public string destinationLabel;
        public float timeLimitSeconds;
        public float speedLimitKmh;
        public int reward;
    }

    public static class Level6MissionDatabase
    {
        public static Level6MissionConfig[] GetMissions()
        {
            return new Level6MissionConfig[]
            {
                new Level6MissionConfig
                {
                    index = 1,
                    title = "MISSION 1: RAIN SLICK ROADS",
                    subtitle = "REDUCED TIRE GRIP & CORNERING",
                    objective = "Heavy downpour has reduced road grip. Stay in your lane through the 90-degree turn, brake for road mud, and pull into the East Depot bay.",
                    weather = WeatherType.HeavyRain,
                    playerSpawnPosition = new Vector2(-43.2f, -35f),
                    playerSpawnHeading = 0f, // Facing North (Up) toward 90-degree curve
                    destinationPosition = new Vector2(30.8f, -15f),
                    destinationLabel = "East Service Depot",
                    timeLimitSeconds = 90f,
                    speedLimitKmh = 40f,
                    reward = 50
                },
                new Level6MissionConfig
                {
                    index = 2,
                    title = "MISSION 2: FLOODED DECISION FORK",
                    subtitle = "ROUTE SELECTION & WATER HAZARDS",
                    objective = "Flooding has submerged the main route. Drive north to the Fork, take the elevated Right Detour, and enter the Logistics Hub bay.",
                    weather = WeatherType.Rain,
                    playerSpawnPosition = new Vector2(26.8f, -15f),
                    playerSpawnHeading = 0f, // Facing North (Up) toward Decision Fork
                    destinationPosition = new Vector2(-41.0f, 30.6f),
                    destinationLabel = "North-West Logistics Hub",
                    timeLimitSeconds = 95f,
                    speedLimitKmh = 40f,
                    reward = 60
                },
                new Level6MissionConfig
                {
                    index = 3,
                    title = "MISSION 3: ROUNDABOUT IN FOG & WIND",
                    subtitle = "VISIBILITY & LATERAL GUST CONTROL",
                    objective = "Dense fog impairs vision! Turn ON Hazard Lights [H], circulate the Roundabout counter-clockwise, and take the 3rd exit North.",
                    weather = WeatherType.Fog,
                    playerSpawnPosition = new Vector2(-41.0f, 23.2f),
                    playerSpawnHeading = -90f, // Facing East (Right) toward Roundabout entrance
                    destinationPosition = new Vector2(0f, 50.6f),
                    destinationLabel = "Northern Weather Station",
                    timeLimitSeconds = 100f,
                    speedLimitKmh = 35f,
                    reward = 70
                },
                new Level6MissionConfig
                {
                    index = 4,
                    title = "MISSION 4: STORM DAMAGE & U-TURN",
                    subtitle = "ROAD BLOCKAGE & HEADING REVERSAL",
                    objective = "Severe storm! Activate Hazard Lights [H]. Use the U-Turn Loop before the fallen tree and reroute to the Relief Shelter bay.",
                    weather = WeatherType.Storm,
                    playerSpawnPosition = new Vector2(0f, 43.2f),
                    playerSpawnHeading = -90f, // Facing East (Right) toward U-Turn Loop
                    destinationPosition = new Vector2(-33.0f, -9.4f),
                    destinationLabel = "Valley Relief Shelter",
                    timeLimitSeconds = 110f,
                    speedLimitKmh = 35f,
                    reward = 80
                },
                new Level6MissionConfig
                {
                    index = 5,
                    title = "MISSION 5: THE ULTIMATE EXTREME JOURNEY",
                    subtitle = "FULL NETWORK RESCUE RUN",
                    objective = "Severe storm across all roads! Activate Hazard Lights [H], keep in your lane with AI traffic, and reach the Command Center bay.",
                    weather = WeatherType.Storm,
                    playerSpawnPosition = new Vector2(-43.2f, -35f),
                    playerSpawnHeading = 0f, // Facing North (Up) along SW Avenue
                    destinationPosition = new Vector2(46.0f, 39.4f),
                    destinationLabel = "Regional Emergency Command Center",
                    timeLimitSeconds = 140f,
                    speedLimitKmh = 45f,
                    reward = 100
                }
            };
        }
    }
}
