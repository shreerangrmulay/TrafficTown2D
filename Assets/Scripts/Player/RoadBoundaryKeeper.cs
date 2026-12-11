using System;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.SceneManagement;



namespace TrafficTown2D.Player

{

    /// <summary>

    /// Universal guardian component that strictly prevents player cars from leaving the road surface

    /// and driving into grass, sidewalks, or off-road scenery across all driving levels.

    /// Combines strict geometric containment with physics velocity clamping.

    /// </summary>

    [RequireComponent(typeof(Rigidbody2D))]

    public class RoadBoundaryKeeper : MonoBehaviour

    {

        private Rigidbody2D rb;

        private Vector2 lastValidRoadPosition;

        private bool hasValidPosition = false;

        private string activeSceneName;



        [Header("Car Dimensions")]

        [SerializeField] private float carHalfWidth = 0.75f;

        [SerializeField] private float carHalfLength = 1.4f;



        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]

        private static void InitSceneListener()

        {

            SceneManager.sceneLoaded -= OnSceneLoaded;

            SceneManager.sceneLoaded += OnSceneLoaded;

        }



        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)

        {

            AttachToActivePlayerCars();

        }



        /// <summary>

        /// Automatically attaches RoadBoundaryKeeper to any active player car in the current scene.

        /// </summary>

        public static void AttachActivePlayerCar(GameObject playerCarObj)

        {

            if (playerCarObj != null && playerCarObj.GetComponent<RoadBoundaryKeeper>() == null)

            {

                playerCarObj.AddComponent<RoadBoundaryKeeper>();

            }

        }



        private static void AttachToActivePlayerCars()

        {

            // Level 3 / 4 / 8 / 9 Player Car

            var l3Cars = UnityEngine.Object.FindObjectsByType<Level3.Level3PlayerCar>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            for (int i = 0; i < l3Cars.Length; i++)

            {

                AttachActivePlayerCar(l3Cars[i].gameObject);

            }



            // Level 6 Player Car

            var l6Cars = UnityEngine.Object.FindObjectsByType<Level6.Level6PlayerCar>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            for (int i = 0; i < l6Cars.Length; i++)

            {

                AttachActivePlayerCar(l6Cars[i].gameObject);

            }



            // Level 7 Player Car

            var l7Cars = UnityEngine.Object.FindObjectsByType<Level7.Level7PlayerCar>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            for (int i = 0; i < l7Cars.Length; i++)

            {

                AttachActivePlayerCar(l7Cars[i].gameObject);

            }



            // Level 10 Player Car

            var cpCars = UnityEngine.Object.FindObjectsByType<CarPlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            for (int i = 0; i < cpCars.Length; i++)

            {

                AttachActivePlayerCar(cpCars[i].gameObject);

            }

        }



        private void Awake()

        {

            rb = GetComponent<Rigidbody2D>();

            activeSceneName = SceneManager.GetActiveScene().name;



            if (rb != null)

            {

                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            }

        }



        private void Start()

        {

            activeSceneName = SceneManager.GetActiveScene().name;

            lastValidRoadPosition = transform.position;

            hasValidPosition = true;

        }



        private void FixedUpdate()

        {

            EnforceContainment();

        }



        private void LateUpdate()

        {

            EnforceContainment();

        }



        private void EnforceContainment()

        {

            if (rb == null) return;



            string scene = string.IsNullOrEmpty(activeSceneName) ? SceneManager.GetActiveScene().name : activeSceneName;

            Vector2 currentPos = rb.position;

            Vector2 velocity = rb.linearVelocity;



            Vector2 clampedPos = currentPos;

            bool isInsideRoad = CheckAndClampPosition(scene, currentPos, ref clampedPos, ref velocity);



            if (isInsideRoad)

            {

                lastValidRoadPosition = clampedPos;

                hasValidPosition = true;

            }

            else

            {

                // Car attempted to leave road surface into grass!

                // Nudge back strictly to last valid road position and deflect velocity

                clampedPos = hasValidPosition ? lastValidRoadPosition : clampedPos;

                if (hasValidPosition)

                {

                    Vector2 toRoad = (lastValidRoadPosition - currentPos).normalized;

                    float outwardSpeed = Vector2.Dot(velocity, -toRoad);

                    if (outwardSpeed > 0f)

                    {

                        velocity -= (-toRoad) * outwardSpeed;

                    }

                }

                else

                {

                    velocity = Vector2.zero;

                }

            }



            if ((clampedPos - currentPos).sqrMagnitude > 0.0001f)

            {

                rb.position = clampedPos;

                transform.position = new Vector3(clampedPos.x, clampedPos.y, transform.position.z);

                rb.linearVelocity = velocity;

            }

        }



        private bool CheckAndClampPosition(string scene, Vector2 pos, ref Vector2 clamped, ref Vector2 vel)

        {

            switch (scene)

            {

                case "Level3":

                    return ClampLevel3(pos, ref clamped, ref vel);



                case "Level4":

                    return ClampLevel4(pos, ref clamped, ref vel);



                case "Level8":

                    return ClampLevel8(pos, ref clamped, ref vel);



                case "Level10":

                    return ClampLevel10(pos, ref clamped, ref vel);



                case "Level9":

                case "Level9_Roundabout":

                    return ClampLevel9(pos, ref clamped, ref vel);



                case "Level7":

                    return ClampLevel7(pos, ref clamped, ref vel);



                case "Level6":

                    return ClampLevel6(pos, ref clamped, ref vel);



                default:

                    return true;

            }

        }



        #region Level-Specific Road Boundaries

        /// <summary>

        /// Level 3: Vertical straight road.

        /// Road width = 6.2 (asphalt X: -3.1 to +3.1, Y: -20 to 190).

        /// </summary>

        private bool ClampLevel3(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)

        {

            float minX = -3.1f + carHalfWidth;

            float maxX = 3.1f - carHalfWidth;

            float minY = -18.5f;

            float maxY = 185.0f;



            bool valid = pos.x >= minX && pos.x <= maxX && pos.y >= minY && pos.y <= maxY;

            clamped.x = Mathf.Clamp(pos.x, minX, maxX);

            clamped.y = Mathf.Clamp(pos.y, minY, maxY);



            if (pos.x <= minX && vel.x < 0f) vel.x = 0f;

            if (pos.x >= maxX && vel.x > 0f) vel.x = 0f;

            if (pos.y <= minY && vel.y < 0f) vel.y = 0f;

            if (pos.y >= maxY && vel.y > 0f) vel.y = 0f;



            return valid;

        }



        /// <summary>

        /// Level 4: Night driving vertical road.

        /// Road width = 6.6 (asphalt X: -3.3 to +3.3, Y: -20 to 200).

        /// </summary>

        private bool ClampLevel4(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)

        {

            float minX = -3.3f + carHalfWidth;

            float maxX = 3.3f - carHalfWidth;

            float minY = -18.5f;

            float maxY = 195.0f;



            bool valid = pos.x >= minX && pos.x <= maxX && pos.y >= minY && pos.y <= maxY;

            clamped.x = Mathf.Clamp(pos.x, minX, maxX);

            clamped.y = Mathf.Clamp(pos.y, minY, maxY);



            if (pos.x <= minX && vel.x < 0f) vel.x = 0f;

            if (pos.x >= maxX && vel.x > 0f) vel.x = 0f;

            if (pos.y <= minY && vel.y < 0f) vel.y = 0f;

            if (pos.y >= maxY && vel.y > 0f) vel.y = 0f;



            return valid;

        }



        /// <summary>

        /// Level 8: The Overtake.

        /// Main 4-lane divided road: width = 12.8 (asphalt X: -6.4 to +6.4, Y: -20 to 330).

        /// </summary>

        private bool ClampLevel8(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)

        {

            float minX = -6.4f + carHalfWidth;

            float maxX = 6.4f - carHalfWidth;

            float minY = -18.5f;

            float maxY = 326.0f;



            bool valid = pos.x >= minX && pos.x <= maxX && pos.y >= minY && pos.y <= maxY;

            clamped.x = Mathf.Clamp(pos.x, minX, maxX);

            clamped.y = Mathf.Clamp(pos.y, minY, maxY);



            if (pos.x <= minX && vel.x < 0f) vel.x = 0f;

            if (pos.x >= maxX && vel.x > 0f) vel.x = 0f;

            if (pos.y <= minY && vel.y < 0f) vel.y = 0f;

            if (pos.y >= maxY && vel.y > 0f) vel.y = 0f;



            return valid;

        }



        /// <summary>

        /// Level 10: Final Commute.

        /// Horizontal road: Y centered at 0, height 4.4 (asphalt Y: -2.2 to +2.2, X: -13 to +17).

        /// </summary>

        private bool ClampLevel10(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)

        {

            float minY = -2.15f + 0.65f;

            float maxY = 2.15f - 0.65f;

            float minX = -12.2f;

            float maxX = 16.2f;



            bool valid = pos.x >= minX && pos.x <= maxX && pos.y >= minY && pos.y <= maxY;

            clamped.x = Mathf.Clamp(pos.x, minX, maxX);

            clamped.y = Mathf.Clamp(pos.y, minY, maxY);



            if (pos.x <= minX && vel.x < 0f) vel.x = 0f;

            if (pos.x >= maxX && vel.x > 0f) vel.x = 0f;

            if (pos.y <= minY && vel.y < 0f) vel.y = 0f;

            if (pos.y >= maxY && vel.y > 0f) vel.y = 0f;



            return valid;

        }



        /// <summary>

        /// Level 9: Roundabout Rules.

        /// Seamless geometric containment across all 13 road segments, curves, and roundabouts.

        /// Strictly prevents the car from driving out into the grass, while ensuring smooth passage along every road.

        /// </summary>

        private bool ClampLevel9(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)

        {

            float x = pos.x;

            float y = pos.y;



            // 1. South Approach (Player spawn to R1 entry: Y: -22 to -7.5, X: -4.5 to 4.5)

            if (x >= -4.5f && x <= 4.5f && y >= -22.0f && y <= -7.5f)

            {

                clamped = pos;

                return true;

            }



            // 2. Roundabout 1: Center (0, 0), radius 2.5 to 9.6

            float d1 = Mathf.Sqrt(x * x + y * y);

            if (d1 >= 2.5f && d1 <= 9.6f)

            {

                clamped = pos;

                return true;

            }



            // 3. Connecting Road 1 Straight (X: 6 to 34, Y: -4.5 to 4.5)

            if (x >= 6.0f && x <= 34.0f && y >= -4.5f && y <= 4.5f)

            {

                clamped = pos;

                return true;

            }



            // 4. Connecting Road 1 Curve: Center (32, 10), radius 5.5 to 14.5, quadrant X >= 27, Y in [-4.5, 12.5]

            float d_c1 = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 10f) * (y - 10f));

            if (d_c1 >= 5.5f && d_c1 <= 14.5f && x >= 27.0f && y >= -4.5f && y <= 12.5f)

            {

                clamped = pos;

                return true;

            }



            // 5. R2 South Approach (X: 37.5 to 46.5, Y: 8.5 to 13.5)

            if (x >= 37.5f && x <= 46.5f && y >= 8.5f && y <= 13.5f)

            {

                clamped = pos;

                return true;

            }



            // 6. Roundabout 2: Center (42, 22), radius 2.8 to 10.6

            float d2 = Mathf.Sqrt((x - 42f) * (x - 42f) + (y - 22f) * (y - 22f));

            if (d2 >= 2.8f && d2 <= 10.6f)

            {

                clamped = pos;

                return true;

            }



            // 7. R2 North Exit (including Zebra Crossing: X: 37.5 to 46.5, Y: 30 to 46.5)

            if (x >= 37.5f && x <= 46.5f && y >= 30.0f && y <= 46.5f)

            {

                clamped = pos;

                return true;

            }



            // 8. Connecting Road 2 Curve 1: Center (34, 45), radius 4.0 to 12.2, quadrant X in [28, 46.5], Y in [40, 58]

            float d_c2_1 = Mathf.Sqrt((x - 34f) * (x - 34f) + (y - 45f) * (y - 45f));

            if (d_c2_1 >= 4.0f && d_c2_1 <= 12.2f && x >= 28.0f && x <= 46.5f && y >= 40.0f && y <= 58.0f)

            {

                clamped = pos;

                return true;

            }



            // 9. Connecting Road 2 Straight West (X: 6 to 36, Y: 48.5 to 57.5)

            if (x >= 6.0f && x <= 36.0f && y >= 48.5f && y <= 57.5f)

            {

                clamped = pos;

                return true;

            }



            // 10. Connecting Road 2 Curve 2: Center (8, 61), radius 4.0 to 12.2, quadrant X in [-4.5, 14], Y in [48, 66]

            float d_c2_2 = Mathf.Sqrt((x - 8f) * (x - 8f) + (y - 61f) * (y - 61f));

            if (d_c2_2 >= 4.0f && d_c2_2 <= 12.2f && x >= -4.5f && x <= 14.0f && y >= 48.0f && y <= 66.0f)

            {

                clamped = pos;

                return true;

            }



            // 11. R3 South Approach (X: -4.5 to 4.5, Y: 57 to 63.5)

            if (x >= -4.5f && x <= 4.5f && y >= 57.0f && y <= 63.5f)

            {

                clamped = pos;

                return true;

            }



            // 12. Roundabout 3: Center (0, 72), radius 3.0 to 12.2

            float d3 = Mathf.Sqrt(x * x + (y - 72f) * (y - 72f));

            if (d3 >= 3.0f && d3 <= 12.2f)

            {

                clamped = pos;

                return true;

            }



            // 13. R3 North Exit & Finish Corridor (X: -4.5 to 4.5, Y: 80 to 98.5)

            if (x >= -4.5f && x <= 4.5f && y >= 80.0f && y <= 98.5f)

            {

                clamped = pos;

                return true;

            }



            // Outside valid road surface (attempted to drive into grass)

            return false;

        }



        /// <summary>
        /// Level 7: Distracted Driving city street network.
        /// Strictly enforces asphalt limits along straight streets, parking bays, and Curved Park Way.
        /// </summary>
        private bool ClampLevel7(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)
        {
            // South Avenue (Y = -20, width 7.2 -> safe interior +/- 3.20)
            if (pos.x >= -38.20f && pos.x <= 38.20f && pos.y >= -23.20f && pos.y <= -16.80f) { clamped = pos; return true; }

            // SafeStop 1 Bay (Indian LHT: North verge of South Ave East, X: 10 to 20, Y: -20 to -12.1)
            if (pos.x >= 10.4f && pos.x <= 19.6f && pos.y >= -23.20f && pos.y <= -12.4f) { clamped = pos; return true; }

            // East Boulevard (X = 35, width 7.2)
            if (pos.x >= 31.80f && pos.x <= 38.20f && pos.y >= -23.20f && pos.y <= 23.20f) { clamped = pos; return true; }

            // North Avenue (Y = 20, width 7.2)
            if (pos.x >= -38.20f && pos.x <= 38.20f && pos.y >= 16.80f && pos.y <= 23.20f) { clamped = pos; return true; }

            // West Avenue (X = -35, width 7.2)
            if (pos.x >= -38.20f && pos.x <= -31.80f && pos.y >= -23.20f && pos.y <= 23.20f) { clamped = pos; return true; }

            // SafeStop 2 Bay (West Ave: X: -41.6 to -35, Y: -15 to -5)
            if (pos.x >= -41.2f && pos.x <= -31.80f && pos.y >= -14.6f && pos.y <= -5.4f) { clamped = pos; return true; }

            // Central Street (X = 0, width 7.2)
            if (pos.x >= -3.20f && pos.x <= 3.20f && pos.y >= -23.20f && pos.y <= 23.20f) { clamped = pos; return true; }

            // Side Road (Y = 0, X: -35 to 0, width 7.2)
            if (pos.x >= -38.20f && pos.x <= 3.20f && pos.y >= -3.20f && pos.y <= 3.20f) { clamped = pos; return true; }

            // Curved Park Way G1 cubic Bezier corridor: p0=(-26, 0), p1=(-26, 12), p2=(-18, 18), p3=(-10, 20), half-width 3.20
            Vector2 p0 = new Vector2(-26.0f, 0.0f);
            Vector2 p1 = new Vector2(-26.0f, 12.0f);
            Vector2 p2 = new Vector2(-18.0f, 18.0f);
            Vector2 p3 = new Vector2(-10.0f, 20.0f);

            if ((pos - p0).sqrMagnitude <= 3.45f * 3.45f || (pos - p3).sqrMagnitude <= 3.45f * 3.45f)
            {
                clamped = pos;
                return true;
            }

            const int samples = 32;
            const float maxCurveRadius = 3.18f;
            float bestDistSq = float.MaxValue;
            Vector2 bestClosest = p0;
            Vector2 prev = p0;
            for (int i = 1; i <= samples; i++)
            {
                float t = i / (float)samples;
                float u = 1f - t;
                Vector2 curr = (u * u * u) * p0 + (3f * u * u * t) * p1 + (3f * u * t * t) * p2 + (t * t * t) * p3;
                Vector2 seg = curr - prev;
                float segLenSq = seg.sqrMagnitude;
                float proj = segLenSq > 1e-6f ? Mathf.Clamp01(Vector2.Dot(pos - prev, seg) / segLenSq) : 0f;
                Vector2 closest = prev + seg * proj;
                float distSq = (pos - closest).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestClosest = closest;
                }
                prev = curr;
            }

            if (bestDistSq <= maxCurveRadius * maxCurveRadius)
            {
                clamped = pos;
                return true;
            }

            Vector2 dirOut = (pos - bestClosest);
            if (dirOut.sqrMagnitude > 1e-5f)
            {
                clamped = bestClosest + dirOut.normalized * (maxCurveRadius - 0.04f);
            }
            return false;
        }



        /// <summary>

        /// Level 6: Extreme Road Conditions.

        /// </summary>

        private bool ClampLevel6(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)

        {

            float x = pos.x;

            float y = pos.y;



            // 1. SW Avenue: X in [-49.5, -40.5], Y in [-47, -11]

            if (x >= -49.5f && x <= -40.5f && y >= -47f && y <= -11f) { clamped = pos; return true; }



            // 2. 90-Degree Corner area & South Connector: X in [-49.5, -10.5], Y in [-19.5, -10.5]

            if (x >= -49.5f && x <= -10.5f && y >= -19.5f && y <= -10.5f) { clamped = pos; return true; }



            // 3. TJunction Leg North connecting to Roundabout: X in [-19.5, -10.5], Y in [-19.5, 18.0f]

            if (x >= -19.5f && x <= -10.5f && y >= -19.5f && y <= 18.0f) { clamped = pos; return true; }



            // 4. S-Curve across southern valley from (-11.4, -15) to (20, -15) (cosine dip):

            if (x >= -14f && x <= 23f && y >= -28f && y <= -8f)

            {

                float t = Mathf.Clamp01((x - (-11.4f)) / (20f - (-11.4f)));

                float expectedY = -15f - 8f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * t));

                if (Mathf.Abs(y - expectedY) <= 5.8f) { clamped = pos; return true; }

            }



            // 5. East Depot Pad & Fork Approach: X in [18.0, 32.0], Y in [-21.5, 6.0]

            if (x >= 18.0f && x <= 32.0f && y >= -21.5f && y <= 6.0f) { clamped = pos; return true; }



            // 6. Branch A (Flooded Diagonal Route) from (25, 0) to (0, 25):

            if (x >= -3f && x <= 28f && y >= -3f && y <= 28f)

            {

                float distLine = Mathf.Abs(x + y - 25f) * 0.7071f;

                if (distLine <= 5.8f) { clamped = pos; return true; }

            }



            // 7. Branch B Detour:

            // CurveIn & East Detour (X in [21, 44], Y in [-3, 23])

            if (x >= 21.0f && x <= 44.0f && y >= -3.0f && y <= 23.0f) { clamped = pos; return true; }

            // North Arm & Merge Junction (X in [-6, 44], Y in [19.5, 30.5])

            if (x >= -6.0f && x <= 44.0f && y >= 19.5f && y <= 30.5f) { clamped = pos; return true; }



            // 8. Roundabout at (-15, 25): outer radius 11.5 + margin = 13.8, inner radius 2.6

            float distRb = Mathf.Sqrt((x - (-15f)) * (x - (-15f)) + (y - 25f) * (y - 25f));

            if (distRb >= 2.6f && distRb <= 13.8f) { clamped = pos; return true; }



            // 9. Roundabout West Arm & Logistics Hub: X in [-49, -10.5], Y in [19.5, 30.5]

            if (x >= -49.0f && x <= -10.5f && y >= 19.5f && y <= 30.5f) { clamped = pos; return true; }



            // 10. Roundabout North Arm: X in [-19.5, -10.5], Y in [32.0, 48.0]

            if (x >= -19.5f && x <= -10.5f && y >= 32.0f && y <= 48.0f) { clamped = pos; return true; }



            // 11. NW 90-Deg Corner: X in [-19.5, -7.5], Y in [40.5, 49.5]

            if (x >= -19.5f && x <= -7.5f && y >= 40.5f && y <= 49.5f) { clamped = pos; return true; }



            // 12. Northern Expressway: X in [-12, 53], Y in [40.5, 49.5]

            if (x >= -12.0f && x <= 53.0f && y >= 40.5f && y <= 49.5f) { clamped = pos; return true; }



            // 13. U-Turn Loop at (30, 37.5) / (30, 41.4):

            float distUt1 = Mathf.Sqrt((x - 30f) * (x - 30f) + (y - 37.5f) * (y - 37.5f));

            if (distUt1 >= 2.5f && distUt1 <= 12.8f && y <= 46.5f) { clamped = pos; return true; }

            float distUt2 = Mathf.Sqrt((x - 30f) * (x - 30f) + (y - 41.4f) * (y - 41.4f));

            if (distUt2 >= 2.5f && distUt2 <= 12.8f && y <= 46.5f) { clamped = pos; return true; }



            // 14. Regional Emergency Command Center Facility & Driveway (Mission 5 Goal):

            // Driveway from U-Turn loop / Expressway to Command Center & Depot Pad: X in [33, 56], Y in [31, 49]

            if (x >= 33.0f && x <= 56.0f && y >= 31.0f && y <= 49.0f) { clamped = pos; return true; }



            return false;

        }

        #endregion

    }

}

