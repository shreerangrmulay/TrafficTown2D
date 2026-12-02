using System;
using UnityEngine;
using TrafficTown2D.Core;
using TrafficTown2D.Level3;

namespace TrafficTown2D.Level8
{
    public class Level8Pedestrian : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private Vector3 startPos = new Vector3(-4.2f, 195f, 0f);
        [SerializeField] private Vector3 targetPos = new Vector3(4.2f, 195f, 0f);
        [SerializeField] private float walkSpeed = 1.25f;
        [SerializeField] private bool isActive = false;
        [SerializeField] private float triggerApproachY = 178f;

        [Header("Visuals")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer headRenderer;

        private float walkCycle = 0f;
        private bool hasStartedWalking = false;
        private bool hasCleared = false;
        private bool yieldRewarded = false;
        private bool yieldFailTriggered = false;
        private Level3PlayerCar playerCar;

        public bool IsActive => isActive;
        public bool IsCrossing => isActive && hasStartedWalking && !hasCleared && Mathf.Abs(transform.position.x) < 3.4f;
        public bool HasCleared => hasCleared;
        public bool YieldRewarded => yieldRewarded;

        public static event Action PedestrianCleared;
        public static event Action<bool> SafeYieldDetected;

        public void Configure(Vector3 start, Vector3 target, float speed)
        {
            startPos = start;
            targetPos = target;
            walkSpeed = speed;
        }

        public void SetVisualRoot(Transform root)
        {
            visualRoot = root;
        }

        public void ActivateFromConfigured()
        {
            transform.position = startPos;
            OrientTowardsTarget();
            isActive = true;
            hasStartedWalking = false;
            hasCleared = false;
            yieldRewarded = false;
            yieldFailTriggered = false;
            if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
            gameObject.SetActive(true);
        }

        public void ActivatePedestrian(Vector3 start, Vector3 target, float speed = 1.25f)
        {
            startPos = start;
            targetPos = target;
            walkSpeed = speed;
            ActivateFromConfigured();
        }

        public void ResetPedestrian()
        {
            isActive = false;
            hasStartedWalking = false;
            hasCleared = false;
            yieldRewarded = false;
            yieldFailTriggered = false;
            transform.position = startPos;
            if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
            gameObject.SetActive(false);
        }

        private void OrientTowardsTarget()
        {
            Vector3 dir = targetPos - startPos;
            if (dir.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        public static bool AreAnyPedestriansCrossing()
        {
            var peds = UnityEngine.Object.FindObjectsByType<Level8Pedestrian>(FindObjectsSortMode.None);
            foreach (var p in peds)
            {
                if (p != null && p.gameObject.activeInHierarchy && !p.HasCleared && (p.IsCrossing || p.hasStartedWalking))
                    return true;
            }
            return false;
        }

        public static bool HaveAllPedestriansCleared()
        {
            var peds = UnityEngine.Object.FindObjectsByType<Level8Pedestrian>(FindObjectsSortMode.None);
            if (peds.Length == 0) return true;
            foreach (var p in peds)
            {
                if (p != null && p.gameObject.activeInHierarchy && !p.HasCleared)
                    return false;
            }
            return true;
        }

        public static int GetClearedPedestrianCount()
        {
            var peds = UnityEngine.Object.FindObjectsByType<Level8Pedestrian>(FindObjectsSortMode.None);
            int count = 0;
            foreach (var p in peds)
            {
                if (p != null && p.gameObject.activeInHierarchy && p.HasCleared)
                    count++;
            }
            return count;
        }

        public static int GetTotalPedestrianCount()
        {
            var peds = UnityEngine.Object.FindObjectsByType<Level8Pedestrian>(FindObjectsSortMode.None);
            int count = 0;
            foreach (var p in peds)
            {
                if (p != null && p.gameObject.activeInHierarchy) count++;
            }
            return count;
        }

        private void Start()
        {
            playerCar = UnityEngine.Object.FindAnyObjectByType<Level3PlayerCar>();
        }

        private void Update()
        {
            if (!isActive) return;

            if (playerCar == null)
            {
                playerCar = UnityEngine.Object.FindAnyObjectByType<Level3PlayerCar>();
            }

            if (playerCar != null && !hasStartedWalking && playerCar.transform.position.y >= triggerApproachY)
            {
                hasStartedWalking = true;
            }

            if (hasStartedWalking && !hasCleared)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPos, walkSpeed * Time.deltaTime);

                // Subtle walking bob on visual root (consistent with Level 3 & Level 5 pedestrians)
                walkCycle += Time.deltaTime * 8.5f;
                float bob = Mathf.Abs(Mathf.Sin(walkCycle)) * 0.08f;
                if (visualRoot != null)
                {
                    visualRoot.localPosition = new Vector3(0f, bob, 0f);
                }
                else if (headRenderer != null)
                {
                    headRenderer.transform.localPosition = new Vector3(0f, 0.45f + bob, 0f);
                }

                if (Vector3.Distance(transform.position, targetPos) < 0.15f)
                {
                    hasCleared = true;
                    if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
                    PedestrianCleared?.Invoke();
                }
            }

            // Evaluate player stopping / yielding before stop line (Y = 193.5)
            if (playerCar != null && !yieldRewarded && !yieldFailTriggered &&
                (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing))
            {
                float playerY = playerCar.transform.position.y;
                if (playerY >= 184f && playerY <= 194.5f)
                {
                    if (playerCar.IsStopped || playerCar.ForwardSpeed < 0.5f)
                    {
                        yieldRewarded = true;
                        SafeYieldDetected?.Invoke(true);
                        Level8OvertakeManager.Instance?.AddScore(15, "[OK] SAFE YIELD: Patiently waiting for pedestrians to cross!");
                    }
                }
                else if (playerY > 194.5f && playerY < 198.5f && IsCrossing)
                {
                    yieldFailTriggered = true;
                    SafeYieldDetected?.Invoke(false);
                    Level8OvertakeManager.Instance?.RecordMistake(35, "[!] VIOLATION: Failed to yield to pedestrians on crosswalk!");
                    Level8OvertakeManager.Instance?.TriggerFail("Mission 4 Failed!\n\nYou drove onto the zebra crossing while pedestrians were crossing!\nAlways stop behind the white stop line until all pedestrians have crossed safely.");
                }
            }
        }
    }
}
