using System;
using UnityEngine;
using TrafficTown2D.Level3;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// BoxCollider2D (Is Trigger) covering the Zebra Crosswalk directly ahead of the Advance Stop-Box.
    /// Triggers a Stop-Line / Pedestrian Crosswalk Encroachment violation if entered while the signal is Red.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZebraEncroachmentZone : MonoBehaviour
    {
        [SerializeField] private Level3TrafficLight junction1Light;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private float violationCooldown = 2.8f;

        private float cooldownTimer;

        public bool HasEncroached { get; private set; }
        public event Action ZebraEncroached;

        public void Configure(Level3TrafficLight lightCtrl, LevelUIController uiCtrl)
        {
            junction1Light = lightCtrl;
            levelUI = uiCtrl;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        }

        private void OnTriggerEnter2D(Collider2D other) => CheckEncroachment(other);

        private void OnTriggerStay2D(Collider2D other) => CheckEncroachment(other);

        private void CheckEncroachment(Collider2D other)
        {
            if (cooldownTimer > 0f) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (junction1Light != null && junction1Light.CurrentState != SignalState.Green)
            {
                HasEncroached = true;
                cooldownTimer = violationCooldown;
                levelUI?.ReportRuleViolation(
                    "Stop-Line / Pedestrian Crosswalk Encroachment! Stay behind the zebra crossing on RED! (-20 pts)",
                    20);
                ZebraEncroached?.Invoke();
            }
        }
    }
}
