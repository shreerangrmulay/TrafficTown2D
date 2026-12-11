using UnityEngine;
using TrafficTown2D.Level11;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// Pedestrian NPC walking across the Level 13 Free-Left Slip Lane crosswalk with bobbing animation
    /// and curb pauses. Triggers reliable crossing once the player bike approaches Junction 2.
    /// </summary>
    public class Level13SlipPedestrian : MonoBehaviour
    {
        [SerializeField] private Vector3 curbStart = new Vector3(-13.4f, 110.2f, 0f);
        [SerializeField] private Vector3 islandEnd = new Vector3(-5.8f, 105.6f, 0f);
        [SerializeField] private float walkSpeed = 1.65f;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float activationMinY = 62f;

        private bool activatedByApproach;
        private bool walkingToIsland = true;
        private float pauseTimer = 0.2f;
        private float stepTimer;

        public bool IsBlockingCrosswalk
        {
            get
            {
                if (!activatedByApproach || pauseTimer > 0f) return false;
                // Blocking whenever inside or stepping directly onto the slip-lane roadway
                float t = InverseLerpVector(curbStart, islandEnd, transform.position);
                return t >= 0.08f && t <= 0.92f;
            }
        }

        public void Configure(Vector3 start, Vector3 end, float speed, Transform visual, float triggerBikeY = 62f)
        {
            curbStart = start;
            islandEnd = end;
            walkSpeed = speed;
            visualRoot = visual;
            activationMinY = triggerBikeY;
            transform.position = curbStart;
            OrientTowards(islandEnd);
        }

        private void Update()
        {
            if (Time.timeScale <= 0.01f) return;

            if (!activatedByApproach)
            {
                BikeController bike = FindAnyObjectByType<BikeController>();
                if (bike != null && bike.transform.position.y >= activationMinY)
                {
                    activatedByApproach = true;
                    pauseTimer = 0f;
                    walkingToIsland = true;
                    transform.position = curbStart;
                }
                else
                {
                    return;
                }
            }

            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
                return;
            }

            Vector3 target = walkingToIsland ? islandEnd : curbStart;
            OrientTowards(target);
            transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);

            stepTimer += Time.deltaTime * 8.5f;
            if (visualRoot != null)
            {
                visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(stepTimer)) * 0.07f, 0f);
            }

            if (Vector3.Distance(transform.position, target) < 0.12f)
            {
                walkingToIsland = !walkingToIsland;
                pauseTimer = 2.6f;
                if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
            }
        }

        private void OrientTowards(Vector3 target)
        {
            Vector3 d = target - transform.position;
            if (d.sqrMagnitude > 0.001f)
            {
                float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.Euler(0f, 0f, deg);
            }
        }

        private static float InverseLerpVector(Vector3 a, Vector3 b, Vector3 value)
        {
            Vector3 ab = b - a;
            float sqr = ab.sqrMagnitude;
            if (sqr < 0.0001f) return 0f;
            return Mathf.Clamp01(Vector3.Dot(value - a, ab) / sqr);
        }
    }
}
