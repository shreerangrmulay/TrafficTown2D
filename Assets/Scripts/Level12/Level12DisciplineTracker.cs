using System.Collections.Generic;
using UnityEngine;
using TrafficTown2D.Level11;

namespace TrafficTown2D.Level12
{
    /// <summary>
    /// Shared tracker for rolling-window zig-zag detection and continuous turn-signal duration in Level 12.
    /// </summary>
    public class Level12DisciplineTracker : MonoBehaviour
    {
        public float LeftSignalHeldSeconds { get; private set; }
        public float RightSignalHeldSeconds { get; private set; }
        public bool HasCommittedUnsignaledOrSolidViolation { get; private set; }
        public bool HasCommittedZigZag { get; private set; }
        public int ValidLaneChangeCount { get; private set; }

        private readonly List<float> recentLaneChanges = new List<float>();
        private BikeController bike;
        private float lastGlobalEventTime = -10f;

        public void BindBike(BikeController bikeCtrl) => bike = bikeCtrl;

        public bool TryConsumeGlobalCrossingDebounce(float cooldownSeconds = 0.55f)
        {
            if (Time.time - lastGlobalEventTime < cooldownSeconds) return false;
            lastGlobalEventTime = Time.time;
            return true;
        }

        public void ResetTracker()
        {
            LeftSignalHeldSeconds = 0f;
            RightSignalHeldSeconds = 0f;
            HasCommittedUnsignaledOrSolidViolation = false;
            HasCommittedZigZag = false;
            ValidLaneChangeCount = 0;
            recentLaneChanges.Clear();
        }

        private void Update()
        {
            if (bike == null) bike = FindAnyObjectByType<BikeController>();
            if (bike == null || Time.timeScale <= 0.01f) return;

            LeftSignalHeldSeconds = bike.LeftSignalActive ? LeftSignalHeldSeconds + Time.deltaTime : 0f;
            RightSignalHeldSeconds = bike.RightSignalActive ? RightSignalHeldSeconds + Time.deltaTime : 0f;
        }

        public void MarkViolation(bool isZigZag)
        {
            if (isZigZag) HasCommittedZigZag = true;
            else HasCommittedUnsignaledOrSolidViolation = true;
        }

        /// <summary>
        /// Records a valid lane change and returns true if total changes exceed maxChanges inside windowSeconds.
        /// </summary>
        public bool RegisterLaneChangeAndCheckZigZag(float windowSeconds = 6.0f, int maxChanges = 2)
        {
            float now = Time.time;
            ValidLaneChangeCount++;
            recentLaneChanges.Add(now);

            for (int i = recentLaneChanges.Count - 1; i >= 0; i--)
            {
                if (now - recentLaneChanges[i] > windowSeconds)
                {
                    recentLaneChanges.RemoveAt(i);
                }
            }

            if (recentLaneChanges.Count > maxChanges)
            {
                HasCommittedZigZag = true;
                return true;
            }
            return false;
        }
    }
}
