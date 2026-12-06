using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level6
{
    /// <summary>
    /// Holds road network segment metadata, waypoint definitions, and active roadway bounds for Level 6.
    /// Provides helper methods for querying road bounds, active route paths, and off-road detection.
    /// </summary>
    public class Level6RoadNetwork : MonoBehaviour
    {
        public static Level6RoadNetwork Instance { get; private set; }

        [Header("Key Road Landmarks (World Coordinates)")]
        public Vector2 spawnMission1 = new Vector2(-46.8f, -35f);
        public Vector2 corner90Deg = new Vector2(-45f, -15f);
        public Vector2 curveMidpoint = new Vector2(4.3f, -19f);
        public Vector2 eastDepot = new Vector2(30.8f, -15f);
        public Vector2 forkJunction = new Vector2(25f, 0f);
        public Vector2 floodedZoneCenter = new Vector2(12.5f, 12.5f);
        public Vector2 detourApex = new Vector2(35f, 15f);
        public Vector2 roundaboutCenter = new Vector2(-15f, 25f);
        public Vector2 northernStation = new Vector2(0f, 50.6f);
        public Vector2 stormBlockagePos = new Vector2(40f, 45f);
        public Vector2 uTurnLoopCenter = new Vector2(30f, 41.4f);
        public Vector2 tJunctionPos = new Vector2(-15f, -15f);
        public Vector2 finalRescueCenter = new Vector2(46.0f, 39.4f);

        private struct TwoWaySegment
        {
            public Vector2 min;
            public Vector2 max;
            public bool isHorizontal;
            public float centerCoord;
        }

        private static readonly TwoWaySegment[] twoWaySegments = new TwoWaySegment[]
        {
            // SW Avenue (X = -45, Y = -46..-22.5)
            new TwoWaySegment { min = new Vector2(-49.0f, -46.0f), max = new Vector2(-41.0f, -22.5f), isHorizontal = false, centerCoord = -45.0f },
            // South Connector (Y = -15, X = -37.5..-19.0)
            new TwoWaySegment { min = new Vector2(-37.5f, -19.0f), max = new Vector2(-19.0f, -11.0f), isHorizontal = true, centerCoord = -15.0f },
            // T-Junction Leg N (X = -15, Y = -11..13)
            new TwoWaySegment { min = new Vector2(-19.0f, -11.0f), max = new Vector2(-11.0f, 13.0f), isHorizontal = false, centerCoord = -15.0f },
            // Fork Approach (X = 25, Y = -11.5..-2.5)
            new TwoWaySegment { min = new Vector2(21.0f, -11.5f), max = new Vector2(29.0f, -2.5f), isHorizontal = false, centerCoord = 25.0f },
            // Detour East (X = 35, Y = 10.5..17.5)
            new TwoWaySegment { min = new Vector2(31.0f, 10.5f), max = new Vector2(39.0f, 17.5f), isHorizontal = false, centerCoord = 35.0f },
            // Detour North Arm (Y = 25, X = 4..27)
            new TwoWaySegment { min = new Vector2(4.0f, 21.0f), max = new Vector2(27.0f, 29.0f), isHorizontal = true, centerCoord = 25.0f },
            // Roundabout West Arm (Y = 25, X = -45..-27.5)
            new TwoWaySegment { min = new Vector2(-45.0f, 21.0f), max = new Vector2(-27.5f, 29.0f), isHorizontal = true, centerCoord = 25.0f },
            // Northern Expressway (Y = 45, X = -7.5..21.0)
            new TwoWaySegment { min = new Vector2(-7.5f, 41.0f), max = new Vector2(21.0f, 49.0f), isHorizontal = true, centerCoord = 45.0f },
        };

        private static readonly Rect[] sideParkingBays = new Rect[]
        {
            new Rect(28.0f, -19.5f, 6.0f, 9.0f),   // East Service Depot Bay
            new Rect(-45.8f, 28.0f, 9.5f, 5.5f),   // NW Logistics Hub Bay
            new Rect(-4.8f, 48.0f, 9.6f, 5.5f),    // Northern Weather Station Bay
            new Rect(-37.8f, -12.0f, 9.6f, 5.5f),  // Valley Relief Shelter Bay
            new Rect(41.2f, 36.6f, 9.6f, 5.5f),    // Command Center Side Bay
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public bool IsPointInSideBay(Vector2 pos)
        {
            for (int i = 0; i < sideParkingBays.Length; i++)
            {
                if (sideParkingBays[i].Contains(pos)) return true;
            }
            return false;
        }

        /// <summary>
        /// Checks whether the player car has crossed the double yellow centerline into the oncoming lane
        /// on any straight two-way road corridor.
        /// Ignores curves, junctions, roundabouts, U-turn loops, and side parking bays.
        /// </summary>
        public bool IsPointInWrongLane(Vector2 pos, Vector2 carForward)
        {
            // Never flag when inside or pulling into/out of a side parking bay
            if (IsPointInSideBay(pos)) return false;

            // Generous exemptions around active road obstacles inside lanes so steering around debris/mud doesn't false-trigger
            if (Vector2.Distance(pos, new Vector2(10.0f, 46.8f)) < 3.2f) return false;
            if (Vector2.Distance(pos, new Vector2(-32.0f, 26.8f)) < 3.2f) return false;
            if (Vector2.Distance(pos, new Vector2(33.2f, 13.8f)) < 3.0f) return false;

            // Check bay approach zones so pulling across the road into a side bay isn't penalized
            if (Vector2.Distance(pos, eastDepot) < 5.5f ||
                Vector2.Distance(pos, new Vector2(-41.0f, 30.6f)) < 5.5f ||
                Vector2.Distance(pos, northernStation) < 5.5f ||
                Vector2.Distance(pos, new Vector2(-33.0f, -9.4f)) < 5.5f ||
                Vector2.Distance(pos, finalRescueCenter) < 6.0f)
            {
                return false;
            }

            Vector2 carRight = new Vector2(carForward.y, -carForward.x).normalized;

            for (int i = 0; i < twoWaySegments.Length; i++)
            {
                TwoWaySegment seg = twoWaySegments[i];
                if (pos.x >= seg.min.x && pos.x <= seg.max.x && pos.y >= seg.min.y && pos.y <= seg.max.y)
                {
                    Vector2 roadAxis = seg.isHorizontal ? Vector2.right : Vector2.up;
                    // Only enforce lane discipline when actually aligned along the road (not turning across)
                    if (Mathf.Abs(Vector2.Dot(carForward.normalized, roadAxis)) < 0.80f)
                    {
                        return false;
                    }

                    Vector2 offsetFromCenter = seg.isHorizontal
                        ? new Vector2(0f, pos.y - seg.centerCoord)
                        : new Vector2(pos.x - seg.centerCoord, 0f);

                    // For Indian left-hand driving, carRight points toward the centerline (+dot with offsetFromCenter when right-of-center).
                    // Positive dot beyond +0.55m means the vehicle crossed the double yellow centerline into oncoming traffic.
                    float rightOffset = Vector2.Dot(carRight, offsetFromCenter);
                    return rightOffset > 0.55f;
                }
            }

            return false;
        }

        /// <summary>
        /// Queries whether a given world coordinate is within the paved road network corridors.
        /// Used by Level6PlayerCar for off-road surface drag, speed capping, and safety infractions.
        /// </summary>
        public bool IsPointOnRoad(Vector2 pos)
        {
            // 0. Side Parking Bays (Depot, Logistics Hub, Weather Station, Relief Shelter, Command Center)
            if (IsPointInSideBay(pos)) return true;

            // 1. SW Avenue: X in [-50.0, -40.0], Y in [-49.0, -10.5]
            if (pos.x >= -50.0f && pos.x <= -40.0f && pos.y >= -49.0f && pos.y <= -10.5f) return true;

            // 2. South Connector & 90-Deg Corner & T-Junction Box:
            if (pos.x >= -50.0f && pos.x <= -10.0f && pos.y >= -20.0f && pos.y <= -10.0f) return true;

            // 3. North Leg from T-Junction to Roundabout:
            if (pos.x >= -20.0f && pos.x <= -10.0f && pos.y >= -19.5f && pos.y <= 18.0f) return true;

            // 4. Curved Road Valley from (-11.4, -15) to (20, -15) (G1 horizontal-tangent cosine dip):
            if (pos.x >= -14.0f && pos.x <= 23.0f && pos.y >= -28.0f && pos.y <= -8.0f)
            {
                Vector2 c0 = new Vector2(-11.4f, -15f);
                Vector2 c2 = new Vector2(20f, -15f);
                Vector2 prevPt = c0;
                float minSqDist = float.MaxValue;
                for (int i = 1; i <= 24; i++)
                {
                    float t = i / 24f;
                    float dipY = -15f - 8f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * t));
                    Vector2 currPt = new Vector2(Mathf.Lerp(c0.x, c2.x, t), dipY);
                    float d = DistancePointToSegment(pos, prevPt, currPt);
                    if (d < minSqDist) minSqDist = d;
                    prevPt = currPt;
                }
                if (minSqDist <= 5.5f) return true;
            }

            // 5. East Road Connector & Approach:
            if (pos.x >= 19.0f && pos.x <= 30.0f && pos.y >= -20.0f && pos.y <= 6.0f) return true;

            // 7. Branch A (Flooded Diagonal Route) from (25, 0) to (0, 25):
            Vector2 p1 = new Vector2(25f, 0f);
            Vector2 p2 = new Vector2(0f, 25f);
            float distToDiag = DistancePointToSegment(pos, p1, p2);
            if (distToDiag <= 5.5f) return true;

            // 8. Branch B Detour:
            // CurveIn / East Detour:
            if (pos.x >= 21.4f && pos.x <= 40.5f && pos.y >= -3.0f && pos.y <= 23.0f) return true;
            // North Arm:
            if (pos.x >= -6.0f && pos.x <= 40.5f && pos.y >= 19.5f && pos.y <= 30.5f) return true;

            // 9. Roundabout at (-15, 25): outer radius 11.5m, inner island 5.5m
            float distToRb = Vector2.Distance(pos, new Vector2(-15f, 25f));
            if (distToRb <= 14.0f && distToRb >= 4.2f) return true;
            if (distToRb < 4.2f) return false;

            // 10. Roundabout West Arm & Logistics Hub road:
            if (pos.x >= -49.5f && pos.x <= -14.0f && pos.y >= 19.5f && pos.y <= 30.5f) return true;

            // 11. Roundabout North Arm & NW Corner:
            if (pos.x >= -20.0f && pos.x <= -10.0f && pos.y >= 32.0f && pos.y <= 50.0f) return true;

            // 12. Northern Expressway & NW Corner:
            if (pos.x >= -20.0f && pos.x <= 53.5f && pos.y >= 39.5f && pos.y <= 50.5f) return true;

            // 13. U-Turn Loop at (30, 41.4):
            float distToUt = Vector2.Distance(pos, new Vector2(30f, 41.4f));
            if (distToUt <= 11.8f && distToUt >= 3.0f && pos.y <= 46.5f) return true;

            return false;
        }

        private static float DistancePointToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Vector2.Dot(point - a, ab) / ab.sqrMagnitude;
            t = Mathf.Clamp01(t);
            Vector2 closest = a + t * ab;
            return Vector2.Distance(point, closest);
        }

        private void OnDrawGizmosSelected()
        {
            // Visualize road network landmark points in Editor
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(spawnMission1, 2f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(corner90Deg, 3f);
            Gizmos.DrawWireSphere(curveMidpoint, 3f);
            Gizmos.DrawWireSphere(eastDepot, 2.5f);
            Gizmos.DrawWireSphere(forkJunction, 3f);
            Gizmos.DrawWireSphere(detourApex, 3f);
            Gizmos.DrawWireSphere(roundaboutCenter, 11f);
            Gizmos.DrawWireSphere(uTurnLoopCenter, 7f);
            Gizmos.DrawWireSphere(tJunctionPos, 3f);

            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(floodedZoneCenter, new Vector3(12f, 8f, 0f));

            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(stormBlockagePos, new Vector3(8f, 6f, 0f));

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(northernStation, 2.5f);
            Gizmos.DrawWireSphere(finalRescueCenter, 2.5f);
        }
    }
}
