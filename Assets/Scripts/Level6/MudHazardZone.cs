using UnityEngine;

namespace TrafficTown2D.Level6
{
    public class MudHazardZone : EnvironmentalHazard
    {
        [Header("Mud Properties")]
        [SerializeField] private ParticleSystem mudParticles;
        [SerializeField] private AudioSource mudAudio;
        [SerializeField] private float safeMudSpeedKmh = 24f;

        private bool wasApproached = false;
        private bool enteredThisPass = false;
        private bool avoidRewarded = false;
        private float penaltyCooldown = 0f;

        protected override void Update()
        {
            base.Update();

            if (penaltyCooldown > 0f) penaltyCooldown -= Time.deltaTime;

            if (Level6MissionManager.Instance != null && Level6MissionManager.Instance.PlayerCar != null)
            {
                float dist = Vector2.Distance(transform.position, Level6MissionManager.Instance.PlayerCar.transform.position);
                if (dist < 8.5f)
                {
                    wasApproached = true;
                }
                else if (wasApproached && dist > 11.5f)
                {
                    if (!enteredThisPass && !avoidRewarded && Level6SafetyManager.Instance != null)
                    {
                        avoidRewarded = true;
                        Level6SafetyManager.Instance.RegisterHazardAvoided("Mud Patch");
                    }
                    wasApproached = false;
                }
            }
        }

        public void ResetMudZone()
        {
            ResetWarning();
            wasApproached = false;
            enteredThisPass = false;
            avoidRewarded = false;
            penaltyCooldown = 0f;
        }

        protected override void OnCarEntered(Level6PlayerCar car)
        {
            enteredThisPass = true;
            car.SetTerrainConditions(flooded: false, muddy: true, offRoad: false);
            if (mudParticles != null) mudParticles.Play();
            if (mudAudio != null && !mudAudio.isPlaying) mudAudio.Play();

            if (Level6SafetyManager.Instance != null && penaltyCooldown <= 0f)
            {
                if (car.CurrentSpeedKmh > safeMudSpeedKmh && !car.IsBraking)
                {
                    penaltyCooldown = 3.0f;
                    Level6SafetyManager.Instance.RegisterHazardMistake("Hit mud at high speed! Brake or steer around road mud.");
                }
                else
                {
                    penaltyCooldown = 2.0f;
                    Level6SafetyManager.Instance.TriggerGeneralFeedback("[MUD] Low tire grip in mud! Slow speed maintained.");
                }
            }
        }

        protected override void OnCarExited(Level6PlayerCar car)
        {
            car.SetTerrainConditions(flooded: false, muddy: false, offRoad: false);
            if (mudParticles != null) mudParticles.Stop();
            if (mudAudio != null && mudAudio.isPlaying) mudAudio.Stop();
        }
    }
}
