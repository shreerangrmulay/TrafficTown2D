using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TrafficTown2D.Quiz
{
    public static class QuizQuestionDatabase
    {
        private const string JsonRelativePath = "Assets/JSON/QuizQuestions.json";
        private const string ResourcePath = "QuizQuestions";

        public static List<QuizQuestionData> LoadAllQuestions()
        {
            string jsonText = string.Empty;

            TextAsset resourceAsset = Resources.Load<TextAsset>(ResourcePath);
            if (resourceAsset != null && !string.IsNullOrEmpty(resourceAsset.text))
            {
                jsonText = resourceAsset.text;
            }
            else
            {
                string fullPath = Path.Combine(Application.dataPath, "JSON/QuizQuestions.json");
                if (File.Exists(fullPath))
                {
                    jsonText = File.ReadAllText(fullPath);
                }
                else if (File.Exists(JsonRelativePath))
                {
                    jsonText = File.ReadAllText(JsonRelativePath);
                }
            }

            if (string.IsNullOrEmpty(jsonText))
            {
                Debug.LogError("[QuizQuestionDatabase] Could not load QuizQuestions JSON! Using hardcoded fallback questions.");
                return GetFallbackQuestions();
            }

            try
            {
                QuizQuestionDatabaseData dbData = JsonUtility.FromJson<QuizQuestionDatabaseData>(jsonText);
                if (dbData != null && dbData.questions != null && dbData.questions.Length > 0)
                {
                    return new List<QuizQuestionData>(dbData.questions);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[QuizQuestionDatabase] Error parsing JSON: {ex.Message}");
            }

            return GetFallbackQuestions();
        }

        public static List<QuizQuestionData> GetRandomQuestions(int count)
        {
            List<QuizQuestionData> pool = LoadAllQuestions();
            List<QuizQuestionData> selected = new List<QuizQuestionData>();

            if (pool == null || pool.Count == 0)
            {
                return selected;
            }

            System.Random rng = new System.Random();
            ShuffleList(pool, rng);

            int takeCount = Mathf.Min(count, pool.Count);

            // Guarantee coverage of Level 11-14 topics inside the standalone Road Safety Quiz
            if (takeCount >= 4)
            {
                int[][] levelBuckets =
                {
                    new[] { 37, 39 },
                    new[] { 40, 42 },
                    new[] { 43, 45 },
                    new[] { 46, 48 }
                };

                for (int b = 0; b < levelBuckets.Length; b++)
                {
                    int minId = levelBuckets[b][0];
                    int maxId = levelBuckets[b][1];
                    for (int i = 0; i < pool.Count; i++)
                    {
                        if (pool[i] != null && pool[i].id >= minId && pool[i].id <= maxId && !selected.Contains(pool[i]))
                        {
                            selected.Add(pool[i]);
                            break;
                        }
                    }
                }
            }

            for (int i = 0; i < pool.Count && selected.Count < takeCount; i++)
            {
                if (!selected.Contains(pool[i]))
                {
                    selected.Add(pool[i]);
                }
            }

            ShuffleList(selected, rng);
            return selected;
        }

        private static void ShuffleList<T>(List<T> list, System.Random rng)
        {
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                T value = list[k];
                list[k] = list[n];
                list[n] = value;
            }
        }

        /// <summary>Returns the 3 Level 11 Helmet, Pillion & Speed Checkpoint quiz questions.</summary>
        public static List<QuizQuestionData> GetLevel11Questions()
        {
            return GetQuestionsByIdRange(37, 39, GetFallbackLevel11Questions);
        }

        /// <summary>Returns the 3 Level 12 Lane-Splitting, Solid Line & 2-Second Rule quiz questions.</summary>
        public static List<QuizQuestionData> GetLevel12Questions()
        {
            return GetQuestionsByIdRange(40, 42, GetFallbackLevel12Questions);
        }

        /// <summary>Returns the 3 Level 13 Advance Stop-Box & Free-Left Slip Lane quiz questions.</summary>
        public static List<QuizQuestionData> GetLevel13Questions()
        {
            return GetQuestionsByIdRange(43, 45, GetFallbackLevel13Questions);
        }

        /// <summary>Returns the 3 Level 14 Heavy Vehicle Blind-Spot & Overtaking quiz questions.</summary>
        public static List<QuizQuestionData> GetLevel14Questions()
        {
            return GetQuestionsByIdRange(46, 48, GetFallbackLevel14Questions);
        }

        private static List<QuizQuestionData> GetQuestionsByIdRange(int minId, int maxId, Func<List<QuizQuestionData>> fallbackFactory)
        {
            List<QuizQuestionData> pool = LoadAllQuestions();
            List<QuizQuestionData> found = new List<QuizQuestionData>();
            if (pool != null)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    if (pool[i] != null && pool[i].id >= minId && pool[i].id <= maxId)
                    {
                        found.Add(pool[i]);
                    }
                }
            }

            if (found.Count >= (maxId - minId + 1))
            {
                found.Sort((a, b) => a.id.CompareTo(b.id));
                return found;
            }

            return fallbackFactory();
        }

        private static List<QuizQuestionData> GetFallbackLevel11Questions()
        {
            return new List<QuizQuestionData>
            {
                new QuizQuestionData
                {
                    id = 37,
                    category = "Two-Wheeler & Speed Safety",
                    question = "Under Section 129 of the Motor Vehicles Act in India, who is legally required to wear a protective BIS-certified helmet on a two-wheeler?",
                    signSprite = "HELMET",
                    options = new[]
                    {
                        "Only the rider operating the motorcycle or scooter",
                        "Both the rider and the pillion passenger (above 4 years of age)",
                        "Only the rider, unless traveling on a National Highway",
                        "Neither rider nor pillion if the speed is below 30 km/h"
                    },
                    correctAnswer = 1,
                    explanation = "Section 129 of the Motor Vehicles Act mandates a protective BIS-certified helmet for both the rider and the pillion passenger above 4 years of age."
                },
                new QuizQuestionData
                {
                    id = 38,
                    category = "Two-Wheeler & Speed Safety",
                    question = "Before pulling out from a roadside parking bay into moving urban traffic, what is the mandatory sequence?",
                    signSprite = "LOOK BOTH WAYS",
                    options = new[]
                    {
                        "Honk twice and accelerate quickly into the nearest gap",
                        "Turn on your left indicator and merge immediately",
                        "Check mirrors/blind spots, turn on the right indicator, and yield to oncoming traffic",
                        "Flash your high-beam headlight to make oncoming vehicles stop"
                    },
                    correctAnswer = 2,
                    explanation = "Always check mirrors and blind spots, signal with your right indicator, and yield to oncoming lane traffic before merging from a curbside bay."
                },
                new QuizQuestionData
                {
                    id = 39,
                    category = "Two-Wheeler & Speed Safety",
                    question = "You approach an urban traffic police checkpoint displaying a \"40 km/h\" speed-limit sign while riding at 48 km/h. What should you do?",
                    signSprite = "SPEED LIMIT",
                    options = new[]
                    {
                        "Maintain 48 km/h because a 10 km/h grace margin always applies",
                        "Gently apply both brakes before the sign to bring your speed at or below 40 km/h",
                        "Pull the clutch and coast past without braking",
                        "Speed up to clear the checkpoint zone faster"
                    },
                    correctAnswer = 1,
                    explanation = "Smoothly apply both front and rear brakes before reaching the speed-limit sign so you enter the checkpoint at or below 40 km/h."
                }
            };
        }

        private static List<QuizQuestionData> GetFallbackLevel12Questions()
        {
            return new List<QuizQuestionData>
            {
                new QuizQuestionData
                {
                    id = 40,
                    category = "Lane Discipline & Two-Wheelers",
                    question = "Why is squeezing between two lanes of slow-moving cars (lane-splitting) hazardous even when your two-wheeler fits in the gap?",
                    signSprite = "NO ENTRY",
                    options = new[]
                    {
                        "It increases fuel consumption at low gears",
                        "Drivers do not expect vehicles between lanes, placing you directly in their blind spots with zero swerve margin",
                        "Two-wheelers are only allowed in the rightmost overtaking lane",
                        "It triggers automatic speed cameras at intersections"
                    },
                    correctAnswer = 1,
                    explanation = "Lane-splitting places two-wheelers directly inside drivers' blind spots with almost no escape room if a car door opens or a vehicle shifts."
                },
                new QuizQuestionData
                {
                    id = 41,
                    category = "Lane Discipline & Two-Wheelers",
                    question = "What does a continuous solid white line separating two lanes in the same direction mean?",
                    signSprite = "LOOK BOTH WAYS",
                    options = new[]
                    {
                        "You may change lanes if you use your indicator for 1 second",
                        "Two-wheelers may cross it, but four-wheelers cannot",
                        "Lane changing and overtaking are prohibited; stay within your current lane",
                        "It marks a dedicated parking lane"
                    },
                    correctAnswer = 2,
                    explanation = "A continuous solid white line prohibits lane changing and overtaking near intersections, crossings, or hazards—stay within your lane."
                },
                new QuizQuestionData
                {
                    id = 42,
                    category = "Lane Discipline & Two-Wheelers",
                    question = "How should you maintain a safe following distance behind a car or auto-rickshaw in moving city traffic?",
                    signSprite = "SAFE PLAY",
                    options = new[]
                    {
                        "Follow the 2-second rule so you have enough time and distance to stop if the vehicle ahead brakes suddenly",
                        "Stay within 1 meter of its rear bumper so other bikes cannot cut in",
                        "Ride directly aligned with the center of its rear windshield",
                        "Keep your high beam on so the driver sees you in their rearview mirror"
                    },
                    correctAnswer = 0,
                    explanation = "Maintaining at least a 2-second following gap gives you adequate reaction time and braking distance if the vehicle ahead stops suddenly."
                }
            };
        }

        private static List<QuizQuestionData> GetFallbackLevel13Questions()
        {
            return new List<QuizQuestionData>
            {
                new QuizQuestionData
                {
                    id = 43,
                    category = "Stop-Box & Slip Lanes",
                    question = "What is the purpose of the painted Advance Stop-Box (two-wheeler box) at a signalized intersection?",
                    signSprite = "STOP",
                    options = new[]
                    {
                        "It is a reserved parking zone for delivery riders",
                        "It allows two-wheelers to wait safely in front of cars so they are visible and clear the junction first, without crossing onto the zebra crossing",
                        "It permits two-wheelers to cross the intersection during a red light",
                        "It is an emergency stopping zone only for buses and trucks"
                    },
                    correctAnswer = 1,
                    explanation = "An Advance Stop-Box positions two-wheelers ahead of queued cars for clear visibility and a safer start on green, while staying clear of the zebra crossing."
                },
                new QuizQuestionData
                {
                    id = 44,
                    category = "Stop-Box & Slip Lanes",
                    question = "When taking a \"Free Left\" slip lane at a junction, what must you always do?",
                    signSprite = "LOOK BOTH WAYS",
                    options = new[]
                    {
                        "Maintain highway speed because free-left lanes never require stopping",
                        "Honk continuously so pedestrians step back from the crosswalk",
                        "Signal left, slow down, yield to pedestrians on the slip-lane crosswalk, and give way to traffic already on the main road",
                        "Use your right indicator before entering the left slip lane"
                    },
                    correctAnswer = 2,
                    explanation = "A free-left slip lane always requires your left indicator, yielding to crossing pedestrians, and giving way to main-road traffic before merging."
                },
                new QuizQuestionData
                {
                    id = 45,
                    category = "Stop-Box & Slip Lanes",
                    question = "What does an inverted triangle road marking (Give Way) at the end of a slip lane require?",
                    signSprite = "LOOK BOTH WAYS",
                    options = new[]
                    {
                        "Come to a full stop for 10 seconds even when the road is completely empty",
                        "Accelerate quickly to force cross-street traffic to brake",
                        "Slow down and yield right-of-way to traffic approaching on the intersecting road before merging",
                        "Turn on hazard lights while merging"
                    },
                    correctAnswer = 2,
                    explanation = "The inverted triangle Give Way marking requires slowing down and yielding right-of-way to cross-street vehicles before merging safely."
                }
            };
        }

        private static List<QuizQuestionData> GetFallbackLevel14Questions()
        {
            return new List<QuizQuestionData>
            {
                new QuizQuestionData
                {
                    id = 46,
                    category = "Blind Spots & Heavy Vehicles",
                    question = "Why must a two-wheeler rider never overtake a truck or bus from the left side?",
                    signSprite = "NO ENTRY",
                    options = new[]
                    {
                        "Left-side lanes are reserved exclusively for emergency vehicles",
                        "Heavy vehicles have a large left-side blind spot, and a truck swinging wide to turn left can crush a rider tucked beside it",
                        "Two-wheelers lose traction on the left side of asphalt roads",
                        "Overtaking on the left is legal whenever the truck is moving below 30 km/h"
                    },
                    correctAnswer = 1,
                    explanation = "Trucks and buses have massive left-side blind spots and sweep inward with their rear wheels when turning left, risking a fatal crush."
                },
                new QuizQuestionData
                {
                    id = 47,
                    category = "Blind Spots & Heavy Vehicles",
                    question = "How can you tell if you are visible to a truck or bus driver while riding behind their vehicle?",
                    signSprite = "LOOK BOTH WAYS",
                    options = new[]
                    {
                        "If you can read the license plate clearly",
                        "If you cannot see the driver's face in their side rearview mirrors, you are inside their blind spot",
                        "If your headlight reflects off their rear bumper",
                        "Trucks have 360-degree cameras so they have no blind spots"
                    },
                    correctAnswer = 1,
                    explanation = "Mirrors work both ways: if you cannot see the truck or bus driver's face in their side rearview mirrors, they cannot see you either."
                },
                new QuizQuestionData
                {
                    id = 48,
                    category = "Blind Spots & Heavy Vehicles",
                    question = "When is overtaking a slow-moving heavy vehicle permitted?",
                    signSprite = "SAFE PLAY",
                    options = new[]
                    {
                        "On any blind curve as long as you flash your headlights",
                        "From either side whenever traffic slows down",
                        "Only from the right side on a clear straight road with a broken/dashed center line after signaling with your right indicator",
                        "Across a continuous solid white center line if you sound your horn"
                    },
                    correctAnswer = 2,
                    explanation = "Always overtake heavy vehicles strictly from the right side on a clear straight road with a broken/dashed center line and active right indicator."
                }
            };
        }

        private static List<QuizQuestionData> GetFallbackQuestions()
        {
            var fallback = new List<QuizQuestionData>
            {
                new QuizQuestionData
                {
                    id = 1,
                    category = "Traffic Signals",
                    question = "What should you do when the pedestrian signal is RED?",
                    signSprite = "",
                    options = new[] { "Cross immediately", "Wait for green WALK signal", "Run fast", "Use mobile phone" },
                    correctAnswer = 1,
                    explanation = "Wait for the green WALK pedestrian signal before crossing."
                },
                new QuizQuestionData
                {
                    id = 2,
                    category = "Zebra Crossings",
                    question = "What is the primary purpose of a zebra crossing?",
                    signSprite = "",
                    options = new[] { "Parking spot", "Safe crossing zone for pedestrians", "Race track", "Street art" },
                    correctAnswer = 1,
                    explanation = "Zebra crossings provide a designated safe path across roads."
                },
                new QuizQuestionData
                {
                    id = 3,
                    category = "Pedestrian Safety",
                    question = "What is the golden rule before stepping onto a road?",
                    signSprite = "",
                    options = new[] { "Run without stopping", "STOP, LOOK left-right-left, and LISTEN", "Jump", "Whistle" },
                    correctAnswer = 1,
                    explanation = "Always stop, look left-right-left, and listen for traffic."
                }
            };
            fallback.AddRange(GetFallbackLevel11Questions());
            fallback.AddRange(GetFallbackLevel12Questions());
            fallback.AddRange(GetFallbackLevel13Questions());
            fallback.AddRange(GetFallbackLevel14Questions());
            return fallback;
        }
    }
}
