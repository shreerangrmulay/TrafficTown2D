using System;
using UnityEngine;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level12
{
    /// <summary>
    /// Stationary breakdown delivery van/auto-rickshaw blocking Lane 1 with flashing amber hazard lights.
    /// Monitors safe overtaking into Lane 2 without swerving into Lane 3 traffic.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class HazardObstacleVehicle : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] hazardLamps;
        [SerializeField] private float blinkInterval = 0.35f;
        [SerializeField] private LevelUIController levelUI;

        private float blinkTimer;
        private bool lampsLit;
        private bool overtakeCompleted;
        private bool swervedIntoLane3;
        private bool enteredWithoutSignal;
        private float warnCooldown;

        public bool OvertakeCompleted => overtakeCompleted;
        public event Action HazardOvertakenSafely;

        public void Configure(SpriteRenderer[] lamps, LevelUIController uiCtrl)
        {
            hazardLamps = lamps;
            levelUI = uiCtrl;
        }

        private void Update()
        {
            if (warnCooldown > 0f) warnCooldown -= Time.deltaTime;

            blinkTimer += Time.deltaTime;
            if (blinkTimer >= blinkInterval)
            {
                blinkTimer = 0f;
                lampsLit = !lampsLit;
                ApplyLampColors();
            }
        }

        private void ApplyLampColors()
        {
            if (hazardLamps == null) return;
            Color c = lampsLit ? new Color(1f, 0.72f, 0.05f, 1f) : new Color(0.35f, 0.22f, 0.02f, 0.35f);
            for (int i = 0; i < hazardLamps.Length; i++)
            {
                if (hazardLamps[i] != null) hazardLamps[i].color = c;
            }
        }

        public void HandlePassZoneStay(BikeController bike)
        {
            if (bike == null || overtakeCompleted) return;
            float bx = bike.transform.position.x;
            float by = bike.transform.position.y;

            if (bx > 1.85f && warnCooldown <= 0f)
            {
                swervedIntoLane3 = true;
                warnCooldown = 2.5f;
                levelUI?.ReportRuleViolation("Do not swerve into Lane 3 while overtaking the hazard van! Stay in Lane 2! (-15 pts)", 15);
            }

            if (by >= transform.position.y + 4.5f && bx >= -1.8f && bx <= 1.8f)
            {
                overtakeCompleted = true;
                if (!swervedIntoLane3 && !enteredWithoutSignal)
                {
                    levelUI?.ReportSafeAction("Clean Hazard Van Overtake in Lane 2! Watch ahead for the solid-line junction (+15 pts).", 15);
                }
                HazardOvertakenSafely?.Invoke();
            }
        }

        public void HandlePassZoneEnter(BikeController bike)
        {
            if (bike == null || overtakeCompleted) return;
            if (bike.transform.position.x < -1.85f && !bike.RightSignalActive)
            {
                enteredWithoutSignal = true;
            }
        }
    }

    /// <summary>Helper child trigger around HazardObstacleVehicle covering the Lane 2/3 overtake zone.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class HazardPassZoneRelay : MonoBehaviour
    {
        [SerializeField] private HazardObstacleVehicle owner;

        public void SetOwner(HazardObstacleVehicle hazardOwner) => owner = hazardOwner;

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandlePassZoneEnter(bike);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandlePassZoneStay(bike);
        }
    }
}
