using UnityEngine;

namespace TrafficTown2D.Level6
{
    public class DebrisHazard : EnvironmentalHazard
    {
        private bool wasApproached = false;
        private bool enteredThisPass = false;
        private bool avoidRewarded = false;

        protected override void Update()
        {
            base.Update();

            if (Level6MissionManager.Instance != null && Level6MissionManager.Instance.PlayerCar != null)
            {
                float dist = Vector2.Distance(transform.position, Level6MissionManager.Instance.PlayerCar.transform.position);
                if (dist < 7.5f)
                {
                    wasApproached = true;
                }
                else if (wasApproached && dist > 10.0f)
                {
                    if (!enteredThisPass && !avoidRewarded && Level6SafetyManager.Instance != null)
                    {
                        avoidRewarded = true;
                        Level6SafetyManager.Instance.RegisterHazardAvoided("Road Debris");
                    }
                    wasApproached = false;
                }
            }
        }

        public void ResetDebrisZone()
        {
            ResetWarning();
            wasApproached = false;
            enteredThisPass = false;
            avoidRewarded = false;
        }

        protected override void OnCarEntered(Level6PlayerCar car)
        {
            enteredThisPass = true;
            if (Level6SafetyManager.Instance != null)
            {
                Level6SafetyManager.Instance.RegisterMinorHazardContact("Drove over road debris! Slow down and steer around obstacles.");
            }
        }

        protected override void OnCarExited(Level6PlayerCar car)
        {
        }
    }
}
