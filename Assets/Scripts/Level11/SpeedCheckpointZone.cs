using System;
using UnityEngine;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// 40 km/h Urban Speed-Limit & Traffic Police Checkpoint Trigger Zone.
    /// Monitors bike speed inside the checkpoint against the 40 km/h limit (+2 km/h grace buffer = 42 km/h)
    /// and reports speeding violations once per pass with cooldown + traffic officer warning UI.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class SpeedCheckpointZone : MonoBehaviour
    {
        [SerializeField] private float maxAllowedKmh = 40f;
        [SerializeField] private float graceBufferKmh = 2f;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private Transform trafficOfficer;

        private bool insideZone;
        private bool violatedThisPass;
        private bool clearedCleanly;
        private float violationCooldown;

        public bool ClearedCleanly => clearedCleanly;
        public event Action<bool> OfficerWarningChanged;
        public event Action CheckpointPassedSafely;

        public void Configure(LevelUIController uiCtrl, Transform officerTransform, float limitKmh = 40f, float graceKmh = 2f)
        {
            levelUI = uiCtrl;
            trafficOfficer = officerTransform;
            maxAllowedKmh = limitKmh;
            graceBufferKmh = graceKmh;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Update()
        {
            if (violationCooldown > 0f) violationCooldown -= Time.deltaTime;

            if (insideZone && violatedThisPass && trafficOfficer != null)
            {
                float wave = Mathf.Sin(Time.time * 16f) * 14f;
                trafficOfficer.localRotation = Quaternion.Euler(0f, 0f, 90f + wave);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            insideZone = true;
            violatedThisPass = false;
            CheckSpeed(bike);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!insideZone) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;
            CheckSpeed(bike);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            insideZone = false;
            OfficerWarningChanged?.Invoke(false);
            if (trafficOfficer != null) trafficOfficer.localRotation = Quaternion.Euler(0f, 0f, 90f);

            if (!violatedThisPass && !clearedCleanly)
            {
                clearedCleanly = true;
                levelUI?.ReportSafeAction("40 km/h Police Speed Checkpoint Cleared Safely! (+15 pts)", 15);
                CheckpointPassedSafely?.Invoke();
            }
        }

        private void CheckSpeed(BikeController bike)
        {
            float threshold = maxAllowedKmh + graceBufferKmh;
            if (!violatedThisPass && violationCooldown <= 0f && bike.CurrentSpeedKmh > threshold)
            {
                violatedThisPass = true;
                violationCooldown = 3.5f;
                OfficerWarningChanged?.Invoke(true);
                levelUI?.ReportRuleViolation(
                    $"SPEEDING AT POLICE CHECKPOINT ({Mathf.RoundToInt(bike.CurrentSpeedKmh)} km/h > 40 km/h)! Slow down immediately! (-25 pts)",
                    25);
            }
        }
    }
}
