using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level7
{
    [RequireComponent(typeof(Collider2D))]
    public class Level7SafeStopZone : MonoBehaviour
    {
        public static readonly List<Level7SafeStopZone> AllZones = new List<Level7SafeStopZone>();

        [Header("Zone Identity")]
        [SerializeField] private string zoneName = "Safe Stop Bay";

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer bayRenderer;
        [SerializeField] private Color normalColor = new Color(0.20f, 0.65f, 0.32f, 0.45f);
        [SerializeField] private Color activeStopColor = new Color(0.15f, 0.85f, 0.40f, 0.80f);

        private bool playerInside = false;
        private bool isCurrentlySafeStop = false;
        private Level7PlayerCar playerCar;
        private BoxCollider2D boxCol;
        private float stoppedDuration = 0f;
        private bool hasRecordedThisStop = false;

        public string ZoneName => zoneName;
        public bool PlayerInside => playerInside;
        public bool IsCurrentlySafeStop => isCurrentlySafeStop;

        public static event Action<bool, string> AnySafeStopChanged;

        private void Awake()
        {
            boxCol = GetComponent<BoxCollider2D>();
        }

        private void OnEnable()
        {
            if (!AllZones.Contains(this)) AllZones.Add(this);
        }

        private void OnDisable()
        {
            AllZones.Remove(this);
            if (isCurrentlySafeStop)
            {
                isCurrentlySafeStop = false;
                AnySafeStopChanged?.Invoke(false, zoneName);
            }
        }

        public static void ResetAllZones()
        {
            for (int i = 0; i < AllZones.Count; i++)
            {
                if (AllZones[i] != null)
                {
                    AllZones[i].hasRecordedThisStop = false;
                    AllZones[i].stoppedDuration = 0f;
                    AllZones[i].SetSafeStopState(false);
                }
            }
        }

        public static bool IsPlayerInAnySafeStop()
        {
            for (int i = 0; i < AllZones.Count; i++)
            {
                if (AllZones[i] != null && AllZones[i].IsCurrentlySafeStop)
                    return true;
            }
            return false;
        }

        public static Level7SafeStopZone GetActiveSafeStopZone()
        {
            for (int i = 0; i < AllZones.Count; i++)
            {
                if (AllZones[i] != null && AllZones[i].IsCurrentlySafeStop)
                    return AllZones[i];
            }
            return null;
        }

        private void Update()
        {
            if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<Level7PlayerCar>();
            }

            if (playerCar != null)
            {
                if (boxCol != null)
                {
                    Vector2 carPos = playerCar.transform.position;
                    // Check bounds directly in case physics trigger was missed or sleeping
                    bool inBounds = boxCol.bounds.Contains(carPos);
                    if (inBounds)
                    {
                        playerInside = true;
                    }
                    else if (playerInside && Vector2.Distance(carPos, transform.position) > (boxCol.size.x + 2f))
                    {
                        playerInside = false;
                    }
                }

                if (playerInside)
                {
                    bool stopped = playerCar.IsStopped || playerCar.CurrentSpeedKmh < 2.0f;
                    SetSafeStopState(stopped);

                    if (stopped)
                    {
                        stoppedDuration += Time.deltaTime;
                        if (stoppedDuration >= 0.15f && !hasRecordedThisStop)
                        {
                            hasRecordedThisStop = true;
                            if (Level7MissionManager.Instance != null)
                            {
                                Level7MissionManager.Instance.HasCompletedSafeStopInCurrentMission = true;
                                Level7MissionManager.Instance.OnSafeStopCompleted();
                            }
                            if (Level7FocusManager.Instance != null)
                            {
                                Level7FocusManager.Instance.RecordSafeStopInteraction(null);
                            }
                            Level7UIController ui = FindAnyObjectByType<Level7UIController>();
                            if (ui != null)
                            {
                                ui.ShowFeedback("[OK] SAFE STOP COMPLETED! Pull-over requirement satisfied. Proceed to South Terminal.", true);
                                ui.SetMissionSubGoalStatus(0, 1);
                                ui.SetMissionGoalStatus(1);
                            }
                        }
                    }
                    else
                    {
                        stoppedDuration = 0f;
                    }
                }
                else
                {
                    stoppedDuration = 0f;
                    hasRecordedThisStop = false;
                    SetSafeStopState(false);
                    if (Level7MissionManager.Instance != null && Level7MissionManager.Instance.HasCompletedSafeStopInCurrentMission)
                    {
                        Level7DistractionManager.Instance?.DismissDistraction(false);
                    }
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            Level7PlayerCar car = collision.GetComponent<Level7PlayerCar>();
            if (car == null) car = collision.GetComponentInParent<Level7PlayerCar>();

            if (car != null)
            {
                playerInside = true;
                playerCar = car;
            }
        }

        private void OnTriggerStay2D(Collider2D collision)
        {
            if (playerCar == null)
            {
                playerCar = collision.GetComponent<Level7PlayerCar>() ?? collision.GetComponentInParent<Level7PlayerCar>();
            }
            if (playerCar != null)
            {
                playerInside = true;
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            Level7PlayerCar car = collision.GetComponent<Level7PlayerCar>();
            if (car == null) car = collision.GetComponentInParent<Level7PlayerCar>();

            if (car != null)
            {
                playerInside = false;
                stoppedDuration = 0f;
                hasRecordedThisStop = false;
                SetSafeStopState(false);
                if (Level7MissionManager.Instance != null && Level7MissionManager.Instance.HasCompletedSafeStopInCurrentMission)
                {
                    Level7DistractionManager.Instance?.DismissDistraction(false);
                }
            }
        }

        private void SetSafeStopState(bool safe)
        {
            if (isCurrentlySafeStop != safe)
            {
                isCurrentlySafeStop = safe;
                if (bayRenderer != null)
                {
                    bayRenderer.color = isCurrentlySafeStop ? activeStopColor : normalColor;
                }
                AnySafeStopChanged?.Invoke(isCurrentlySafeStop, zoneName);
            }
        }
    }
}
