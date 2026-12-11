using System;
using UnityEngine;

namespace TrafficTown2D.Level7
{
    public class Level7Ambulance : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private Vector3[] pathPoints;
        [SerializeField] private float speed = 5.5f;
        [SerializeField] private bool isActive = false;

        [Header("Emergency Lights")]
        [SerializeField] private SpriteRenderer redStrobe;
        [SerializeField] private SpriteRenderer blueStrobe;
        [SerializeField] private float strobeFrequency = 6f;

        [Header("Player Interaction")]
        [SerializeField] private float yieldCheckDistance = 8f;
        [SerializeField] private AudioSource sirenAudio;

        private int currentPointIndex = 0;
        private float strobeTimer = 0f;
        private bool yieldRewarded = false;
        private bool blockPenalized = false;
        private bool pausedForCollision = false;
        private float nextCollisionPenaltyTime = 0f;
        private Level7PlayerCar playerCar;

        public bool IsActive => isActive;
        public bool HasYielded => yieldRewarded;

        public void ActivateAmbulance(Vector3[] route)
        {
            if (route != null && route.Length > 0)
            {
                pathPoints = route;
                transform.position = route[0];
                currentPointIndex = 1;
            }
            isActive = true;
            yieldRewarded = false;
            blockPenalized = false;
            gameObject.SetActive(true);

            if (sirenAudio != null) sirenAudio.Play();

            if (Level7FocusManager.Instance != null)
            {
                Level7FocusManager.Instance.RecordSafeAction("EMERGENCY VEHICLE APPROACHING: Give way safely!", 10);
            }
        }

        public void DeactivateAmbulance()
        {
            isActive = false;
            if (sirenAudio != null) sirenAudio.Stop();
            gameObject.SetActive(false);
        }

        private void Start()
        {
            playerCar = FindAnyObjectByType<Level7PlayerCar>();
            if (!isActive) gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!isActive) return;

            // Strobe lights
            strobeTimer += Time.deltaTime * strobeFrequency;
            bool redOn = Mathf.Sin(strobeTimer) > 0f;
            if (redStrobe != null) redStrobe.enabled = redOn;
            if (blueStrobe != null) blueStrobe.enabled = !redOn;

            // Resume once player pulls aside out of ambulance path
            if (pausedForCollision)
            {
                if (playerCar == null || Vector2.Distance(playerCar.transform.position, transform.position) > 3.5f)
                {
                    pausedForCollision = false;
                }
                else
                {
                    return;
                }
            }

            // Move along path
            if (pathPoints != null && currentPointIndex < pathPoints.Length)
            {
                Vector3 target = pathPoints[currentPointIndex];
                Vector3 dir = (target - transform.position).normalized;

                if (dir != Vector3.zero)
                {
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                    transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }

                transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

                if (Vector3.Distance(transform.position, target) < 0.5f)
                {
                    currentPointIndex++;
                    if (currentPointIndex >= pathPoints.Length)
                    {
                        if (!blockPenalized)
                        {
                            yieldRewarded = true;
                        }
                        DeactivateAmbulance();
                        return;
                    }
                }
            }

            // Yield detection
            if (playerCar != null && !yieldRewarded && !blockPenalized)
            {
                float dist = Vector2.Distance(playerCar.transform.position, transform.position);
                if (dist < 18f && !yieldRewarded)
                {
                    // If player is stopped or in a safe stop zone or driving slowly to the side
                    bool pulledAside = playerCar.IsStopped || Level7SafeStopZone.IsPlayerInAnySafeStop() || playerCar.CurrentSpeedKmh < 12f;
                    if (pulledAside)
                    {
                        yieldRewarded = true;
                        if (Level7FocusManager.Instance != null)
                        {
                            Level7FocusManager.Instance.RecordSafeAction("EMERGENCY YIELD: Successfully pulled aside for ambulance!", 25);
                        }
                        Level7UIController ui = FindAnyObjectByType<Level7UIController>();
                        if (ui != null)
                        {
                            ui.ShowFeedback("[OK] EMERGENCY YIELD: Successfully yielded to ambulance!", true);
                        }
                    }
                    else if (dist < 4.0f && playerCar.ForwardSpeed > 0f)
                    {
                        blockPenalized = true;
                        if (Level7FocusManager.Instance != null)
                        {
                            Level7FocusManager.Instance.RecordViolation("FAILURE TO YIELD: Ambulance was blocked while moving!", 35, 20f);
                        }
                        Level7UIController ui = FindAnyObjectByType<Level7UIController>();
                        if (ui != null)
                        {
                            ui.ShowFeedback("[!] FAILED TO YIELD: Pulled in front of emergency vehicle!", false);
                        }
                    }
                    else if (dist < 14f)
                    {
                        Level7UIController ui = FindAnyObjectByType<Level7UIController>();
                        if (ui != null)
                        {
                            ui.ShowFeedback("[!] EMERGENCY VEHICLE APPROACHING! Slow down and pull aside to yield!", false);
                        }
                    }
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandleCollisionWithPlayer(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandleCollisionWithPlayer(collision.collider);
        }

        private void HandleCollisionWithPlayer(Collider2D other)
        {
            if (!isActive || other == null) return;
            Level7PlayerCar car = other.GetComponentInParent<Level7PlayerCar>();
            if (car == null) return;

            pausedForCollision = true;
            Rigidbody2D ambRb = GetComponent<Rigidbody2D>();
            if (ambRb != null)
            {
                ambRb.linearVelocity = Vector2.zero;
                ambRb.angularVelocity = 0f;
            }

            Rigidbody2D carRb = car.GetComponent<Rigidbody2D>();
            if (carRb != null)
            {
                carRb.linearVelocity = Vector2.zero;
                carRb.angularVelocity = 0f;
            }

            if (Time.unscaledTime >= nextCollisionPenaltyTime)
            {
                nextCollisionPenaltyTime = Time.unscaledTime + 2.5f;
                const string msg = "Emergency Vehicle! Pull over to the left shoulder and stop to let the ambulance pass.";
                if (Level7FocusManager.Instance != null)
                {
                    Level7FocusManager.Instance.RecordViolation(msg, 10, 10f);
                }
                Level7UIController ui = FindAnyObjectByType<Level7UIController>();
                if (ui != null)
                {
                    ui.ShowFeedback(msg, false);
                }
            }
        }
    }
}
