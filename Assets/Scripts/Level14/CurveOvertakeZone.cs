using System;
using UnityEngine;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level14
{
    /// <summary>
    /// Monitors Stage 4 Blind Curve & Horn-Tap Discipline:
    /// - Prohibits crossing the continuous solid center line or overtaking inside the curve.
    /// - Rewards pressing Horn [G/B] on approach and penalizes exiting without sounding horn.
    /// </summary>
    public class CurveOvertakeZone : MonoBehaviour
    {
        [SerializeField] private BikeController bike;
        [SerializeField] private BikeHornController hornController;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private float curveApproachStartY = 88f;
        [SerializeField] private float curveSolidStartY = 98f;
        [SerializeField] private float curveEndY = 154f;

        private bool approachPromptShown;
        private bool hornSoundedInZone;
        private bool curveExitChecked;
        private float solidViolationCooldown;

        public bool CurveCleared => curveExitChecked;
        public bool HornSoundedForCurve => hornSoundedInZone;
        public bool HadCurveViolation { get; private set; }

        public event Action BlindCurveCompleted;

        public void Configure(BikeController bikeCtrl, BikeHornController hornCtrl, LevelUIController uiCtrl)
        {
            bike = bikeCtrl;
            hornController = hornCtrl;
            levelUI = uiCtrl;
        }

        private void OnEnable()
        {
            if (hornController != null)
            {
                hornController.HornSounded -= OnHornSounded;
                hornController.HornSounded += OnHornSounded;
            }
        }

        private void OnDisable()
        {
            if (hornController != null)
            {
                hornController.HornSounded -= OnHornSounded;
            }
        }

        public void BindHorn(BikeHornController hornCtrl)
        {
            if (hornController != null) hornController.HornSounded -= OnHornSounded;
            hornController = hornCtrl;
            if (hornController != null) hornController.HornSounded += OnHornSounded;
        }

        private void OnHornSounded()
        {
            if (bike == null || hornSoundedInZone) return;
            float py = bike.transform.position.y;
            if (py >= curveApproachStartY - 4f && py <= curveEndY)
            {
                hornSoundedInZone = true;
                levelUI?.ReportSafeAction("Horn sounded before blind curve! Hold your lane through the curve (+15 pts).", 15);
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0.01f || bike == null) return;
            if (solidViolationCooldown > 0f) solidViolationCooldown -= Time.deltaTime;

            float py = bike.transform.position.y;
            float px = bike.transform.position.x;

            if (!approachPromptShown && py >= curveApproachStartY && py < curveSolidStartY)
            {
                approachPromptShown = true;
                FeedbackController fb = FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
                if (fb != null) fb.Show("Blind Curve Ahead! Sound Horn [G/B] & do NOT cross the solid line!");
            }

            // Rule C: No Overtaking across the solid center line inside the blind curve (Y = 98..154)
            if (py >= curveSolidStartY && py <= curveEndY)
            {
                float centerX = Level14RoadMath.RoadCenterX(py);
                if (px > centerX - 0.12f && solidViolationCooldown <= 0f)
                {
                    solidViolationCooldown = 2.8f;
                    HadCurveViolation = true;
                    levelUI?.ReportRuleViolation(
                        "Dangerous Overtaking on Blind Curve! Never cross the continuous solid center line! (-25 pts)",
                        25);
                }
            }

            // Rule D: Verify Horn was sounded before exiting the blind curve
            if (!curveExitChecked && py >= curveEndY)
            {
                curveExitChecked = true;
                if (!hornSoundedInZone)
                {
                    HadCurveViolation = true;
                    levelUI?.ReportRuleViolation(
                        "Missed Blind-Curve Horn Warning! Sound Horn [G/B] before entering blind curves! (-15 pts)",
                        15);
                }
                else if (!HadCurveViolation)
                {
                    levelUI?.ReportSafeAction(
                        "Blind Curve Cleared Safely! Now signal RIGHT [E/X] to overtake on the broken straightaway.",
                        10);
                }
                BlindCurveCompleted?.Invoke();
            }
        }
    }
}
