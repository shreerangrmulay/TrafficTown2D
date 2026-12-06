using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Controls a Level 10 railway crossing: animated boom gates (if manned),
    /// alternating wig-wag red flashing lights, bell sound coordination,
    /// and zone/rule boundary checks (stop line, keep-clear box, crosswalk, double-yellow).
    /// </summary>
    public class RailwayCrossingController : MonoBehaviour
    {
        public static readonly List<RailwayCrossingController> AllCrossings = new List<RailwayCrossingController>();

        [Header("Crossing Identity")]
        public int crossingIndex = 1;
        public string gateCode = "10-A";
        public bool isManned = true;
        public bool isDoubleTrack = false;
        public float roadCenterX = 0f;
        public float crossingCenterY = 30f;

        [Header("Zone Y Coordinates")]
        public float doubleYellowStartY;
        public float doubleYellowEndY;
        public float stopLineY;
        public float keepClearMinY;
        public float keepClearMaxY;
        public float crosswalkMinY;
        public float crosswalkMaxY;
        public float nearGateY;
        public float farGateY;

        [Header("Hardware References")]
        public Transform nearArmPivot;
        public Transform farArmPivot;
        public SpriteRenderer nearLampLeft;
        public SpriteRenderer nearLampRight;
        public SpriteRenderer farLampLeft;
        public SpriteRenderer farLampRight;
        public SpriteRenderer nearHaloLeft;
        public SpriteRenderer nearHaloRight;

        private bool isWarningActive;
        private bool targetGatesClosed;
        private float openAmount = 1f; // 1 = 100% upright, 0 = horizontal closed
        private float flashTimer;
        private bool flashSideA;
        private bool ringBell = true;

        private static readonly Color LampBrightRed = new Color(1f, 0.14f, 0.12f, 1f);
        private static readonly Color LampHaloRed = new Color(1f, 0.2f, 0.15f, 0.42f);
        private static readonly Color LampDim = new Color(0.28f, 0.08f, 0.08f, 0.9f);
        private static readonly Color LampOff = new Color(0.22f, 0.06f, 0.06f, 1f);

        public bool IsWarningActive => isWarningActive;
        public float OpenAmount => openAmount;
        public bool AreGatesCompletelyOpen => !isManned || (!targetGatesClosed && openAmount >= 0.985f);
        public bool AreGatesClosed => isManned && openAmount <= 0.35f;
        public bool AreLightsCompletelyOff => !isWarningActive;
        public bool IsSafeToCross => AreLightsCompletelyOff && AreGatesCompletelyOpen;

        private void OnEnable()
        {
            if (!AllCrossings.Contains(this)) AllCrossings.Add(this);
        }

        private void OnDisable()
        {
            AllCrossings.Remove(this);
            SyncAudioBellState();
        }

        private void Start()
        {
            ApplyGateRotation();
            ApplyLampColors(false, false);
        }

        /// <summary>Activates or deactivates flashing lights, bell audio, and boom gates.</summary>
        public void SetWarningAndGates(bool lightsActive, bool closeGates, bool playBell = true)
        {
            isWarningActive = lightsActive;
            ringBell = playBell;
            targetGatesClosed = isManned && closeGates;
            if (!lightsActive)
            {
                flashTimer = 0f;
                ApplyLampColors(false, false);
            }
            SyncAudioBellState();
        }

        /// <summary>Resets crossing immediately to an open, silent state.</summary>
        public void ResetCrossingInstant(bool startOpen = true)
        {
            isWarningActive = false;
            targetGatesClosed = !startOpen && isManned;
            openAmount = startOpen ? 1f : 0f;
            flashTimer = 0f;
            flashSideA = false;
            ApplyGateRotation();
            ApplyLampColors(false, false);
            SyncAudioBellState();
        }

        private void Update()
        {
            if (isManned)
            {
                float target = targetGatesClosed ? 0f : 1f;
                float speed = targetGatesClosed ? 0.95f : 0.72f;
                if (!Mathf.Approximately(openAmount, target))
                {
                    openAmount = Mathf.MoveTowards(openAmount, target, speed * Time.deltaTime);
                    ApplyGateRotation();
                }
            }

            if (isWarningActive)
            {
                flashTimer += Time.deltaTime;
                if (flashTimer >= 0.28f)
                {
                    flashTimer = 0f;
                    flashSideA = !flashSideA;
                }
                ApplyLampColors(true, flashSideA);
            }
        }

        private void ApplyGateRotation()
        {
            if (nearArmPivot != null)
            {
                nearArmPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 84f, openAmount));
            }
            if (farArmPivot != null)
            {
                farArmPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -84f, openAmount));
            }
        }

        private void ApplyLampColors(bool active, bool sideA)
        {
            if (!isManned) return;

            Color cA = !active ? LampOff : (sideA ? LampBrightRed : LampDim);
            Color cB = !active ? LampOff : (!sideA ? LampBrightRed : LampDim);

            if (nearLampLeft != null) nearLampLeft.color = cA;
            if (nearLampRight != null) nearLampRight.color = cB;
            if (farLampLeft != null) farLampLeft.color = cA;
            if (farLampRight != null) farLampRight.color = cB;

            if (nearHaloLeft != null)
            {
                nearHaloLeft.enabled = active && sideA;
                nearHaloLeft.color = LampHaloRed;
            }
            if (nearHaloRight != null)
            {
                nearHaloRight.enabled = active && !sideA;
                nearHaloRight.color = LampHaloRed;
            }
        }

        private static void SyncAudioBellState()
        {
            if (Level10Audio.Instance == null) return;
            bool anyBell = false;
            for (int i = 0; i < AllCrossings.Count; i++)
            {
                RailwayCrossingController c = AllCrossings[i];
                if (c != null && c.isActiveAndEnabled && c.isWarningActive && c.ringBell)
                {
                    anyBell = true;
                    break;
                }
            }
            Level10Audio.Instance.SetCrossingBellActive(anyBell);
        }

        public bool IsInsideDoubleYellowZone(Vector2 pos)
        {
            return doubleYellowEndY > doubleYellowStartY && pos.y >= doubleYellowStartY && pos.y <= doubleYellowEndY;
        }

        public bool IsInWrongOvertakingLane(Vector2 pos)
        {
            return pos.x > roadCenterX + 0.18f;
        }

        public bool IsInsideKeepClearBox(Vector2 pos)
        {
            return pos.y >= keepClearMinY && pos.y <= keepClearMaxY && Mathf.Abs(pos.x - roadCenterX) <= 4.1f;
        }

        public bool IsInsideCrosswalkBuffer(Vector2 pos)
        {
            return crosswalkMaxY > crosswalkMinY && pos.y >= crosswalkMinY && pos.y <= crosswalkMaxY;
        }
    }
}
